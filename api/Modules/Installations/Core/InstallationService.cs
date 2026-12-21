using InternetProvider.Api.Common;
using InternetProvider.Api.Services;
using InternetProvider.Api.Modules.Installations.Interfaces;
using InternetProvider.Api.Modules.Installations.Core.Models;
using InternetProvider.Api.Modules.Installations.Dtos;

namespace InternetProvider.Api.Modules.Installations.Core;

public class InstallationService : IInstallationService
{
    private readonly IInstallationRepository _repo;
    private readonly ILogger<InstallationService> _log;

    public InstallationService(IInstallationRepository repo, ILogger<InstallationService> log)
    {
        _repo = repo;
        _log = log;
    }

    private static readonly string[] ValidTypes = { "customer", "expansion" };
    private static readonly string[] ValidStatuses = { "assigned", "in_progress", "completed", "cancelled" };

    public async Task<PaginatedResponse<InstallationResponse>> GetAllAsync(
        int page = 1, int pageSize = 10, string? search = null, string? status = null,
        string? type = null, bool myOnly = false, int? userId = null, string? sortBy = null, bool sortDesc = false)
    {
        var result = await _repo.GetInstallationsAsync(page, pageSize, search, status, type, myOnly, userId, sortBy, sortDesc);

        var assignedIds = result.Items.Select(i => i.AssignedToUserId).Distinct().ToList();
        var customerIds = result.Items.Where(i => i.CustomerId.HasValue).Select(i => i.CustomerId!.Value).Distinct().ToList();
        var userNames = await _repo.ResolveUserNamesAsync(assignedIds);
        var customerNames = await _repo.ResolveCustomerNamesAsync(customerIds);

        var items = new List<InstallationResponse>();
        foreach (var inst in result.Items)
        {
            items.Add(await MapToResponse(inst, userNames, customerNames));
        }

        return new PaginatedResponse<InstallationResponse>
        {
            Items = items,
            TotalCount = result.TotalCount,
            Page = result.Page,
            PageSize = result.PageSize,
        };
    }

    public async Task<InstallationResponse> GetByIdAsync(int id)
    {
        var installation = await _repo.GetInstallationByIdAsync(id);
        if (installation == null)
            throw new NotFoundException($"Installation with ID {id} not found");

        var userNames = await _repo.ResolveUserNamesAsync(new[] { installation.AssignedToUserId });
        var customerIds = installation.CustomerId.HasValue ? new[] { installation.CustomerId.Value } : Array.Empty<int>();
        var customerNames = await _repo.ResolveCustomerNamesAsync(customerIds);
        return await MapToResponse(installation, userNames, customerNames);
    }

    public async Task<InstallationResponse> CreateAsync(CreateInstallationRequest request, int? createdBy)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
            throw new ConflictException("Installation title is required");
        if (request.AssignedToUserId <= 0)
            throw new ConflictException("A technician must be assigned");

        var type = string.IsNullOrWhiteSpace(request.Type) ? "expansion" : request.Type.Trim().ToLower();
        if (!ValidTypes.Contains(type))
            throw new ConflictException("Invalid installation type. Choose 'customer' or 'expansion'.");

        var status = string.IsNullOrWhiteSpace(request.Status) ? "assigned" : request.Status.Trim().ToLower();
        if (!ValidStatuses.Contains(status))
            throw new ConflictException("Invalid installation status. Choose 'assigned', 'in_progress', 'completed', or 'cancelled'.");

        if (type == "customer" && !request.CustomerId.HasValue)
            throw new ConflictException("A customer is required for a customer installation");

        // One customer can only have one live/completed installation. Cancelled
        // jobs are ignored so a failed visit can be rebooked.
        if (type == "customer" && await _repo.HasActiveInstallationForCustomerAsync(request.CustomerId!.Value))
            throw new ConflictException("This customer already has an assigned, in-progress, or completed installation");

        var now = DateTime.UtcNow;
        var installation = new Installation
        {
            Title = request.Title.Trim(),
            Type = type,
            Description = request.Description,
            Status = status,
            AssignedToUserId = request.AssignedToUserId,
            CustomerId = type == "customer" ? request.CustomerId : null,
            GpsStartLat = request.GpsStartLat,
            GpsStartLng = request.GpsStartLng,
            GpsEndLat = request.GpsEndLat,
            GpsEndLng = request.GpsEndLng,
            ExpectedBy = request.ExpectedBy,
            StartedAt = status == "in_progress" ? now : null,
            CompletedAt = status == "completed" ? now : null,
            CreatedBy = createdBy,
            UpdatedBy = createdBy,
            CreatedAt = now,
            UpdatedAt = now,
        };

        var created = await _repo.CreateInstallationAsync(installation, request.DeviceIds ?? new(), request.CableIds ?? new());
        var userNames = await _repo.ResolveUserNamesAsync(new[] { created.AssignedToUserId });
        var customerNames = created.CustomerId.HasValue
            ? await _repo.ResolveCustomerNamesAsync(new[] { created.CustomerId.Value })
            : new Dictionary<int, string>();
        return await MapToResponse(created, userNames, customerNames);
    }

    public async Task<InstallationResponse> UpdateAsync(int id, UpdateInstallationRequest request, int? updatedBy)
    {
        var installation = await _repo.GetInstallationByIdAsync(id);
        if (installation == null)
            throw new NotFoundException($"Installation with ID {id} not found");

        if (!string.IsNullOrWhiteSpace(request.Title)) installation.Title = request.Title.Trim();
        if (!string.IsNullOrWhiteSpace(request.Type))
        {
            var type = request.Type.Trim().ToLower();
            if (!ValidTypes.Contains(type))
                throw new ConflictException("Invalid installation type. Choose 'customer' or 'expansion'.");
            installation.Type = type;
        }
        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            var status = request.Status.Trim().ToLower();
            if (!ValidStatuses.Contains(status))
                throw new ConflictException("Invalid installation status.");
            installation.Status = status;
            if (status == "in_progress" && !installation.StartedAt.HasValue) installation.StartedAt = DateTime.UtcNow;
            if (status == "completed") installation.CompletedAt = DateTime.UtcNow;
            if (status == "assigned") installation.StartedAt = null;
        }
        if (request.Description != null) installation.Description = request.Description;
        if (request.AssignedToUserId.HasValue) installation.AssignedToUserId = request.AssignedToUserId.Value;
        if (request.CustomerId.HasValue) installation.CustomerId = request.CustomerId.Value;
        if (request.GpsStartLat.HasValue) installation.GpsStartLat = request.GpsStartLat;
        if (request.GpsStartLng.HasValue) installation.GpsStartLng = request.GpsStartLng;
        if (request.GpsEndLat.HasValue) installation.GpsEndLat = request.GpsEndLat;
        if (request.GpsEndLng.HasValue) installation.GpsEndLng = request.GpsEndLng;
        if (request.ExpectedBy.HasValue) installation.ExpectedBy = request.ExpectedBy;
        installation.UpdatedBy = updatedBy;
        installation.UpdatedAt = DateTime.UtcNow;

        var updated = await _repo.UpdateInstallationAsync(installation, request.DeviceIds, request.CableIds);
        var userNames = await _repo.ResolveUserNamesAsync(new[] { updated.AssignedToUserId });
        var customerNames = updated.CustomerId.HasValue
            ? await _repo.ResolveCustomerNamesAsync(new[] { updated.CustomerId.Value })
            : new Dictionary<int, string>();
        return await MapToResponse(updated, userNames, customerNames);
    }

    public async Task<InstallationResponse> UpdateStatusAsync(int id, string status, int? updatedBy)
    {
        var installation = await _repo.GetInstallationByIdAsync(id);
        if (installation == null)
            throw new NotFoundException($"Installation with ID {id} not found");

        var newStatus = status.Trim().ToLower();
        if (!ValidStatuses.Contains(newStatus))
            throw new ConflictException("Invalid installation status. Choose 'assigned', 'in_progress', 'completed', or 'cancelled'.");

        installation.Status = newStatus;
        if (newStatus == "in_progress" && !installation.StartedAt.HasValue) installation.StartedAt = DateTime.UtcNow;
        if (newStatus == "completed") installation.CompletedAt = DateTime.UtcNow;
        if (newStatus == "assigned") installation.StartedAt = null;
        installation.UpdatedBy = updatedBy;
        installation.UpdatedAt = DateTime.UtcNow;

        var updated = await _repo.UpdateInstallationAsync(installation, null, null);
        var userNames = await _repo.ResolveUserNamesAsync(new[] { updated.AssignedToUserId });
        var customerNames = updated.CustomerId.HasValue
            ? await _repo.ResolveCustomerNamesAsync(new[] { updated.CustomerId.Value })
            : new Dictionary<int, string>();
        return await MapToResponse(updated, userNames, customerNames);
    }

    public async Task<InstallationResponse> UpdateAssetsAsync(int id, List<int>? deviceIds, List<int>? cableIds, int? updatedBy)
    {
        var installation = await _repo.GetInstallationByIdAsync(id);
        if (installation == null)
            throw new NotFoundException($"Installation with ID {id} not found");

        installation.UpdatedBy = updatedBy;
        installation.UpdatedAt = DateTime.UtcNow;
        var updated = await _repo.UpdateInstallationAsync(installation, deviceIds, cableIds);

        var userNames = await _repo.ResolveUserNamesAsync(new[] { updated.AssignedToUserId });
        var customerNames = updated.CustomerId.HasValue
            ? await _repo.ResolveCustomerNamesAsync(new[] { updated.CustomerId.Value })
            : new Dictionary<int, string>();
        return await MapToResponse(updated, userNames, customerNames);
    }

    public async Task DeleteAsync(int id)
    {
        var deleted = await _repo.DeleteInstallationAsync(id);
        if (!deleted)
            throw new NotFoundException($"Installation with ID {id} not found");
    }

    // ────────────────────────── Field attach / detach ──────────────────────────

    public async Task<InstallationResponse> AttachDeviceAsync(int id, int deviceId, double? gpsLat, double? gpsLng, int? updatedBy)
    {
        var installation = await _repo.GetInstallationByIdAsync(id)
            ?? throw new NotFoundException($"Installation with ID {id} not found");

        var device = await _repo.GetDeviceAsync(deviceId)
            ?? throw new NotFoundException($"Device with ID {deviceId} not found");

        if (device.Status != "in_stock")
            throw new ConflictException($"Device '{device.DeviceCode}' is not in stock (currently {device.Status}). Only in-stock devices can be installed.");
        if (await _repo.IsDeviceAttachedAsync(deviceId, id))
            throw new ConflictException($"Device '{device.DeviceCode}' is already attached to another installation.");

        ValidateCoordinates(gpsLat, gpsLng);

        await _repo.AddInstallationDeviceAsync(new InstallationDevice { InstallationId = id, DeviceId = deviceId });
        await _repo.UpdateDeviceInstallAsync(deviceId, "installed", gpsLat, gpsLng, DateTime.UtcNow);

        installation.UpdatedBy = updatedBy;
        installation.UpdatedAt = DateTime.UtcNow;
        await _repo.UpdateInstallationAsync(installation, null, null);
        return await BuildResponseAsync(installation);
    }

    public async Task<InstallationResponse> DetachDeviceAsync(int id, int deviceId, int? updatedBy)
    {
        var installation = await _repo.GetInstallationByIdAsync(id)
            ?? throw new NotFoundException($"Installation with ID {id} not found");

        var removed = await _repo.RemoveInstallationDeviceAsync(id, deviceId);
        if (!removed)
            throw new ConflictException("That device is not attached to this installation.");

        await _repo.ClearDeviceInstallAsync(deviceId);
        installation.UpdatedBy = updatedBy;
        installation.UpdatedAt = DateTime.UtcNow;
        await _repo.UpdateInstallationAsync(installation, null, null);
        return await BuildResponseAsync(installation);
    }

    public async Task<InstallationResponse> AttachCableAsync(int id, int cableId, double? fromLat, double? fromLng, int? updatedBy)
    {
        var installation = await _repo.GetInstallationByIdAsync(id)
            ?? throw new NotFoundException($"Installation with ID {id} not found");

        var cable = await _repo.GetCableAsync(cableId)
            ?? throw new NotFoundException($"Cable with ID {cableId} not found");

        if (cable.Status != "in_stock")
            throw new ConflictException($"Cable '{cable.CableCode}' is not in stock (currently {cable.Status}). Only in-stock cables can be installed.");
        if (await _repo.IsCableAttachedAsync(cableId, id))
            throw new ConflictException($"Cable '{cable.CableCode}' is already attached to another installation.");

        ValidateCoordinates(fromLat, fromLng);

        await _repo.AddInstallationCableAsync(new InstallationCable { InstallationId = id, CableId = cableId });
        await _repo.UpdateCableInstallAsync(cableId, "installed", fromLat, fromLng, DateTime.UtcNow);

        installation.UpdatedBy = updatedBy;
        installation.UpdatedAt = DateTime.UtcNow;
        await _repo.UpdateInstallationAsync(installation, null, null);
        return await BuildResponseAsync(installation);
    }

    public async Task<InstallationResponse> DetachCableAsync(int id, int cableId, int? updatedBy)
    {
        var installation = await _repo.GetInstallationByIdAsync(id)
            ?? throw new NotFoundException($"Installation with ID {id} not found");

        var removed = await _repo.RemoveInstallationCableAsync(id, cableId);
        if (!removed)
            throw new ConflictException("That cable is not attached to this installation.");

        await _repo.ClearCableInstallAsync(cableId);
        installation.UpdatedBy = updatedBy;
        installation.UpdatedAt = DateTime.UtcNow;
        await _repo.UpdateInstallationAsync(installation, null, null);
        return await BuildResponseAsync(installation);
    }

    private static void ValidateCoordinates(double? lat, double? lng)
    {
        if (lat is < -90 or > 90)
            throw new ConflictException("Latitude must be between -90 and 90");
        if (lng is < -180 or > 180)
            throw new ConflictException("Longitude must be between -180 and 180");
    }

    private async Task<InstallationResponse> BuildResponseAsync(Installation i)
    {
        var userNames = await _repo.ResolveUserNamesAsync(new[] { i.AssignedToUserId });
        var customerNames = i.CustomerId.HasValue
            ? await _repo.ResolveCustomerNamesAsync(new[] { i.CustomerId.Value })
            : new Dictionary<int, string>();
        return await MapToResponse(i, userNames, customerNames);
    }

    private async Task<InstallationResponse> MapToResponse(
        Installation i,
        IReadOnlyDictionary<int, string> userNames,
        IReadOnlyDictionary<int, string> customerNames)
    {
        var devices = await _repo.GetInstallationDevicesAsync(i.Id);
        var cables = await _repo.GetInstallationCablesAsync(i.Id);

        var attachedDevices = devices.Select(d => new AttachedDeviceResponse
        {
            Id = d.Id,
            DeviceCode = d.DeviceCode,
            Type = d.Type,
            Status = d.Status,
            GpsLat = d.GpsLat,
            GpsLng = d.GpsLng,
            InstalledAt = d.InstalledAt,
        }).ToList();

        var attachedCables = new List<AttachedCableResponse>();
        foreach (var cable in cables)
        {
            attachedCables.Add(new AttachedCableResponse
            {
                Id = cable.Id,
                CableCode = cable.CableCode,
                Type = cable.Type,
                Status = cable.Status,
                LengthMeters = cable.LengthMeters,
                FromLat = cable.FromLat,
                FromLng = cable.FromLng,
                ToLat = cable.ToLat,
                ToLng = cable.ToLng,
                PointsCount = await _repo.CountCablePointsAsync(cable.Id),
            });
        }

        return new InstallationResponse
        {
            Id = i.Id,
            Title = i.Title,
            Type = i.Type,
            Description = i.Description,
            Status = i.Status,
            AssignedToUserId = i.AssignedToUserId,
            AssignedToFullName = userNames.TryGetValue(i.AssignedToUserId, out var n) ? n : $"User #{i.AssignedToUserId}",
            CustomerId = i.CustomerId,
            CustomerFullName = i.CustomerId.HasValue && customerNames.TryGetValue(i.CustomerId.Value, out var c) ? c : null,
            GpsStartLat = i.GpsStartLat,
            GpsStartLng = i.GpsStartLng,
            GpsEndLat = i.GpsEndLat,
            GpsEndLng = i.GpsEndLng,
            ExpectedBy = i.ExpectedBy,
            StartedAt = i.StartedAt,
            CompletedAt = i.CompletedAt,
            Devices = attachedDevices,
            Cables = attachedCables,
            CreatedBy = i.CreatedBy,
            CreatedAt = i.CreatedAt,
            UpdatedAt = i.UpdatedAt,
        };
    }
}
