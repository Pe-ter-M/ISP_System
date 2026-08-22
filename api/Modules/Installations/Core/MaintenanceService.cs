using InternetProvider.Api.Common;
using InternetProvider.Api.Services;
using InternetProvider.Api.Modules.Installations.Interfaces;
using InternetProvider.Api.Modules.Installations.Core.Models;
using InternetProvider.Api.Modules.Installations.Dtos;

namespace InternetProvider.Api.Modules.Installations.Core;

public class MaintenanceService : IMaintenanceService
{
    private readonly IInstallationRepository _repo;
    private readonly ILogger<MaintenanceService> _log;

    public MaintenanceService(IInstallationRepository repo, ILogger<MaintenanceService> log)
    {
        _repo = repo;
        _log = log;
    }

    private static readonly string[] ValidActions = { "installed", "maintained", "repaired", "inspected" };

    public async Task<List<MaintenanceLogResponse>> GetLogsAsync(string entityType, int entityId)
    {
        var type = entityType.Trim().ToLower();
        if (type is not ("device" or "cable"))
            throw new ConflictException("Entity type must be 'device' or 'cable'");

        var logs = await _repo.GetMaintenanceLogsAsync(type, entityId);
        var userIds = logs.Select(l => l.PerformedByUserId).Distinct().ToList();
        var userNames = await _repo.ResolveUserNamesAsync(userIds);

        return logs.Select(l => MapToResponse(l, userNames)).ToList();
    }

    public async Task<MaintenanceLogResponse> CreateAsync(CreateMaintenanceLogRequest request, int performedBy)
    {
        var type = request.EntityType.Trim().ToLower();
        if (type is not ("device" or "cable"))
            throw new ConflictException("Entity type must be 'device' or 'cable'");

        var action = request.Action.Trim().ToLower();
        if (!ValidActions.Contains(action))
            throw new ConflictException("Invalid action. Choose 'installed', 'maintained', 'repaired', or 'inspected'.");

        var log = new MaintenanceLog
        {
            EntityType = type,
            EntityId = request.EntityId,
            Action = action,
            Notes = request.Notes,
            PerformedByUserId = performedBy,
            WorkedAt = request.WorkedAt ?? DateTime.UtcNow,
        };

        var created = await _repo.AddMaintenanceLogAsync(log);
        var userNames = await _repo.ResolveUserNamesAsync(new[] { created.PerformedByUserId });
        return MapToResponse(created, userNames);
    }

    public async Task<MaintenanceLogResponse> UpdateAsync(int id, UpdateMaintenanceLogRequest request)
    {
        var log = await _repo.GetMaintenanceLogByIdAsync(id);
        if (log == null)
            throw new NotFoundException($"Maintenance log with ID {id} not found");

        if (!string.IsNullOrWhiteSpace(request.Action))
        {
            var action = request.Action.Trim().ToLower();
            if (!ValidActions.Contains(action))
                throw new ConflictException("Invalid action. Choose 'installed', 'maintained', 'repaired', or 'inspected'.");
            log.Action = action;
        }
        if (request.Notes != null) log.Notes = request.Notes;
        if (request.WorkedAt.HasValue) log.WorkedAt = request.WorkedAt.Value;

        var updated = await _repo.UpdateMaintenanceLogAsync(log);
        var userNames = await _repo.ResolveUserNamesAsync(new[] { updated.PerformedByUserId });
        return MapToResponse(updated, userNames);
    }

    public async Task DeleteAsync(int id)
    {
        var deleted = await _repo.DeleteMaintenanceLogAsync(id);
        if (!deleted)
            throw new NotFoundException($"Maintenance log with ID {id} not found");
    }

    private static MaintenanceLogResponse MapToResponse(MaintenanceLog m, IReadOnlyDictionary<int, string> userNames)
    {
        return new MaintenanceLogResponse
        {
            Id = m.Id,
            EntityType = m.EntityType,
            EntityId = m.EntityId,
            Action = m.Action,
            Notes = m.Notes,
            PerformedByUserId = m.PerformedByUserId,
            PerformedByFullName = userNames.TryGetValue(m.PerformedByUserId, out var n) ? n : $"User #{m.PerformedByUserId}",
            WorkedAt = m.WorkedAt,
            CreatedAt = m.CreatedAt,
        };
    }
}
