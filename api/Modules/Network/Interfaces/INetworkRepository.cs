using InternetProvider.Api.Common;
using InternetProvider.Api.Modules.Network.Core.Models;
using InternetProvider.Api.Modules.Network.Dtos;

namespace InternetProvider.Api.Modules.Network.Interfaces;

public interface INetworkRepository
{
    // ── Devices ──
    Task<Device?> GetDeviceByIdAsync(int id);
    Task<PaginatedResponse<Device>> GetDevicesAsync(int page = 1, int pageSize = 10, string? search = null, string? type = null, string? status = null, string? sortBy = null, bool sortDesc = false);
    Task<Device> CreateDeviceAsync(Device device);
    Task<Device> UpdateDeviceAsync(Device device);
    Task<bool> DeleteDeviceAsync(int id);
    Task<bool> DeviceCodeExistsAsync(string deviceCode, int? excludeId = null);
    Task<List<Device>> GetAllDevicesAsync();
    Task<DeviceStatsResponse> GetDeviceStatsAsync();

    // ── Cables ──
    Task<Cable?> GetCableByIdAsync(int id);
    Task<PaginatedResponse<Cable>> GetCablesAsync(int page = 1, int pageSize = 10, string? search = null, string? type = null, string? status = null, string? sortBy = null, bool sortDesc = false);
    Task<Cable> CreateCableAsync(Cable cable);
    Task<Cable> UpdateCableAsync(Cable cable);
    Task<bool> DeleteCableAsync(int id);
    Task<bool> CableCodeExistsAsync(string cableCode, int? excludeId = null);
    Task<List<Cable>> GetAllCablesAsync();
    Task<CableStatsResponse> GetCableStatsAsync();

    // ── Cable points (post-to-post path) ──
    Task<List<CablePoint>> GetCablePointsAsync(int cableId);
    Task<List<CablePoint>> GetCablePointsForCablesAsync(IEnumerable<int> cableIds);
    Task<CablePoint?> GetCablePointByIdAsync(int id);
    Task<CablePoint> AddCablePointAsync(CablePoint point);
    Task<CablePoint> UpdateCablePointAsync(CablePoint point);
    Task<bool> DeleteCablePointAsync(int id);
    Task<int> GetMaxCablePointSequenceAsync(int cableId);
    Task ResequenceCablePointsAsync(int cableId);
    Task SyncCableRouteFromPointsAsync(int cableId);

    /// <summary>Compact data for the network map (customers with GPS, devices, cables).</summary>
    Task<NetworkMapResponse> GetNetworkMapDataAsync();
}
