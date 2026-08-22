using InternetProvider.Api.Modules.Network.Dtos;
using InternetProvider.Api.Modules.Network.Interfaces;

namespace InternetProvider.Api.Modules.Network.Core;

public class NetworkMapService : INetworkMapService
{
    private readonly INetworkRepository _repo;
    private readonly ILogger<NetworkMapService> _log;

    public NetworkMapService(INetworkRepository repo, ILogger<NetworkMapService> log)
    {
        _repo = repo;
        _log = log;
    }

    public async Task<NetworkMapResponse> GetMapAsync()
    {
        _log.LogDebug("Loading network map data");
        return await _repo.GetNetworkMapDataAsync();
    }
}
