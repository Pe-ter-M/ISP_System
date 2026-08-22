using InternetProvider.Api.Common;
using InternetProvider.Api.Modules.Network.Dtos;
using InternetProvider.Api.Modules.Network.Interfaces;
using InternetProvider.Api.Modules.Network.Core.Models;
using InternetProvider.Api.Services;

namespace InternetProvider.Api.Modules.Network.Core;

public class CableService : ICableService
{
    private readonly INetworkRepository _repo;
    private readonly ILogger<CableService> _log;

    public CableService(INetworkRepository repo, ILogger<CableService> log)
    {
        _repo = repo;
        _log = log;
    }

    public async Task<PaginatedResponse<CableResponse>> GetAllAsync(
        int page = 1, int pageSize = 10, string? search = null, string? type = null,
        string? status = null, string? sortBy = null, bool sortDesc = false)
    {
        _log.LogDebug("Getting cables page {Page} size {PageSize}", page, pageSize);
        var result = await _repo.GetCablesAsync(page, pageSize, search, type, status, sortBy, sortDesc);

        return new PaginatedResponse<CableResponse>
        {
            Items = result.Items.Select(MapToResponse).ToList(),
            TotalCount = result.TotalCount,
            Page = result.Page,
            PageSize = result.PageSize,
        };
    }

    public async Task<CableResponse> GetByIdAsync(int id)
    {
        var cable = await _repo.GetCableByIdAsync(id);
        if (cable == null)
            throw new NotFoundException($"Cable with ID {id} not found");

        return MapToResponse(cable);
    }

    public async Task<CableResponse> CreateAsync(CreateCableRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.CableCode))
            throw new ConflictException("Cable code is required");
        if (string.IsNullOrWhiteSpace(request.Type))
            throw new ConflictException("Cable type is required");

        var status = string.IsNullOrWhiteSpace(request.Status) ? "in_stock" : request.Status.Trim().ToLower();
        if (status is not ("in_stock" or "installed" or "active" or "retired"))
            throw new ConflictException("Invalid cable status. Choose 'in_stock', 'installed', 'active', or 'retired'.");

        if (await _repo.CableCodeExistsAsync(request.CableCode.Trim()))
            throw new ConflictException($"Cable code '{request.CableCode}' is already in use.");

        var now = DateTime.UtcNow;
        var cable = new Cable
        {
            CableCode = request.CableCode.Trim(),
            Type = request.Type.Trim(),
            LengthMeters = request.LengthMeters ?? 0,
            FromLabel = request.FromLabel?.Trim() ?? string.Empty,
            ToLabel = request.ToLabel?.Trim() ?? string.Empty,
            FromLat = request.FromLat,
            FromLng = request.FromLng,
            ToLat = request.ToLat,
            ToLng = request.ToLng,
            Description = request.Description,
            Status = status,
            InstalledAt = request.InstalledAt,
            CostCents = request.CostCents,
            CreatedAt = now,
            UpdatedAt = now,
        };

        var created = await _repo.CreateCableAsync(cable);
        return MapToResponse(created);
    }

    public async Task<CableResponse> UpdateAsync(int id, UpdateCableRequest request)
    {
        var cable = await _repo.GetCableByIdAsync(id);
        if (cable == null)
            throw new NotFoundException($"Cable with ID {id} not found");

        if (!string.IsNullOrWhiteSpace(request.CableCode) && request.CableCode.Trim() != cable.CableCode &&
            await _repo.CableCodeExistsAsync(request.CableCode.Trim(), id))
            throw new ConflictException($"Cable code '{request.CableCode}' is already in use.");

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            var status = request.Status.Trim().ToLower();
            if (status is not ("in_stock" or "installed" or "active" or "retired"))
                throw new ConflictException("Invalid cable status. Choose 'in_stock', 'installed', 'active', or 'retired'.");
            cable.Status = status;
        }

        if (!string.IsNullOrWhiteSpace(request.CableCode)) cable.CableCode = request.CableCode.Trim();
        if (!string.IsNullOrWhiteSpace(request.Type)) cable.Type = request.Type.Trim();
        if (request.LengthMeters.HasValue) cable.LengthMeters = Math.Max(0, request.LengthMeters.Value);
        if (request.FromLabel != null) cable.FromLabel = request.FromLabel.Trim();
        if (request.ToLabel != null) cable.ToLabel = request.ToLabel.Trim();
        if (request.FromLat.HasValue) cable.FromLat = request.FromLat;
        if (request.FromLng.HasValue) cable.FromLng = request.FromLng;
        if (request.ToLat.HasValue) cable.ToLat = request.ToLat;
        if (request.ToLng.HasValue) cable.ToLng = request.ToLng;
        if (request.Description != null) cable.Description = request.Description;
        if (request.InstalledAt.HasValue) cable.InstalledAt = request.InstalledAt;
        if (request.CostCents.HasValue) cable.CostCents = request.CostCents;
        cable.UpdatedAt = DateTime.UtcNow;

        var updated = await _repo.UpdateCableAsync(cable);
        return MapToResponse(updated);
    }

    public async Task DeleteAsync(int id)
    {
        var deleted = await _repo.DeleteCableAsync(id);
        if (!deleted)
            throw new NotFoundException($"Cable with ID {id} not found");
    }

    public async Task<CableStatsResponse> GetStatsAsync()
    {
        return await _repo.GetCableStatsAsync();
    }

    private static CableResponse MapToResponse(Cable c)
    {
        return new CableResponse
        {
            Id = c.Id,
            CableCode = c.CableCode,
            Type = c.Type,
            LengthMeters = c.LengthMeters,
            FromLabel = c.FromLabel,
            ToLabel = c.ToLabel,
            FromLat = c.FromLat,
            FromLng = c.FromLng,
            ToLat = c.ToLat,
            ToLng = c.ToLng,
            Description = c.Description,
            Status = c.Status,
            InstalledAt = c.InstalledAt,
            CostCents = c.CostCents,
            CreatedAt = c.CreatedAt,
            UpdatedAt = c.UpdatedAt,
        };
    }
}
