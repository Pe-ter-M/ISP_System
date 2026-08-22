using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InternetProvider.Api.Modules.Installations.Core.Models;

/// <summary>Device added as part of an installation (many-to-many join row).</summary>
[Table("installation_devices")]
public class InstallationDevice
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("installation_id")]
    public int InstallationId { get; set; }

    [Column("device_id")]
    public int DeviceId { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
