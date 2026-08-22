using Microsoft.EntityFrameworkCore;
using InternetProvider.Api.Common;
using InternetProvider.Api.Services;
using InternetProvider.Api.Modules.Infrastructure.Core;
using InternetProvider.Api.Modules.Installations.Interfaces;
using InternetProvider.Api.Modules.Installations.Core.Models;
using InternetProvider.Api.Modules.Installations.Dtos;
using InternetProvider.Api.Modules.Network.Core.Models;

namespace InternetProvider.Api.Modules.Installations.Core;

public class InstallationRepository : IInstallationRepository
{
    private readonly AppDbContext _db;
    private readonly ILogger<InstallationRepository> _log;

    public InstallationRepository(AppDbContext db, ILogger<InstallationRepository> log)
    {
        _db = db;
        _log = log;
    }

    // ────────────────────────── Installations ──────────────────────────

    public async Task<PaginatedResponse<Installation>> GetInstallationsAsync(
        int page = 1, int pageSize = 10, string? search = null, string? status = null,
        string? type = null, bool myOnly = false, int? userId = null, string? sortBy = null, bool sortDesc = false)
    {
        var query = _db.Installations.AsNoTracking().AsQueryable();

        if (myOnly && userId.HasValue)
            query = query.Where(i => i.AssignedToUserId == userId.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(i =>
                i.Title.ToLower().Contains(term) ||
                (i.Description != null && i.Description.ToLower().Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(i => i.Status == status.Trim().ToLower());

        if (!string.IsNullOrWhiteSpace(type))
            query = query.Where(i => i.Type == type.Trim().ToLower());

        query = (sortBy?.ToLower()) switch
        {
            "title" => sortDesc ? query.OrderByDescending(i => i.Title) : query.OrderBy(i => i.Title),
            "status" => sortDesc ? query.OrderByDescending(i => i.Status) : query.OrderBy(i => i.Status),
            "type" => sortDesc ? query.OrderByDescending(i => i.Type) : query.OrderBy(i => i.Type),
            "expected" => sortDesc ? query.OrderByDescending(i => i.ExpectedBy) : query.OrderBy(i => i.ExpectedBy),
            "updated" => sortDesc ? query.OrderByDescending(i => i.UpdatedAt) : query.OrderBy(i => i.UpdatedAt),
            _ => query.OrderByDescending(i => i.CreatedAt),
        };

        var totalCount = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        return new PaginatedResponse<Installation>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
        };
    }

    public async Task<Installation?> GetInstallationByIdAsync(int id)
    {
        return await _db.Installations.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id);
    }

    public async Task<Installation> CreateInstallationAsync(Installation installation, List<int> deviceIds, List<int> cableIds)
    {
        _db.Installations.Add(installation);
        await _db.SaveChangesAsync();

        foreach (var d in deviceIds.Distinct())
            _db.InstallationDevices.Add(new InstallationDevice { InstallationId = installation.Id, DeviceId = d });
        foreach (var c in cableIds.Distinct())
            _db.InstallationCables.Add(new InstallationCable { InstallationId = installation.Id, CableId = c });
        await _db.SaveChangesAsync();

        return (await GetInstallationByIdAsync(installation.Id))!;
    }

    public async Task<Installation> UpdateInstallationAsync(Installation installation, List<int>? deviceIds, List<int>? cableIds)
    {
        _db.Installations.Update(installation);

        if (deviceIds != null)
        {
            _db.InstallationDevices.RemoveRange(
                _db.InstallationDevices.Where(x => x.InstallationId == installation.Id));
            foreach (var d in deviceIds.Distinct())
                _db.InstallationDevices.Add(new InstallationDevice { InstallationId = installation.Id, DeviceId = d });
        }

        if (cableIds != null)
        {
            _db.InstallationCables.RemoveRange(
                _db.InstallationCables.Where(x => x.InstallationId == installation.Id));
            foreach (var c in cableIds.Distinct())
                _db.InstallationCables.Add(new InstallationCable { InstallationId = installation.Id, CableId = c });
        }

        await _db.SaveChangesAsync();
        return (await GetInstallationByIdAsync(installation.Id))!;
    }

    public async Task<bool> DeleteInstallationAsync(int id)
    {
        var installation = await _db.Installations.FirstOrDefaultAsync(i => i.Id == id);
        if (installation == null) return false;

        _db.InstallationDevices.RemoveRange(
            _db.InstallationDevices.Where(x => x.InstallationId == id));
        _db.InstallationCables.RemoveRange(
            _db.InstallationCables.Where(x => x.InstallationId == id));
        _db.Installations.Remove(installation);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<List<Device>> GetInstallationDevicesAsync(int installationId)
    {
        return await _db.InstallationDevices.AsNoTracking()
            .Where(x => x.InstallationId == installationId)
            .Join(_db.Devices, x => x.DeviceId, d => d.Id, (x, d) => d)
            .OrderBy(d => d.DeviceCode)
            .ToListAsync();
    }

    public async Task<List<Cable>> GetInstallationCablesAsync(int installationId)
    {
        return await _db.InstallationCables.AsNoTracking()
            .Where(x => x.InstallationId == installationId)
            .Join(_db.Cables, x => x.CableId, c => c.Id, (x, c) => c)
            .OrderBy(c => c.CableCode)
            .ToListAsync();
    }

    // ────────────────────────── Maintenance logs ──────────────────────────

    public async Task<List<MaintenanceLog>> GetMaintenanceLogsAsync(string entityType, int entityId)
    {
        return await _db.MaintenanceLogs.AsNoTracking()
            .Where(m => m.EntityType == entityType.Trim().ToLower() && m.EntityId == entityId)
            .OrderByDescending(m => m.WorkedAt)
            .ToListAsync();
    }

    public async Task<MaintenanceLog?> GetMaintenanceLogByIdAsync(int id)
    {
        return await _db.MaintenanceLogs.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
    }

    public async Task<MaintenanceLog> AddMaintenanceLogAsync(MaintenanceLog log)
    {
        _db.MaintenanceLogs.Add(log);
        await _db.SaveChangesAsync();
        return (await GetMaintenanceLogByIdAsync(log.Id))!;
    }

    public async Task<MaintenanceLog> UpdateMaintenanceLogAsync(MaintenanceLog log)
    {
        _db.MaintenanceLogs.Update(log);
        await _db.SaveChangesAsync();
        return (await GetMaintenanceLogByIdAsync(log.Id))!;
    }

    public async Task<bool> DeleteMaintenanceLogAsync(int id)
    {
        var log = await _db.MaintenanceLogs.FirstOrDefaultAsync(m => m.Id == id);
        if (log == null) return false;
        _db.MaintenanceLogs.Remove(log);
        await _db.SaveChangesAsync();
        return true;
    }

    // ────────────────────────── Name resolution ──────────────────────────

    public async Task<Dictionary<int, string>> ResolveUserNamesAsync(IEnumerable<int> userIds)
    {
        var ids = userIds.Distinct().ToList();
        if (ids.Count == 0) return new Dictionary<int, string>();
        return await _db.Users.AsNoTracking()
            .Where(u => ids.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.FullName);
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

    // ────────────────────────── Technicians ──────────────────────────

    public async Task<List<TechnicianResponse>> GetTechniciansAsync()
    {
        var head = RoleNames.Of(SystemRole.HeadTechnician);
        var field = RoleNames.Of(SystemRole.FieldTechnician);

        var staff = await _db.Staff.AsNoTracking()
            .Include(s => s.User).ThenInclude(u => u!.Role)
            .Where(s => s.User != null && s.User.Role != null &&
                (s.User.Role.Name == head || s.User.Role.Name == field))
            .Select(s => new { s.UserId, s.User!.FullName, RoleName = s.User.Role!.Name })
            .ToListAsync();

        var open = await _db.Installations.AsNoTracking()
            .Where(i => i.Status == "assigned" || i.Status == "in_progress")
            .GroupBy(i => i.AssignedToUserId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.UserId, x => x.Count);

        return staff
            .Select(s => new TechnicianResponse(
                s.UserId,
                s.FullName,
                s.RoleName,
                open.TryGetValue(s.UserId, out var c) ? c : 0))
            .OrderBy(t => t.RoleName)
            .ThenBy(t => t.FullName)
            .ToList();
    }
}
