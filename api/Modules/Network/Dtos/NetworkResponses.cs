namespace InternetProvider.Api.Modules.Network.Dtos;

public class DeviceResponse
{
    public int Id { get; set; }
    public string DeviceCode { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string? Model { get; set; }
    public string? SerialNumber { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Description { get; set; }
    public double? GpsLat { get; set; }
    public double? GpsLng { get; set; }
    public int? CustomerId { get; set; }
    public string? CustomerFullName { get; set; }
    public DateTime? InstalledAt { get; set; }
    public long? CostCents { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class CableResponse
{
    public int Id { get; set; }
    public string CableCode { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public int LengthMeters { get; set; }
    public string FromLabel { get; set; } = string.Empty;
    public string ToLabel { get; set; } = string.Empty;
    public double? FromLat { get; set; }
    public double? FromLng { get; set; }
    public double? ToLat { get; set; }
    public double? ToLng { get; set; }
    public string? Description { get; set; }
    public string Status { get; set; } = string.Empty;
    public int? CustomerId { get; set; }
    public string? CustomerFullName { get; set; }
    public DateTime? InstalledAt { get; set; }
    public long? CostCents { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public record DeviceStatsResponse(
    int Total,
    int InStock,
    int Installed,
    int Maintenance,
    int Retired
);

public record CableStatsResponse(
    int Total,
    int Planned,
    int Installed,
    int Active,
    int Retired
);
