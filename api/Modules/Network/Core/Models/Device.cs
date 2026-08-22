using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InternetProvider.Api.Modules.Network.Core.Models;

[Table("devices")]
public class Device
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("device_code")]
    public string DeviceCode { get; set; } = string.Empty;

    [Column("type")]
    public string Type { get; set; } = "other";

    [Column("model")]
    public string? Model { get; set; }

    [Column("serial_number")]
    public string? SerialNumber { get; set; }

    /// <summary>in_stock | installed | maintenance | retired</summary>
    [Column("status")]
    public string Status { get; set; } = "in_stock";

    [Column("description")]
    public string? Description { get; set; }

    [Column("gps_lat")]
    public double? GpsLat { get; set; }

    [Column("gps_lng")]
    public double? GpsLng { get; set; }

    [Column("customer_id")]
    public int? CustomerId { get; set; }

    [Column("installed_at")]
    public DateTime? InstalledAt { get; set; }

    [Column("cost_cents")]
    public long? CostCents { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("updated_at")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    [Column("created_by")]
    public int? CreatedBy { get; set; }

    [Column("updated_by")]
    public int? UpdatedBy { get; set; }
}
