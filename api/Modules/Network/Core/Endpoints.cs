using InternetProvider.Api.Services;
using InternetProvider.Api.Modules.Network.Interfaces;
using InternetProvider.Api.Modules.Network.Dtos;
using InternetProvider.Api.Modules.Audit.Interfaces;

namespace InternetProvider.Api.Modules.Network.Core;

public static class NetworkEndpoints
{
    public static void Map(WebApplication app)
    {
        MapDeviceEndpoints(app);
        MapCableEndpoints(app);

        // ── GET: Compact data for the network map (customers + devices + cables) ──
        app.MapGet("/api/network/map", async (INetworkMapService service, ILogger<LoggerMarker> log) =>
        {
            log.LogInformation("GET /api/network/map called");
            var data = await service.GetMapAsync();
            return ApiResponse.Success(data, "Network map data retrieved").ToResult();
        })
        .RequirePermission(Permissions.InfrastructureView);
    }

    private static void MapDeviceEndpoints(WebApplication app)
    {
        var group = app.MapGroup("/api/devices").WithTags("Devices");

        group.MapGet("/", async (
            int? page, int? pageSize, string? search, string? type, string? status, string? sortBy, bool? sortDesc,
            IDeviceService service, ILogger<LoggerMarker> log) =>
        {
            page ??= 1; pageSize ??= 10;
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;
            if (pageSize > 100) pageSize = 100;

            log.LogInformation("GET /api/devices?page={Page}&size={Size}&search={Search}&type={Type}&status={Status}", page, pageSize, search, type, status);
            var result = await service.GetAllAsync(page.Value, pageSize.Value, search, type, status, sortBy, sortDesc ?? false);
            return ApiResponse.Success(result, $"Found {result.TotalCount} devices").ToResult();
        })
        .RequirePermission(Permissions.DevicesView);

        group.MapGet("/stats", async (IDeviceService service, ILogger<LoggerMarker> log) =>
        {
            log.LogInformation("GET /api/devices/stats called");
            var stats = await service.GetStatsAsync();
            return ApiResponse.Success(stats, "Device stats retrieved").ToResult();
        })
        .RequirePermission(Permissions.DevicesView);

        group.MapGet("/{id:int}", async (int id, IDeviceService service, ILogger<LoggerMarker> log) =>
        {
            log.LogInformation("GET /api/devices/{DeviceId} called", id);
            var device = await service.GetByIdAsync(id);
            return ApiResponse.Success(device, "Device found").ToResult();
        })
        .RequirePermission(Permissions.DevicesView);

        group.MapPost("/", async (CreateDeviceRequest req, IDeviceService service, IAuditService audit, ILogger<LoggerMarker> log) =>
        {
            log.LogInformation("POST /api/devices — creating {DeviceCode}", req.DeviceCode);
            var device = await service.CreateAsync(req);
            await audit.RecordAsync("device", device.Id, "create", $"Device '{device.DeviceCode}' created");
            return ApiResponse.Created(device, "Device created successfully").ToResult();
        })
        .RequirePermission(Permissions.DevicesCreate);

        group.MapPut("/{id:int}", async (int id, UpdateDeviceRequest req, IDeviceService service, IAuditService audit, ILogger<LoggerMarker> log) =>
        {
            log.LogInformation("PUT /api/devices/{DeviceId} — updating device", id);
            var device = await service.UpdateAsync(id, req);
            await audit.RecordAsync("device", id, "update", $"Device '{device.DeviceCode}' updated");
            return ApiResponse.Success(device, "Device updated successfully").ToResult();
        })
        .RequirePermission(Permissions.DevicesUpdate);

        group.MapDelete("/{id:int}", async (int id, IDeviceService service, IAuditService audit, ILogger<LoggerMarker> log) =>
        {
            log.LogInformation("DELETE /api/devices/{DeviceId} called", id);
            await service.DeleteAsync(id);
            await audit.RecordAsync("device", id, "delete", $"Device #{id} deleted");
            return ApiResponse.Success(null, "Device deleted successfully").ToResult();
        })
        .RequirePermission(Permissions.DevicesDelete);
    }

    private static void MapCableEndpoints(WebApplication app)
    {
        var group = app.MapGroup("/api/cables").WithTags("Cables");

        group.MapGet("/", async (
            int? page, int? pageSize, string? search, string? type, string? status, string? sortBy, bool? sortDesc,
            ICableService service, ILogger<LoggerMarker> log) =>
        {
            page ??= 1; pageSize ??= 10;
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;
            if (pageSize > 100) pageSize = 100;

            log.LogInformation("GET /api/cables?page={Page}&size={Size}&search={Search}&type={Type}&status={Status}", page, pageSize, search, type, status);
            var result = await service.GetAllAsync(page.Value, pageSize.Value, search, type, status, sortBy, sortDesc ?? false);
            return ApiResponse.Success(result, $"Found {result.TotalCount} cables").ToResult();
        })
        .RequirePermission(Permissions.CablesView);

        group.MapGet("/stats", async (ICableService service, ILogger<LoggerMarker> log) =>
        {
            log.LogInformation("GET /api/cables/stats called");
            var stats = await service.GetStatsAsync();
            return ApiResponse.Success(stats, "Cable stats retrieved").ToResult();
        })
        .RequirePermission(Permissions.CablesView);

        group.MapGet("/{id:int}", async (int id, ICableService service, ILogger<LoggerMarker> log) =>
        {
            log.LogInformation("GET /api/cables/{CableId} called", id);
            var cable = await service.GetByIdAsync(id);
            return ApiResponse.Success(cable, "Cable found").ToResult();
        })
        .RequirePermission(Permissions.CablesView);

        // ── Post-to-post path points ──
        group.MapGet("/{id:int}/points", async (int id, ICableService service, ILogger<LoggerMarker> log) =>
        {
            log.LogInformation("GET /api/cables/{CableId}/points", id);
            var points = await service.GetPointsAsync(id);
            return ApiResponse.Success(points, $"Found {points.Count} points").ToResult();
        })
        .RequirePermission(Permissions.CablesView);

        group.MapPost("/{id:int}/points", async (int id, CablePointRequest req, ICableService service, ILogger<LoggerMarker> log) =>
        {
            log.LogInformation("POST /api/cables/{CableId}/points", id);
            var point = await service.AddPointAsync(id, req);
            return ApiResponse.Created(point, "Post added to cable route").ToResult();
        })
        .RequirePermission(Permissions.CablesUpdate);

        group.MapPut("/points/{pointId:int}", async (int pointId, UpdateCablePointRequest req, ICableService service, ILogger<LoggerMarker> log) =>
        {
            log.LogInformation("PUT /api/cables/points/{PointId}", pointId);
            var point = await service.UpdatePointAsync(pointId, req);
            return ApiResponse.Success(point, "Cable point updated").ToResult();
        })
        .RequirePermission(Permissions.CablesUpdate);

        group.MapDelete("/points/{pointId:int}", async (int pointId, ICableService service, ILogger<LoggerMarker> log) =>
        {
            log.LogInformation("DELETE /api/cables/points/{PointId}", pointId);
            await service.DeletePointAsync(pointId);
            return ApiResponse.Success(null, "Cable point deleted").ToResult();
        })
        .RequirePermission(Permissions.CablesUpdate);

        group.MapPost("/", async (CreateCableRequest req, ICableService service, IAuditService audit, ILogger<LoggerMarker> log) =>
        {
            log.LogInformation("POST /api/cables — creating {CableCode}", req.CableCode);
            var cable = await service.CreateAsync(req);
            await audit.RecordAsync("cable", cable.Id, "create", $"Cable '{cable.CableCode}' created");
            return ApiResponse.Created(cable, "Cable created successfully").ToResult();
        })
        .RequirePermission(Permissions.CablesCreate);

        group.MapPut("/{id:int}", async (int id, UpdateCableRequest req, ICableService service, IAuditService audit, ILogger<LoggerMarker> log) =>
        {
            log.LogInformation("PUT /api/cables/{CableId} — updating cable", id);
            var cable = await service.UpdateAsync(id, req);
            await audit.RecordAsync("cable", id, "update", $"Cable '{cable.CableCode}' updated");
            return ApiResponse.Success(cable, "Cable updated successfully").ToResult();
        })
        .RequirePermission(Permissions.CablesUpdate);

        group.MapDelete("/{id:int}", async (int id, ICableService service, IAuditService audit, ILogger<LoggerMarker> log) =>
        {
            log.LogInformation("DELETE /api/cables/{CableId} called", id);
            await service.DeleteAsync(id);
            await audit.RecordAsync("cable", id, "delete", $"Cable #{id} deleted");
            return ApiResponse.Success(null, "Cable deleted successfully").ToResult();
        })
        .RequirePermission(Permissions.CablesDelete);
    }
}
