using Microsoft.EntityFrameworkCore;
using InternetProvider.Api.Common;
using InternetProvider.Api.Modules.Infrastructure.Core;
using InternetProvider.Api.Modules.Network.Interfaces;
using InternetProvider.Api.Modules.Network.Core.Models;
using InternetProvider.Api.Modules.Network.Dtos;

namespace InternetProvider.Api.Modules.Network.Core;

public class NetworkRepository : INetworkRepository
{
    private readonly AppDbContext _db;
    private readonly ILogger<NetworkRepository> _log;

    public NetworkRepository(AppDbContext db, ILogger<NetworkRepository> log)
    {
        _db = db;
        _log = log;
    }

    // ────────────────────────── Devices ──────────────────────────

    public async Task<Device?> GetDeviceByIdAsync(int id)
    {
        return await _db.Devices.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id);
    }

    public async Task<PaginatedResponse<Device>> GetDevicesAsync(
        int page = 1, int pageSize = 10, string? search = null, string? type = null,
        string? status = null, string? sortBy = null, bool sortDesc = false)
    {
        var query = _db.Devices.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(d =>
                d.DeviceCode.ToLower().Contains(term) ||
                d.Type.ToLower().Contains(term) ||
                (d.Model != null && d.Model.ToLower().Contains(term)) ||
                (d.SerialNumber != null && d.SerialNumber.ToLower().Contains(term)) ||
                (d.Description != null && d.Description.ToLower().Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(type))
            query = query.Where(d => d.Type == type);

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(d => d.Status == status);

        query = (sortBy?.ToLower()) switch
        {
            "devicecode" or "code" => sortDesc ? query.OrderByDescending(d => d.DeviceCode) : query.OrderBy(d => d.DeviceCode),
            "type" => sortDesc ? query.OrderByDescending(d => d.Type) : query.OrderBy(d => d.Type),
            "status" => sortDesc ? query.OrderByDescending(d => d.Status) : query.OrderBy(d => d.Status),
            "updated" => sortDesc ? query.OrderByDescending(d => d.UpdatedAt) : query.OrderBy(d => d.UpdatedAt),
            _ => query.OrderByDescending(d => d.Id),
        };

        var totalCount = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        return new PaginatedResponse<Device>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
        };
    }

    public async Task<Device> CreateDeviceAsync(Device device)
    {
        _db.Devices.Add(device);
        await _db.SaveChangesAsync();
        return (await GetDeviceByIdAsync(device.Id))!;
    }

    public async Task<Device> UpdateDeviceAsync(Device device)
    {
        _db.Devices.Update(device);
        await _db.SaveChangesAsync();
        return (await GetDeviceByIdAsync(device.Id))!;
    }

    public async Task<bool> DeleteDeviceAsync(int id)
    {
        var device = await _db.Devices.FirstOrDefaultAsync(d => d.Id == id);
        if (device == null) return false;
        _db.Devices.Remove(device);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeviceCodeExistsAsync(string deviceCode, int? excludeId = null)
    {
        return await _db.Devices.AsNoTracking()
            .AnyAsync(d => d.DeviceCode == deviceCode && (!excludeId.HasValue || d.Id != excludeId.Value));
    }

    public async Task<List<Device>> GetAllDevicesAsync()
    {
        return await _db.Devices.AsNoTracking().OrderBy(d => d.DeviceCode).ToListAsync();
    }

    public async Task<DeviceStatsResponse> GetDeviceStatsAsync()
    {
        var total = await _db.Devices.CountAsync();
        var inStock = await _db.Devices.CountAsync(d => d.Status == "in_stock");
        var installed = await _db.Devices.CountAsync(d => d.Status == "installed");
        var maintenance = await _db.Devices.CountAsync(d => d.Status == "maintenance");
        var retired = await _db.Devices.CountAsync(d => d.Status == "retired");

        return new DeviceStatsResponse(total, inStock, installed, maintenance, retired);
    }

    // ────────────────────────── Cables ──────────────────────────

    public async Task<Cable?> GetCableByIdAsync(int id)
    {
        return await _db.Cables.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<PaginatedResponse<Cable>> GetCablesAsync(
        int page = 1, int pageSize = 10, string? search = null, string? type = null,
        string? status = null, string? sortBy = null, bool sortDesc = false)
    {
        var query = _db.Cables.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(c =>
                c.CableCode.ToLower().Contains(term) ||
                c.Type.ToLower().Contains(term) ||
                c.FromLabel.ToLower().Contains(term) ||
                c.ToLabel.ToLower().Contains(term) ||
                (c.Description != null && c.Description.ToLower().Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(type))
            query = query.Where(c => c.Type == type);

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(c => c.Status == status);

        query = (sortBy?.ToLower()) switch
        {
            "cablecode" or "code" => sortDesc ? query.OrderByDescending(c => c.CableCode) : query.OrderBy(c => c.CableCode),
            "type" => sortDesc ? query.OrderByDescending(c => c.Type) : query.OrderBy(c => c.Type),
            "status" => sortDesc ? query.OrderByDescending(c => c.Status) : query.OrderBy(c => c.Status),
            "length" => sortDesc ? query.OrderByDescending(c => c.LengthMeters) : query.OrderBy(c => c.LengthMeters),
            "updated" => sortDesc ? query.OrderByDescending(c => c.UpdatedAt) : query.OrderBy(c => c.UpdatedAt),
            _ => query.OrderByDescending(c => c.Id),
        };

        var totalCount = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        return new PaginatedResponse<Cable>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
        };
    }

    public async Task<Cable> CreateCableAsync(Cable cable)
    {
        _db.Cables.Add(cable);
        await _db.SaveChangesAsync();
        return (await GetCableByIdAsync(cable.Id))!;
    }

    public async Task<Cable> UpdateCableAsync(Cable cable)
    {
        _db.Cables.Update(cable);
        await _db.SaveChangesAsync();
        return (await GetCableByIdAsync(cable.Id))!;
    }

    public async Task<bool> DeleteCableAsync(int id)
    {
        var cable = await _db.Cables.FirstOrDefaultAsync(c => c.Id == id);
        if (cable == null) return false;
        _db.Cables.Remove(cable);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> CableCodeExistsAsync(string cableCode, int? excludeId = null)
    {
        return await _db.Cables.AsNoTracking()
            .AnyAsync(c => c.CableCode == cableCode && (!excludeId.HasValue || c.Id != excludeId.Value));
    }

    public async Task<List<Cable>> GetAllCablesAsync()
    {
        return await _db.Cables.AsNoTracking().OrderBy(c => c.CableCode).ToListAsync();
    }

    public async Task<CableStatsResponse> GetCableStatsAsync()
    {
        var total = await _db.Cables.CountAsync();
        var planned = await _db.Cables.CountAsync(c => c.Status == "planned");
        var installed = await _db.Cables.CountAsync(c => c.Status == "installed");
        var active = await _db.Cables.CountAsync(c => c.Status == "active");
        var retired = await _db.Cables.CountAsync(c => c.Status == "retired");

        return new CableStatsResponse(total, planned, installed, active, retired);
    }

    public async Task<Dictionary<int, string>> ResolveCustomerNamesAsync(IEnumerable<int> customerIds)
    {
        var ids = customerIds.Distinct().ToList();
        if (ids.Count == 0) return new Dictionary<int, string>();

        return await _db.Customers.AsNoTracking()
            .Include(c => c.User)
            .Where(c => ids.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, c => c.User != null ? c.User.FullName : $"Customer #{c.Id}");
    }

    public async Task<NetworkMapResponse> GetNetworkMapDataAsync()
    {
        var customers = await _db.Customers.AsNoTracking()
            .Include(c => c.User)
            .Where(c => c.GpsLat != null && c.GpsLng != null)
            .Select(c => new NetworkMapCustomer(
                c.Id,
                c.User != null ? c.User.FullName : $"Customer #{c.Id}",
                c.CustomerCode,
                c.GpsLat,
                c.GpsLng))
            .ToListAsync();

        var devices = await _db.Devices.AsNoTracking()
            .Where(d => d.GpsLat != null && d.GpsLng != null)
            .Select(d => new NetworkMapDevice(
                d.Id,
                d.DeviceCode,
                d.Type,
                d.Status,
                d.GpsLat,
                d.GpsLng))
            .ToListAsync();

        var cables = await _db.Cables.AsNoTracking()
            .Where(c => c.FromLat != null && c.FromLng != null && c.ToLat != null && c.ToLng != null)
            .Select(c => new NetworkMapCable(
                c.Id,
                c.CableCode,
                c.Type,
                c.Status,
                c.FromLabel,
                c.ToLabel,
                c.FromLat,
                c.FromLng,
                c.ToLat,
                c.ToLng))
            .ToListAsync();

        return new NetworkMapResponse(customers, devices, cables);
    }
}
