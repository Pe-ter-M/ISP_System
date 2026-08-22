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
    Task<Installation> CreateInstallationAsync(Installation installation, List<int> deviceIds, List<int> cableIds);
    Task<Installation> UpdateInstallationAsync(Installation installation, List<int>? deviceIds, List<int>? cableIds);
    Task<bool> DeleteInstallationAsync(int id);
    Task<List<Device>> GetInstallationDevicesAsync(int installationId);
    Task<List<Cable>> GetInstallationCablesAsync(int installationId);
    Task<Dictionary<int, string>> ResolveUserNamesAsync(IEnumerable<int> userIds);
    Task<Dictionary<int, string>> ResolveCustomerNamesAsync(IEnumerable<int> customerIds);

    Task<List<MaintenanceLog>> GetMaintenanceLogsAsync(string entityType, int entityId);
    Task<MaintenanceLog?> GetMaintenanceLogByIdAsync(int id);
    Task<MaintenanceLog> AddMaintenanceLogAsync(MaintenanceLog log);
    Task<MaintenanceLog> UpdateMaintenanceLogAsync(MaintenanceLog log);
    Task<bool> DeleteMaintenanceLogAsync(int id);

    Task<List<TechnicianResponse>> GetTechniciansAsync();
}
