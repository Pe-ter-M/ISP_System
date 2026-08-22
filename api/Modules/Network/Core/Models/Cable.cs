using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InternetProvider.Api.Modules.Network.Core.Models;

[Table("cables")]
public class Cable
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("cable_code")]
    public string CableCode { get; set; } = string.Empty;

    [Column("type")]
    public string Type { get; set; } = "other";

    /// <summary>Run length in meters, e.g. 1000 = 1 km.</summary>
    [Column("length_meters")]
    public int LengthMeters { get; set; }

    [Column("from_label")]
    public string FromLabel { get; set; } = string.Empty;

    [Column("to_label")]
    public string ToLabel { get; set; } = string.Empty;

    [Column("from_lat")]
    public double? FromLat { get; set; }

    [Column("from_lng")]
    public double? FromLng { get; set; }

    [Column("to_lat")]
    public double? ToLat { get; set; }

    [Column("to_lng")]
    public double? ToLng { get; set; }

    [Column("description")]
    public string? Description { get; set; }

    /// <summary>planned | installed | active | retired</summary>
    [Column("status")]
    public string Status { get; set; } = "planned";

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
