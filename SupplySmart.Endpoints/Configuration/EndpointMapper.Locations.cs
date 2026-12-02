using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SupplySmart.Endpoints.Endpoints;
using SupplySmart.Integrations.Models.DTO;

namespace SupplySmart.Endpoints.Configuration
{
    public static partial class EndpointMapper
    {
        public static void MapLocationEndpoints(this WebApplication app)
        {
            var locationEndpoints = app.MapGroup("/api/locations")
                .WithTags("Locations & Spatial Hierarchy")
                .RequireAuthorization();

            locationEndpoints.MapGet("/", LocationEndpoints.GetLocations)
                .WithName("GetLocationsHierarchy")
                .WithDescription("Fetches physical rooms, containers, and bin layouts for the active tenant.")
                .Produces<IEnumerable<LocationDto>>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status401Unauthorized)
                .ProducesProblem(StatusCodes.Status500InternalServerError);

            locationEndpoints.MapPost("/", LocationEndpoints.CreateLocation)
                .RequireAuthorization(policy => policy.RequireRole("Admin"))
                .WithName("CreateLocation")
                .WithDescription("Provisions a new physical facility or warehouse branch under the tenant organization.")
                .Produces<LocationDto>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status401Unauthorized)
                .ProducesProblem(StatusCodes.Status500InternalServerError);

            locationEndpoints.MapPut("/{locationId}", LocationEndpoints.UpdateLocation)
                .RequireAuthorization(policy => policy.RequireRole("Admin"))
                .WithName("UpdateLocation")
                .WithDescription("Updates an existing physical facility location's details.")
                .Produces(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .Produces(StatusCodes.Status401Unauthorized);

            locationEndpoints.MapDelete("/{locationId}", LocationEndpoints.DeleteLocation)
                .RequireAuthorization(policy => policy.RequireRole("Admin"))
                .WithName("DeleteLocation")
                .ProducesProblem(StatusCodes.Status409Conflict)
                .WithDescription("Removes a physical facility location and logs an audit trail event.")
                .Produces(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .Produces(StatusCodes.Status401Unauthorized);

            locationEndpoints.MapGet("/items", LocationEndpoints.GetContainerItems)
                .WithName("GetContainerItems")
                .WithDescription("Fetches items housed in a specific storage container or bin.")
                .Produces<IEnumerable<InventoryItemDto>>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status401Unauthorized)
                .ProducesProblem(StatusCodes.Status500InternalServerError);

            locationEndpoints.MapPost("/rooms/{locationId}", LocationEndpoints.CreateRoom)
                .RequireAuthorization(policy => policy.RequireRole("Admin", "Manager"))
                .Produces(StatusCodes.Status403Forbidden)
                .WithName("CreateRoom")
                .ProducesProblem(StatusCodes.Status404NotFound)
                .WithDescription("Creates a new room within a specified physical location.")
                .Produces<RoomDto>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status401Unauthorized)
                .ProducesProblem(StatusCodes.Status500InternalServerError);

            locationEndpoints.MapPut("/rooms/{roomId}", LocationEndpoints.UpdateRoom)
                .RequireAuthorization(policy => policy.RequireRole("Admin", "Manager"))
                .Produces(StatusCodes.Status403Forbidden)
                .WithName("UpdateRoom")
                .Produces(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .Produces(StatusCodes.Status401Unauthorized);

            locationEndpoints.MapDelete("/rooms/{roomId}", LocationEndpoints.DeleteRoom)
                .RequireAuthorization(policy => policy.RequireRole("Admin", "Manager"))
                .Produces(StatusCodes.Status403Forbidden)
                .WithName("DeleteRoom")
                .ProducesProblem(StatusCodes.Status409Conflict)
                .Produces(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .Produces(StatusCodes.Status401Unauthorized);

            locationEndpoints.MapPost("/rooms/{roomId}/containers", LocationEndpoints.CreateContainer)
                .RequireAuthorization(policy => policy.RequireRole("Admin", "Manager"))
                .Produces(StatusCodes.Status403Forbidden)
                .WithName("CreateContainer")
                .ProducesProblem(StatusCodes.Status404NotFound)
                .WithDescription("Creates a new storage bin or shelf inside a specified room.")
                .Produces<ContainerDto>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status401Unauthorized)
                .ProducesProblem(StatusCodes.Status500InternalServerError);

            locationEndpoints.MapPut("/containers/{containerId}", LocationEndpoints.UpdateContainer)
                .RequireAuthorization(policy => policy.RequireRole("Admin", "Manager"))
                .Produces(StatusCodes.Status403Forbidden)
                .WithName("UpdateContainer")
                .Produces(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .Produces(StatusCodes.Status401Unauthorized);

            locationEndpoints.MapDelete("/containers/{containerId}", LocationEndpoints.DeleteContainer)
                .RequireAuthorization(policy => policy.RequireRole("Admin", "Manager"))
                .Produces(StatusCodes.Status403Forbidden)
                .WithName("DeleteContainer")
                .ProducesProblem(StatusCodes.Status409Conflict)
                .Produces(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .Produces(StatusCodes.Status401Unauthorized);

            locationEndpoints.MapPost("/containers/{containerId}/items", LocationEndpoints.AddItem)
                .WithName("AddItemToContainer")
                .ProducesProblem(StatusCodes.Status404NotFound)
                .WithDescription("Adds a new inventory item to a specific container and logs an audit trail event.")
                .Produces<InventoryItemDto>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status400BadRequest)
                .Produces(StatusCodes.Status401Unauthorized)
                .ProducesProblem(StatusCodes.Status500InternalServerError);

            locationEndpoints.MapPost("/items/{itemId}/move", LocationEndpoints.MoveItem)
                .WithName("MoveItemBetweenContainers")
                .WithDescription("Relocates an inventory item to a different container and records an immutable audit ledger entry.")
                .Produces(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status400BadRequest)
                .Produces(StatusCodes.Status409Conflict)
                .Produces(StatusCodes.Status404NotFound)
                .Produces(StatusCodes.Status401Unauthorized)
                .ProducesProblem(StatusCodes.Status500InternalServerError);

            locationEndpoints.MapPut("/items/{itemId}", LocationEndpoints.UpdateItem)
                .WithName("UpdateInventoryItem")
                .WithDescription("Updates an existing inventory item's details and logs an audit trail event.")
                .Produces(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status400BadRequest)
                .Produces(StatusCodes.Status409Conflict)
                .Produces(StatusCodes.Status404NotFound)
                .Produces(StatusCodes.Status401Unauthorized)
                .ProducesProblem(StatusCodes.Status500InternalServerError);

            locationEndpoints.MapDelete("/items/{itemId}", LocationEndpoints.DeleteItem)
                .WithName("DeleteInventoryItem")
                .ProducesProblem(StatusCodes.Status409Conflict)
                .WithDescription("Removes an inventory item from storage and logs an audit trail event.")
                .Produces(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status409Conflict)
                .Produces(StatusCodes.Status404NotFound)
                .Produces(StatusCodes.Status401Unauthorized)
                .ProducesProblem(StatusCodes.Status500InternalServerError);
        }
    }
}
