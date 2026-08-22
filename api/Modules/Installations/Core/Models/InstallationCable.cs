using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InternetProvider.Api.Modules.Installations.Core.Models;

/// <summary>Cable added as part of an installation (many-to-many join row).</summary>
[Table("installation_cables")]
public class InstallationCable
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("installation_id")]
    public int InstallationId { get; set; }

    [Column("cable_id")]
    public int CableId { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
