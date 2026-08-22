using Microsoft.EntityFrameworkCore;
using InternetProvider.Api.Common;
using InternetProvider.Api.Modules.Network.Dtos;
using InternetProvider.Api.Modules.Network.Interfaces;
using InternetProvider.Api.Modules.Network.Core.Models;
using InternetProvider.Api.Services;

namespace InternetProvider.Api.Modules.Network.Core;

public class DeviceService : IDeviceService
{
    private readonly INetworkRepository _repo;
    private readonly ILogger<DeviceService> _log;

    public DeviceService(INetworkRepository repo, ILogger<DeviceService> log)
    {
        _repo = repo;
        _log = log;
    }

    public async Task<PaginatedResponse<DeviceResponse>> GetAllAsync(
        int page = 1, int pageSize = 10, string? search = null, string? type = null,
        string? status = null, string? sortBy = null, bool sortDesc = false)
    {
        _log.LogDebug("Getting devices page {Page} size {PageSize}", page, pageSize);
        var result = await _repo.GetDevicesAsync(page, pageSize, search, type, status, sortBy, sortDesc);
        var names = await _repo.ResolveCustomerNamesAsync(result.Items.Where(d => d.CustomerId.HasValue).Select(d => d.CustomerId!.Value));

        return new PaginatedResponse<DeviceResponse>
        {
            Items = result.Items.Select(d => MapToResponse(d, names)).ToList(),
            TotalCount = result.TotalCount,
            Page = result.Page,
            PageSize = result.PageSize,
        };
    }

    public async Task<DeviceResponse> GetByIdAsync(int id)
    {
        var device = await _repo.GetDeviceByIdAsync(id);
        if (device == null)
            throw new NotFoundException($"Device with ID {id} not found");

        var names = await _repo.ResolveCustomerNamesAsync(device.CustomerId.HasValue ? new[] { device.CustomerId.Value } : Array.Empty<int>());
        return MapToResponse(device, names);
    }

    public async Task<DeviceResponse> CreateAsync(CreateDeviceRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.DeviceCode))
            throw new ConflictException("Device code is required");
        if (string.IsNullOrWhiteSpace(request.Type))
            throw new ConflictException("Device type is required");

        var status = string.IsNullOrWhiteSpace(request.Status) ? "in_stock" : request.Status.Trim().ToLower();
        if (status is not ("in_stock" or "installed" or "maintenance" or "retired"))
            throw new ConflictException("Invalid device status. Choose 'in_stock', 'installed', 'maintenance', or 'retired'.");

        if (await _repo.DeviceCodeExistsAsync(request.DeviceCode.Trim()))
            throw new ConflictException($"Device code '{request.DeviceCode}' is already in use.");

        var now = DateTime.UtcNow;
        var device = new Device
        {
            DeviceCode = request.DeviceCode.Trim(),
            Type = request.Type.Trim(),
            Model = request.Model,
            SerialNumber = request.SerialNumber,
            Status = status,
            Description = request.Description,
            GpsLat = request.GpsLat,
            GpsLng = request.GpsLng,
            CustomerId = request.CustomerId,
            InstalledAt = request.InstalledAt,
            CostCents = request.CostCents,
            CreatedAt = now,
            UpdatedAt = now,
        };

        var created = await _repo.CreateDeviceAsync(device);
        var names = await _repo.ResolveCustomerNamesAsync(created.CustomerId.HasValue ? new[] { created.CustomerId.Value } : Array.Empty<int>());
        return MapToResponse(created, names);
    }

    public async Task<DeviceResponse> UpdateAsync(int id, UpdateDeviceRequest request)
    {
        var device = await _repo.GetDeviceByIdAsync(id);
        if (device == null)
            throw new NotFoundException($"Device with ID {id} not found");

        if (!string.IsNullOrWhiteSpace(request.DeviceCode) && request.DeviceCode.Trim() != device.DeviceCode &&
            await _repo.DeviceCodeExistsAsync(request.DeviceCode.Trim(), id))
            throw new ConflictException($"Device code '{request.DeviceCode}' is already in use.");

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            var status = request.Status.Trim().ToLower();
            if (status is not ("in_stock" or "installed" or "maintenance" or "retired"))
                throw new ConflictException("Invalid device status. Choose 'in_stock', 'installed', 'maintenance', or 'retired'.");
            device.Status = status;
        }

        if (!string.IsNullOrWhiteSpace(request.DeviceCode)) device.DeviceCode = request.DeviceCode.Trim();
        if (!string.IsNullOrWhiteSpace(request.Type)) device.Type = request.Type.Trim();
        if (request.Model != null) device.Model = request.Model;
        if (request.SerialNumber != null) device.SerialNumber = request.SerialNumber;
        if (request.Description != null) device.Description = request.Description;
        if (request.GpsLat.HasValue) device.GpsLat = request.GpsLat;
        if (request.GpsLng.HasValue) device.GpsLng = request.GpsLng;
        if (request.CustomerId.HasValue) device.CustomerId = request.CustomerId;
        if (request.InstalledAt.HasValue) device.InstalledAt = request.InstalledAt;
        if (request.CostCents.HasValue) device.CostCents = request.CostCents;
        device.UpdatedAt = DateTime.UtcNow;

        var updated = await _repo.UpdateDeviceAsync(device);
        var names = await _repo.ResolveCustomerNamesAsync(updated.CustomerId.HasValue ? new[] { updated.CustomerId.Value } : Array.Empty<int>());
        return MapToResponse(updated, names);
    }

    public async Task DeleteAsync(int id)
    {
        var deleted = await _repo.DeleteDeviceAsync(id);
        if (!deleted)
            throw new NotFoundException($"Device with ID {id} not found");
    }

    public async Task<DeviceStatsResponse> GetStatsAsync()
    {
        return await _repo.GetDeviceStatsAsync();
    }

    private static DeviceResponse MapToResponse(Device d, IReadOnlyDictionary<int, string> names)
    {
        return new DeviceResponse
        {
            Id = d.Id,
            DeviceCode = d.DeviceCode,
            Type = d.Type,
            Model = d.Model,
            SerialNumber = d.SerialNumber,
            Status = d.Status,
            Description = d.Description,
            GpsLat = d.GpsLat,
            GpsLng = d.GpsLng,
            CustomerId = d.CustomerId,
            CustomerFullName = d.CustomerId.HasValue && names.TryGetValue(d.CustomerId.Value, out var n) ? n : null,
            InstalledAt = d.InstalledAt,
            CostCents = d.CostCents,
            CreatedAt = d.CreatedAt,
            UpdatedAt = d.UpdatedAt,
        };
    }
}
