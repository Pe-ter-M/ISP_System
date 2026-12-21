using System.Security.Claims;
using InternetProvider.Api.Services;
using InternetProvider.Api.Modules.Installations.Interfaces;
using InternetProvider.Api.Modules.Installations.Dtos;
using InternetProvider.Api.Modules.Audit.Interfaces;

namespace InternetProvider.Api.Modules.Installations.Core;

public static class InstallationEndpoints
{
    /// <summary>Extract the signed-in user's id from the JWT principal.</summary>
    private static int? CurrentUserId(HttpContext ctx)
    {
        var principal = ctx.Items["User"] as ClaimsPrincipal;
        return int.TryParse(principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
    }

    /// <summary>Permission codes carried in the JWT as claims.</summary>
    private static HashSet<string> UserPermissions(HttpContext ctx)
    {
        var principal = ctx.Items["User"] as ClaimsPrincipal;
        return principal?.FindAll("permission").Select(c => c.Value).ToHashSet() ?? new HashSet<string>();
    }

    public static void Map(WebApplication app)
    {
        MapInstallationEndpoints(app);
        MapMaintenanceEndpoints(app);
        MapTechnicianEndpoints(app);
    }

    private static void MapInstallationEndpoints(WebApplication app)
    {
        var group = app.MapGroup("/api/installations").WithTags("Installations");

        // ── GET: all installations (managers) or only my assigned ones ──
        group.MapGet("/", async (
            HttpContext ctx,
            int? page, int? pageSize, string? search, string? status, string? type, string? sortBy, bool? sortDesc,
            IInstallationService service, ILogger<LoggerMarker> log) =>
        {
            page ??= 1; pageSize ??= 10;
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;
            if (pageSize > 100) pageSize = 100;

            var perms = UserPermissions(ctx);
            var isManager = perms.Contains(Permissions.InstallationsUpdate);
            var userId = CurrentUserId(ctx);

            log.LogInformation("GET /api/installations — manager={IsManager} user={UserId}", isManager, userId);
            var result = await service.GetAllAsync(
                page.Value, pageSize.Value, search, status, type,
                myOnly: !isManager, userId, sortBy, sortDesc ?? false);
            return ApiResponse.Success(result, $"Found {result.TotalCount} installations").ToResult();
        })
        .RequirePermission(Permissions.InstallationsView);

        // ── GET: my assigned installations ──
        group.MapGet("/my", async (
            HttpContext ctx,
            int? page, int? pageSize, string? search, string? status, string? sortBy, bool? sortDesc,
            IInstallationService service, ILogger<LoggerMarker> log) =>
        {
            var userId = CurrentUserId(ctx);
            if (userId == null)
                return Results.Unauthorized();

            page ??= 1; pageSize ??= 10;
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;
            if (pageSize > 100) pageSize = 100;

            log.LogInformation("GET /api/installations/my — user {UserId}", userId);
            var result = await service.GetAllAsync(
                page.Value, pageSize.Value, search, status, null,
                myOnly: true, userId, sortBy, sortDesc ?? false);
            return ApiResponse.Success(result, $"Found {result.TotalCount} assigned installations").ToResult();
        })
        .RequirePermission(Permissions.InstallationsView);

        // ── GET: single installation ──
        group.MapGet("/{id:int}", async (int id, IInstallationService service, ILogger<LoggerMarker> log) =>
        {
            log.LogInformation("GET /api/installations/{InstallationId}", id);
            var installation = await service.GetByIdAsync(id);
            return ApiResponse.Success(installation, "Installation found").ToResult();
        })
        .RequirePermission(Permissions.InstallationsView);

        // ── POST: create + assign ──
        group.MapPost("/", async (
            HttpContext ctx,
            CreateInstallationRequest req,
            IInstallationService service,
            IAuditService audit,
            ILogger<LoggerMarker> log) =>
        {
            log.LogInformation("POST /api/installations — creating '{Title}'", req.Title);
            var installation = await service.CreateAsync(req, CurrentUserId(ctx));
            await audit.RecordAsync("installation", installation.Id, "create", $"Installation '{installation.Title}' created");
            return ApiResponse.Created(installation, "Installation created successfully").ToResult();
        })
        .RequirePermission(Permissions.InstallationsCreate);

        // ── PUT: edit installation ──
        group.MapPut("/{id:int}", async (
            HttpContext ctx,
            int id,
            UpdateInstallationRequest req,
            IInstallationService service,
            IAuditService audit,
            ILogger<LoggerMarker> log) =>
        {
            log.LogInformation("PUT /api/installations/{InstallationId} — updating", id);
            var installation = await service.UpdateAsync(id, req, CurrentUserId(ctx));
            await audit.RecordAsync("installation", id, "update", $"Installation '{installation.Title}' updated");
            return ApiResponse.Success(installation, "Installation updated successfully").ToResult();
        })
        .RequirePermission(Permissions.InstallationsUpdate);

        // ── PATCH: status change (managers any; technicians only their own) ──
        group.MapPatch("/{id:int}/status", async (
            HttpContext ctx,
            int id,
            UpdateInstallationStatusRequest req,
            IInstallationService service,
            IAuditService audit,
            ILogger<LoggerMarker> log) =>
        {
            var perms = UserPermissions(ctx);
            var userId = CurrentUserId(ctx);

            // Managers with installation.update can change any; otherwise the
            // assigned technician may only update their own task's status.
            if (!perms.Contains(Permissions.InstallationsUpdate))
            {
                var current = await service.GetByIdAsync(id);
                if (current == null)
                    return Results.NotFound(ApiResponse.Error("Installation not found").ToResult());
                if (userId == null || current.AssignedToUserId != userId)
                    return Results.Json(new { error = "Forbidden: not assigned to this installation" }, statusCode: 403);
            }

            log.LogInformation("PATCH /api/installations/{InstallationId}/status → {Status}", id, req.Status);
            var installation = await service.UpdateStatusAsync(id, req.Status, userId);
            await audit.RecordAsync("installation", id, "update", $"Installation '{installation.Title}' marked {installation.Status}");
            return ApiResponse.Success(installation, "Installation status updated").ToResult();
        });

        // ── PATCH: attach devices/cables (managers any; technicians only their own) ──
        group.MapPatch("/{id:int}/assets", async (
            HttpContext ctx,
            int id,
            UpdateInstallationAssetsRequest req,
            IInstallationService service,
            IAuditService audit,
            ILogger<LoggerMarker> log) =>
        {
            var perms = UserPermissions(ctx);
            var userId = CurrentUserId(ctx);

            if (!perms.Contains(Permissions.InstallationsUpdate))
            {
                var current = await service.GetByIdAsync(id);
                if (current == null)
                    return Results.NotFound(ApiResponse.Error("Installation not found").ToResult());
                if (userId == null || current.AssignedToUserId != userId)
                    return Results.Json(new { error = "Forbidden: not assigned to this installation" }, statusCode: 403);
            }

            log.LogInformation("PATCH /api/installations/{InstallationId}/assets", id);
            var installation = await service.UpdateAssetsAsync(id, req.DeviceIds, req.CableIds, userId);
            await audit.RecordAsync("installation", id, "update", $"Installation '{installation.Title}' assets updated");
            return ApiResponse.Success(installation, "Installation assets updated").ToResult();
        });

        // ── POST: install a stock device (managers any; technicians only their own) ──
        group.MapPost("/{id:int}/devices", async (
            HttpContext ctx,
            int id,
            InstallDeviceRequest req,
            IInstallationService service,
            IAuditService audit,
            ILogger<LoggerMarker> log) =>
        {
            var forbidden = await EnsureAssignedOrManagerAsync(ctx, id, service);
            if (forbidden != null) return forbidden;

            log.LogInformation("POST /api/installations/{InstallationId}/devices — device {DeviceId}", id, req.DeviceId);
            var installation = await service.AttachDeviceAsync(id, req.DeviceId, req.GpsLat, req.GpsLng, CurrentUserId(ctx));
            await audit.RecordAsync("installation", id, "update", $"Device added to installation '{installation.Title}'");
            return ApiResponse.Success(installation, "Device added to installation").ToResult();
        });

        // ── DELETE: remove a device from an installation (returns it to stock) ──
        group.MapDelete("/{id:int}/devices/{deviceId:int}", async (
            HttpContext ctx,
            int id,
            int deviceId,
            IInstallationService service,
            IAuditService audit,
            ILogger<LoggerMarker> log) =>
        {
            var forbidden = await EnsureAssignedOrManagerAsync(ctx, id, service);
            if (forbidden != null) return forbidden;

            log.LogInformation("DELETE /api/installations/{InstallationId}/devices/{DeviceId}", id, deviceId);
            var installation = await service.DetachDeviceAsync(id, deviceId, CurrentUserId(ctx));
            await audit.RecordAsync("installation", id, "update", $"Device removed from installation '{installation.Title}'");
            return ApiResponse.Success(installation, "Device removed from installation").ToResult();
        });

        // ── POST: install a stock cable (managers any; technicians only their own) ──
        group.MapPost("/{id:int}/cables", async (
            HttpContext ctx,
            int id,
            InstallCableRequest req,
            IInstallationService service,
            IAuditService audit,
            ILogger<LoggerMarker> log) =>
        {
            var forbidden = await EnsureAssignedOrManagerAsync(ctx, id, service);
            if (forbidden != null) return forbidden;

            log.LogInformation("POST /api/installations/{InstallationId}/cables — cable {CableId}", id, req.CableId);
            var installation = await service.AttachCableAsync(id, req.CableId, req.FromLat, req.FromLng, CurrentUserId(ctx));
            await audit.RecordAsync("installation", id, "update", $"Cable added to installation '{installation.Title}'");
            return ApiResponse.Success(installation, "Cable added to installation").ToResult();
        });

        // ── DELETE: remove a cable from an installation (returns it to stock) ──
        group.MapDelete("/{id:int}/cables/{cableId:int}", async (
            HttpContext ctx,
            int id,
            int cableId,
            IInstallationService service,
            IAuditService audit,
            ILogger<LoggerMarker> log) =>
        {
            var forbidden = await EnsureAssignedOrManagerAsync(ctx, id, service);
            if (forbidden != null) return forbidden;

            log.LogInformation("DELETE /api/installations/{InstallationId}/cables/{CableId}", id, cableId);
            var installation = await service.DetachCableAsync(id, cableId, CurrentUserId(ctx));
            await audit.RecordAsync("installation", id, "update", $"Cable removed from installation '{installation.Title}'");
            return ApiResponse.Success(installation, "Cable removed from installation").ToResult();
        });

        // ── DELETE installation ──
        group.MapDelete("/{id:int}", async (int id, IInstallationService service, IAuditService audit, ILogger<LoggerMarker> log) =>
        {
            log.LogInformation("DELETE /api/installations/{InstallationId}", id);
            var installation = await service.GetByIdAsync(id);
            await service.DeleteAsync(id);
            await audit.RecordAsync("installation", id, "delete", $"Installation '{installation.Title}' deleted");
            return ApiResponse.Success(null, "Installation deleted successfully").ToResult();
        })
        .RequirePermission(Permissions.InstallationsDelete);
    }

    /// <summary>
    /// Allow managers holding installation.update through; otherwise only the
    /// assigned technician may touch this installation. Returns a 403 result when
    /// not allowed, or null when the caller may proceed.
    /// </summary>
    private static async Task<IResult?> EnsureAssignedOrManagerAsync(HttpContext ctx, int installationId, IInstallationService service)
    {
        var perms = UserPermissions(ctx);
        if (perms.Contains(Permissions.InstallationsUpdate)) return null;

        var current = await service.GetByIdAsync(installationId);
        var userId = CurrentUserId(ctx);
        if (userId == null || current.AssignedToUserId != userId)
            return Results.Json(new { error = "Forbidden: not assigned to this installation" }, statusCode: 403);
        return null;
    }

    private static void MapMaintenanceEndpoints(WebApplication app)
    {
        var group = app.MapGroup("/api/maintenance").WithTags("Maintenance");

        // ── GET: work history for a device/cable ──
        group.MapGet("/", async (
            string entityType, int entityId,
            IMaintenanceService service, ILogger<LoggerMarker> log) =>
        {
            log.LogInformation("GET /api/maintenance?entityType={Type}&entityId={Id}", entityType, entityId);
            var logs = await service.GetLogsAsync(entityType, entityId);
            return ApiResponse.Success(logs, $"Found {logs.Count} maintenance logs").ToResult();
        })
        .RequirePermission(Permissions.MaintenanceView);

        // ── POST: record a maintenance action ──
        group.MapPost("/", async (
            HttpContext ctx,
            CreateMaintenanceLogRequest req,
            IMaintenanceService service,
            IAuditService audit,
            ILogger<LoggerMarker> log) =>
        {
            log.LogInformation("POST /api/maintenance — {Action} on {Type}#{Id}", req.Action, req.EntityType, req.EntityId);
            var entry = await service.CreateAsync(req, CurrentUserId(ctx) ?? 0);
            await audit.RecordAsync("maintenance", entry.Id, "create",
                $"{Capitalize(entry.Action)} {entry.EntityType} #{entry.EntityId}");
            return ApiResponse.Created(entry, "Maintenance log added").ToResult();
        })
        .RequirePermission(Permissions.MaintenanceCreate);

        // ── PUT: edit a maintenance entry ──
        group.MapPut("/{id:int}", async (
            int id, UpdateMaintenanceLogRequest req,
            IMaintenanceService service, IAuditService audit, ILogger<LoggerMarker> log) =>
        {
            log.LogInformation("PUT /api/maintenance/{LogId}", id);
            var entry = await service.UpdateAsync(id, req);
            await audit.RecordAsync("maintenance", id, "update", $"Maintenance log #{id} updated");
            return ApiResponse.Success(entry, "Maintenance log updated").ToResult();
        })
        .RequirePermission(Permissions.MaintenanceUpdate);

        // ── DELETE ──
        group.MapDelete("/{id:int}", async (int id, IMaintenanceService service, IAuditService audit, ILogger<LoggerMarker> log) =>
        {
            log.LogInformation("DELETE /api/maintenance/{LogId}", id);
            await service.DeleteAsync(id);
            await audit.RecordAsync("maintenance", id, "delete", $"Maintenance log #{id} deleted");
            return ApiResponse.Success(null, "Maintenance log deleted").ToResult();
        })
        .RequirePermission(Permissions.MaintenanceDelete);
    }

    private static void MapTechnicianEndpoints(WebApplication app)
    {
        app.MapGet("/api/technicians", async (ITechnicianService service, ILogger<LoggerMarker> log) =>
        {
            log.LogInformation("GET /api/technicians");
            var technicians = await service.GetTechniciansAsync();
            return ApiResponse.Success(technicians, $"Found {technicians.Count} technicians").ToResult();
        })
        .RequirePermission(Permissions.InstallationsCreate);
    }

    private static string Capitalize(string s) =>
        string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s[1..];
}
