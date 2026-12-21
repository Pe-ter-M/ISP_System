using InternetProvider.Api.Common;
using InternetProvider.Api.Modules.Installations.Dtos;

namespace InternetProvider.Api.Modules.Installations.Interfaces;

public interface IInstallationService
{
    Task<PaginatedResponse<InstallationResponse>> GetAllAsync(
        int page = 1, int pageSize = 10, string? search = null, string? status = null,
        string? type = null, bool myOnly = false, int? userId = null, string? sortBy = null, bool sortDesc = false);
    Task<InstallationResponse> GetByIdAsync(int id);
    Task<InstallationResponse> CreateAsync(CreateInstallationRequest request, int? createdBy);
    Task<InstallationResponse> UpdateAsync(int id, UpdateInstallationRequest request, int? updatedBy);
    Task<InstallationResponse> UpdateStatusAsync(int id, string status, int? updatedBy);
    Task<InstallationResponse> UpdateAssetsAsync(int id, List<int>? deviceIds, List<int>? cableIds, int? updatedBy);
    Task<InstallationResponse> AttachDeviceAsync(int id, int deviceId, double? gpsLat, double? gpsLng, int? updatedBy);
    Task<InstallationResponse> DetachDeviceAsync(int id, int deviceId, int? updatedBy);
    Task<InstallationResponse> AttachCableAsync(int id, int cableId, double? fromLat, double? fromLng, int? updatedBy);
    Task<InstallationResponse> DetachCableAsync(int id, int cableId, int? updatedBy);
    Task DeleteAsync(int id);
}

public interface IMaintenanceService
{
    Task<List<MaintenanceLogResponse>> GetLogsAsync(string entityType, int entityId);
    Task<MaintenanceLogResponse> CreateAsync(CreateMaintenanceLogRequest request, int performedBy);
    Task<MaintenanceLogResponse> UpdateAsync(int id, UpdateMaintenanceLogRequest request);
    Task DeleteAsync(int id);
}

public interface ITechnicianService
{
    Task<List<TechnicianResponse>> GetTechniciansAsync();
}
