using System.Net;
using System.Net.Http.Json;
using SupplySmart.Integrations.Models.DTO;

namespace SupplySmart.Tests;

public class DashboardQuantityTests
{
    [Fact]
    public async Task EmptyInventoryHasNoExpirationPercentages()
    {
        using var app = new SettingsApp();
        using var client = await app.SignIn(1);
        var metrics = await client.GetFromJsonAsync<DashboardMetricsDto>("/api/dashboard/metrics");
        Assert.NotNull(metrics);
        Assert.Equal(0, metrics.SafeStockPercentage);
        Assert.Equal(0, metrics.ExpiringSoonPercentage);
        Assert.Equal(0, metrics.ExpiredPercentage);
    }
}
