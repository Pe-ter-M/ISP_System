using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InternetProvider.Api.Modules.Installations.Core.Models;

/// <summary>
/// A field job — either a customer installation or a network expansion — assigned
/// to a technician. Tracks which devices/cables were added along the way.
/// </summary>
[Table("installations")]
public class Installation
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("title")]
    public string Title { get; set; } = string.Empty;

    /// <summary>customer | expansion</summary>
    [Column("type")]
    public string Type { get; set; } = "expansion";

    [Column("description")]
    public string? Description { get; set; }

    /// <summary>assigned | in_progress | completed | cancelled</summary>
    [Column("status")]
    public string Status { get; set; } = "assigned";

    [Column("assigned_to_user_id")]
    public int AssignedToUserId { get; set; }

    /// <summary>Only when Type == "customer".</summary>
    [Column("customer_id")]
    public int? CustomerId { get; set; }

    [Column("gps_start_lat")]
    public double? GpsStartLat { get; set; }

    [Column("gps_start_lng")]
    public double? GpsStartLng { get; set; }

    [Column("gps_end_lat")]
    public double? GpsEndLat { get; set; }

    [Column("gps_end_lng")]
    public double? GpsEndLng { get; set; }

    [Column("expected_by")]
    public DateTime? ExpectedBy { get; set; }

    [Column("started_at")]
    public DateTime? StartedAt { get; set; }

    [Column("completed_at")]
    public DateTime? CompletedAt { get; set; }

    [Column("created_by")]
    public int? CreatedBy { get; set; }

    [Column("updated_by")]
    public int? UpdatedBy { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("updated_at")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
