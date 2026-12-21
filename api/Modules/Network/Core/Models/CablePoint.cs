using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InternetProvider.Api.Modules.Network.Core.Models;

/// <summary>
/// One "post" along a cable's physical run. A cable records its path as an ordered
/// list of these points (post-to-post), captured in the field so the map shows the
/// exact route the cable followed rather than a straight A→B line.
/// </summary>
[Table("cable_points")]
public class CablePoint
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("cable_id")]
    public int CableId { get; set; }

    /// <summary>Order of the point along the run (1-based).</summary>
    [Column("sequence")]
    public int Sequence { get; set; }

    /// <summary>Optional short label, e.g. "Post 1", "Pole A", "Customer gate".</summary>
    [Column("label")]
    public string? Label { get; set; }

    [Column("lat")]
    public double Lat { get; set; }

    [Column("lng")]
    public double Lng { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
