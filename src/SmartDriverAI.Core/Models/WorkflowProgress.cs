namespace SmartDriverAI.Core.Models;

public sealed class WorkflowProgress
{
    public int Percent { get; set; }
    public string Stage { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}
