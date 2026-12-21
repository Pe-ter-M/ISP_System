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
    public DateTime? InstalledAt { get; set; }
    public long? CostCents { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class CablePointResponse
{
    public int Id { get; set; }
    public int CableId { get; set; }
    public int Sequence { get; set; }
    public string? Label { get; set; }
    public double Lat { get; set; }
    public double Lng { get; set; }
    public DateTime CreatedAt { get; set; }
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
    public DateTime? InstalledAt { get; set; }
    public long? CostCents { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    /// <summary>Ordered post-to-post path captured in the field.</summary>
    public List<CablePointResponse> Points { get; set; } = new();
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
    int InStock,
    int Installed,
    int Active,
    int Retired
);
