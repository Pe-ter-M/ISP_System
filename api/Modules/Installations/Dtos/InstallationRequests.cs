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
