using InternetProvider.Api.Modules.Installations.Interfaces;
using InternetProvider.Api.Modules.Installations.Dtos;

namespace InternetProvider.Api.Modules.Installations.Core;

public class TechnicianService : ITechnicianService
{
    private readonly IInstallationRepository _repo;
    private readonly ILogger<TechnicianService> _log;

    public TechnicianService(IInstallationRepository repo, ILogger<TechnicianService> log)
    {
        _repo = repo;
        _log = log;
    }

    public async Task<List<TechnicianResponse>> GetTechniciansAsync()
    {
        return await _repo.GetTechniciansAsync();
    }
}
