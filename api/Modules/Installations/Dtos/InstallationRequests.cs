namespace InternetProvider.Api.Modules.Installations.Dtos;

public record CreateInstallationRequest(
    string Title,
    string Type,
    string? Description,
    string? Status,
    int AssignedToUserId,
    int? CustomerId,
    double? GpsStartLat,
    double? GpsStartLng,
    double? GpsEndLat,
    double? GpsEndLng,
    DateTime? ExpectedBy,
    List<int>? DeviceIds,
    List<int>? CableIds
);

public record UpdateInstallationRequest(
    string? Title,
    string? Type,
    string? Description,
    string? Status,
    int? AssignedToUserId,
    int? CustomerId,
    double? GpsStartLat,
    double? GpsStartLng,
    double? GpsEndLat,
    double? GpsEndLng,
    DateTime? ExpectedBy,
    List<int>? DeviceIds,
    List<int>? CableIds
);

public record UpdateInstallationStatusRequest(string Status);

public record UpdateInstallationAssetsRequest(
    List<int>? DeviceIds,
    List<int>? CableIds
);

/// <summary>Attach a stock device to an installation, capturing where it was placed.</summary>
public record InstallDeviceRequest(
    int DeviceId,
    double? GpsLat,
    double? GpsLng
);

/// <summary>Attach a stock cable to an installation, capturing where the run starts.</summary>
public record InstallCableRequest(
    int CableId,
    double? FromLat,
    double? FromLng
);

public record CreateMaintenanceLogRequest(
    string EntityType,
    int EntityId,
    string Action,
    string? Notes,
    DateTime? WorkedAt
);

public record UpdateMaintenanceLogRequest(
    string? Action,
    string? Notes,
    DateTime? WorkedAt
);
