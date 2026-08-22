namespace InternetProvider.Api.Modules.Network.Dtos;

public record CreateDeviceRequest(
    string DeviceCode,
    string Type,
    string? Model,
    string? SerialNumber,
    string? Status,
    string? Description,
    double? GpsLat,
    double? GpsLng,
    int? CustomerId,
    DateTime? InstalledAt,
    long? CostCents
);

public record UpdateDeviceRequest(
    string? DeviceCode,
    string? Type,
    string? Model,
    string? SerialNumber,
    string? Status,
    string? Description,
    double? GpsLat,
    double? GpsLng,
    int? CustomerId,
    DateTime? InstalledAt,
    long? CostCents
);

public record CreateCableRequest(
    string CableCode,
    string Type,
    int LengthMeters,
    string FromLabel,
    string ToLabel,
    double? FromLat,
    double? FromLng,
    double? ToLat,
    double? ToLng,
    string? Description,
    string? Status,
    int? CustomerId,
    DateTime? InstalledAt,
    long? CostCents
);

public record UpdateCableRequest(
    string? CableCode,
    string? Type,
    int? LengthMeters,
    string? FromLabel,
    string? ToLabel,
    double? FromLat,
    double? FromLng,
    double? ToLat,
    double? ToLng,
    string? Description,
    string? Status,
    int? CustomerId,
    DateTime? InstalledAt,
    long? CostCents
);
