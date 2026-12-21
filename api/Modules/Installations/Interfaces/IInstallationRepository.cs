using InternetProvider.Api.Common;
using InternetProvider.Api.Modules.Installations.Core.Models;
using InternetProvider.Api.Modules.Installations.Dtos;
using InternetProvider.Api.Modules.Network.Core.Models;

namespace InternetProvider.Api.Modules.Installations.Interfaces;

public interface IInstallationRepository
{
    Task<PaginatedResponse<Installation>> GetInstallationsAsync(
        int page = 1, int pageSize = 10, string? search = null, string? status = null,
        string? type = null, bool myOnly = false, int? userId = null, string? sortBy = null, bool sortDesc = false);

    Task<Installation?> GetInstallationByIdAsync(int id);

    /// <summary>True when the customer already has an assigned, in-progress or completed installation.</summary>
    Task<bool> HasActiveInstallationForCustomerAsync(int customerId);

    Task<Installation> CreateInstallationAsync(Installation installation, List<int> deviceIds, List<int> cableIds);
    Task<Installation> UpdateInstallationAsync(Installation installation, List<int>? deviceIds, List<int>? cableIds);
    Task<bool> DeleteInstallationAsync(int id);
    Task<List<Device>> GetInstallationDevicesAsync(int installationId);
    Task<List<Cable>> GetInstallationCablesAsync(int installationId);
    Task<Dictionary<int, string>> ResolveUserNamesAsync(IEnumerable<int> userIds);
    Task<Dictionary<int, string>> ResolveCustomerNamesAsync(IEnumerable<int> customerIds);

    // ── Field attach / detach (stock devices & cables) ──
    Task<Device?> GetDeviceAsync(int deviceId);
    Task<Cable?> GetCableAsync(int cableId);
    Task<bool> IsDeviceAttachedAsync(int deviceId, int? exceptInstallationId = null);
    Task<bool> IsCableAttachedAsync(int cableId, int? exceptInstallationId = null);
    Task AddInstallationDeviceAsync(InstallationDevice row);
    Task<bool> RemoveInstallationDeviceAsync(int installationId, int deviceId);
    Task AddInstallationCableAsync(InstallationCable row);
    Task<bool> RemoveInstallationCableAsync(int installationId, int cableId);
    Task UpdateDeviceInstallAsync(int deviceId, string status, double? gpsLat, double? gpsLng, DateTime? installedAt);
    Task UpdateCableInstallAsync(int cableId, string status, double? fromLat, double? fromLng, DateTime? installedAt);
    Task ClearDeviceInstallAsync(int deviceId);
    Task ClearCableInstallAsync(int cableId);
    Task<int> CountCablePointsAsync(int cableId);

    Task<List<MaintenanceLog>> GetMaintenanceLogsAsync(string entityType, int entityId);
    Task<MaintenanceLog?> GetMaintenanceLogByIdAsync(int id);
    Task<MaintenanceLog> AddMaintenanceLogAsync(MaintenanceLog log);
    Task<MaintenanceLog> UpdateMaintenanceLogAsync(MaintenanceLog log);
    Task<bool> DeleteMaintenanceLogAsync(int id);

    Task<List<TechnicianResponse>> GetTechniciansAsync();
}
