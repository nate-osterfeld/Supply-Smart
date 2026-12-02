using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using SupplySmart.Integrations.Models.Data;
using Xunit.Abstractions;

namespace SupplySmart.Tests;

internal static class InventoryTestData
{
    public static Task<int> Seed(SettingsApp app, int targetQuantity, string targetSku = "SAME") => app.ReadDb(async db =>
    {
        db.Locations.AddRange(new Location { Id = 1, OrganizationId = 1, Name = "Own clinic" },
            new Location { Id = 2, OrganizationId = 2, Name = "Other clinic" });
        db.Rooms.AddRange(new Room { Id = 1, OrganizationId = 1, LocationId = 1, Name = "Own room" },
            new Room { Id = 2, OrganizationId = 2, LocationId = 2, Name = "Other room" });
        db.Containers.AddRange(new Container { Id = 1, OrganizationId = 1, RoomId = 1, Name = "Source" },
            new Container { Id = 2, OrganizationId = 1, RoomId = 1, Name = "Target" },
            new Container { Id = 3, OrganizationId = 2, RoomId = 2, Name = "Foreign" });
        db.InventoryItems.AddRange(
            new InventoryItem { Id = 1, OrganizationId = 1, ContainerId = 1, Name = "Sample", Sku = "SAME", Quantity = 10 },
            new InventoryItem { Id = 2, OrganizationId = 1, ContainerId = 2, Name = "Sample", Sku = targetSku, Quantity = targetQuantity });
        return await db.SaveChangesAsync();
    });

    public static Task<int[]> Quantities(SettingsApp app) => app.ReadDb(db =>
        db.InventoryItems.OrderBy(i => i.Id).Select(i => i.Quantity).ToArrayAsync());
}
