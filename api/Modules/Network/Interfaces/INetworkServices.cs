using InternetProvider.Api.Common;
using InternetProvider.Api.Modules.Network.Dtos;

namespace InternetProvider.Api.Modules.Network.Interfaces;

public interface IDeviceService
{
    Task<PaginatedResponse<DeviceResponse>> GetAllAsync(int page = 1, int pageSize = 10, string? search = null, string? type = null, string? status = null, string? sortBy = null, bool sortDesc = false);
    Task<DeviceResponse> GetByIdAsync(int id);
    Task<DeviceResponse> CreateAsync(CreateDeviceRequest request);
    Task<DeviceResponse> UpdateAsync(int id, UpdateDeviceRequest request);
    Task DeleteAsync(int id);
    Task<DeviceStatsResponse> GetStatsAsync();
}

public interface ICableService
{
    Task<PaginatedResponse<CableResponse>> GetAllAsync(int page = 1, int pageSize = 10, string? search = null, string? type = null, string? status = null, string? sortBy = null, bool sortDesc = false);
    Task<CableResponse> GetByIdAsync(int id);
    Task<CableResponse> CreateAsync(CreateCableRequest request);
    Task<CableResponse> UpdateAsync(int id, UpdateCableRequest request);
    Task DeleteAsync(int id);
    Task<CableStatsResponse> GetStatsAsync();

    // ── Post-to-post path ──
    Task<List<CablePointResponse>> GetPointsAsync(int cableId);
    Task<CablePointResponse> AddPointAsync(int cableId, CablePointRequest request);
    Task<CablePointResponse> UpdatePointAsync(int pointId, UpdateCablePointRequest request);
    Task DeletePointAsync(int pointId);
}

public interface INetworkMapService
{
    Task<NetworkMapResponse> GetMapAsync();
}
