namespace SmartDriverAI.Core.Models;

public sealed class SignatureDetails
{
    public bool IsSigned { get; set; }
    public bool IsValid { get; set; }
    public string Publisher { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public DateTimeOffset? NotBefore { get; set; }
    public DateTimeOffset? NotAfter { get; set; }
    public string StatusText { get; set; } = string.Empty;
}
