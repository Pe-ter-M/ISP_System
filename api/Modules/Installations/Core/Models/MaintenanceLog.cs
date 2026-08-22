using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InternetProvider.Api.Modules.Installations.Core.Models;

/// <summary>Work-history entry recorded against a device or cable.</summary>
[Table("maintenance_logs")]
public class MaintenanceLog
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    /// <summary>device | cable</summary>
    [Column("entity_type")]
    public string EntityType { get; set; } = "device";

    [Column("entity_id")]
    public int EntityId { get; set; }

    /// <summary>installed | maintained | repaired | inspected</summary>
    [Column("action")]
    public string Action { get; set; } = "maintained";

    /// <summary>Takeaways for the next person working on this asset.</summary>
    [Column("notes")]
    public string? Notes { get; set; }

    [Column("performed_by_user_id")]
    public int PerformedByUserId { get; set; }

    [Column("worked_at")]
    public DateTime WorkedAt { get; set; } = DateTime.UtcNow;

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
