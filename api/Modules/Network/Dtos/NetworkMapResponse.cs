namespace InternetProvider.Api.Modules.Network.Dtos;

public record NetworkMapCustomer(
    int Id,
    string FullName,
    string CustomerCode,
    double? GpsLat,
    double? GpsLng
);

public record NetworkMapDevice(
    int Id,
    string DeviceCode,
    string Type,
    string Status,
    double? GpsLat,
    double? GpsLng
);

public record NetworkMapCable(
    int Id,
    string CableCode,
    string Type,
    string Status,
    string FromLabel,
    string ToLabel,
    double? FromLat,
    double? FromLng,
    double? ToLat,
    double? ToLng,
    List<NetworkMapCablePoint> Points
);

public record NetworkMapCablePoint(int Sequence, string? Label, double Lat, double Lng);

public record NetworkMapResponse(
    List<NetworkMapCustomer> Customers,
    List<NetworkMapDevice> Devices,
    List<NetworkMapCable> Cables
);
