namespace SmartDriverAI.Core.Models;

public sealed class InstallSession
{
    public long Id { get; set; }
    public DateTimeOffset StartedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? EndedAt { get; set; }
    public string DeviceName { get; set; } = string.Empty;
    public string DeviceInstanceId { get; set; } = string.Empty;
    public string PackageName { get; set; } = string.Empty;
    public string? InfPath { get; set; }
    public string Status { get; set; } = "Pending";
    public string? BackupFolder { get; set; }
    public string? RollbackCommand { get; set; }
    public string? Notes { get; set; }
}
