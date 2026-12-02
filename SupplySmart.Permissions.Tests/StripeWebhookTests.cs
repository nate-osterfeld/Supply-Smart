using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Stripe;
using SupplySmart.Domain.Services;
using SupplySmart.Integrations.DbContexts;
using BillingService = SupplySmart.Domain.Services.SubscriptionService;

namespace SupplySmart.Tests;

internal sealed class StripeBillingFixture : IDisposable
{
    private readonly string signingSecret = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    public SettingsApp App { get; }
    private readonly HttpClient client;
    private readonly LocalStripe transport = new();
    private readonly HttpClient stripeHttp;

    public StripeBillingFixture()
    {
        stripeHttp = new HttpClient(transport);
        var stripe = new StripeClient("sk_test_fixture", httpClient: new SystemNetHttpClient(stripeHttp, maxNetworkRetries: 0, enableTelemetry: false));
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["StripeSettings:WebhookSecret"] = signingSecret,
            ["StripeSettings:StarterPriceId"] = "price_starter",
            ["StripeSettings:ProfessionalPriceId"] = "price_pro",
            ["StripeSettings:EnterprisePriceId"] = "price_enterprise"
        }).Build();
        App = new SettingsApp(services => services.AddScoped<ISubscriptionService>(sp =>
            new BillingService(sp.GetRequiredService<SupplySmartDbContext>(), config, stripe)));
        client = App.NewClient();
    }

    public Task<int> LinkClinic(string? subscriptionId = "sub_current") => App.ReadDb(async db =>
    {
        var org = await db.Organizations.SingleAsync(o => o.Id == 1);
        org.StripeCustomerId = "cus_first";
        org.StripeSubscriptionId = subscriptionId;
        if (subscriptionId is not null)
        {
            org.SubscriptionPlan = "Professional";
            org.MaxRoomsQuota = 15;
            org.MaxItemsQuota = 1500;
        }
        (await db.Organizations.SingleAsync(o => o.Id == 2)).StripeCustomerId = "cus_second";
        return await db.SaveChangesAsync();
    });

    public void StripeResource(string path, object resource) => transport.Resources["/v1/" + path] = resource;
    public Func<Task>? BeforeStripeReply { set => transport.BeforeReply = value; }

    public static object Subscription(string id, string status = "active", string price = "price_starter",
        string customer = "cus_first", long created = 1000) => new
    {
        id, @object = "subscription", customer, status, created,
        items = new { @object = "list", data = new[] { new { quantity = 1, price = new { id = price, @object = "price" } } } }
    };

    private sealed class LocalStripe : HttpMessageHandler
    {
        public Dictionary<string, object> Resources { get; } = [];
        public Func<Task>? BeforeReply { get; set; }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Assert.Equal(HttpMethod.Get, request.Method);
            var uri = request.RequestUri!;
            if (uri.AbsolutePath.StartsWith("/v1/checkout/sessions/"))
                Assert.Contains("subscription", Uri.UnescapeDataString(uri.Query));
            Assert.True(Resources.TryGetValue(uri.AbsolutePath, out var result), $"Unexpected Stripe read: {uri.AbsolutePath}");
            if (BeforeReply is not null) await BeforeReply();
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(result) };
        }
    }

    public async Task<HttpResponseMessage> Deliver(string eventType, object resource)
    {
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var payload = JsonSerializer.Serialize(new
        {
            id = "evt_fixture", @object = "event", type = eventType, created = timestamp,
            api_version = StripeConfiguration.ApiVersion, data = new { @object = resource }
        });
        var digest = HMACSHA256.HashData(Encoding.UTF8.GetBytes(signingSecret), Encoding.UTF8.GetBytes($"{timestamp}.{payload}"));
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/stripe/webhook")
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        };
        request.Headers.Add("Stripe-Signature", $"t={timestamp},v1={Convert.ToHexStringLower(digest)}");
        return await client.SendAsync(request);
    }

    public void Dispose()
    {
        client.Dispose();
        App.Dispose();
        stripeHttp.Dispose();
    }
}
