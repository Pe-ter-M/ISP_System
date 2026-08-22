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

    private async Task<InstallationResponse> MapToResponse(
        Installation i,
        IReadOnlyDictionary<int, string> userNames,
        IReadOnlyDictionary<int, string> customerNames)
    {
        var devices = await _repo.GetInstallationDevicesAsync(i.Id);
        var cables = await _repo.GetInstallationCablesAsync(i.Id);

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
            Devices = devices.Select(d => new AttachedDeviceResponse
            {
                Id = d.Id,
                DeviceCode = d.DeviceCode,
                Type = d.Type,
                Status = d.Status,
            }).ToList(),
            Cables = cables.Select(c => new AttachedCableResponse
            {
                Id = c.Id,
                CableCode = c.CableCode,
                Type = c.Type,
                Status = c.Status,
            }).ToList(),
            CreatedBy = i.CreatedBy,
            CreatedAt = i.CreatedAt,
            UpdatedAt = i.UpdatedAt,
        };
    }
}
