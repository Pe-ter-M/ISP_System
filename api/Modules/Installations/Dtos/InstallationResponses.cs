namespace InternetProvider.Api.Modules.Installations.Dtos;

public class AttachedDeviceResponse
{
    public int Id { get; set; }
    public string DeviceCode { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}

public class AttachedCableResponse
{
    public int Id { get; set; }
    public string CableCode { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}

public class InstallationResponse
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Status { get; set; } = string.Empty;
    public int AssignedToUserId { get; set; }
    public string AssignedToFullName { get; set; } = string.Empty;
    public int? CustomerId { get; set; }
    public string? CustomerFullName { get; set; }
    public double? GpsStartLat { get; set; }
    public double? GpsStartLng { get; set; }
    public double? GpsEndLat { get; set; }
    public double? GpsEndLng { get; set; }
    public DateTime? ExpectedBy { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public List<AttachedDeviceResponse> Devices { get; set; } = new();
    public List<AttachedCableResponse> Cables { get; set; } = new();
    public int? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class MaintenanceLogResponse
{
    public int Id { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public int EntityId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public int PerformedByUserId { get; set; }
    public string PerformedByFullName { get; set; } = string.Empty;
    public DateTime WorkedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public record TechnicianResponse(
    int UserId,
    string FullName,
    string RoleName,
    int OpenTasks
);
