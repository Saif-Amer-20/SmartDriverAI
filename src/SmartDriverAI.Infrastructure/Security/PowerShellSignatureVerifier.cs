using System.Diagnostics;
using System.Text.Json;
using SmartDriverAI.Core.Interfaces;
using SmartDriverAI.Core.Models;

namespace SmartDriverAI.Infrastructure.Security;

public sealed class PowerShellSignatureVerifier : ISignatureVerifier
{
    public async Task<SignatureDetails> VerifyAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var escaped = filePath.Replace("'", "''");
        var psi = new ProcessStartInfo
        {
            FileName = "powershell",
            Arguments = $"-NoProfile -Command \"$s=Get-AuthenticodeSignature '{escaped}'; [pscustomobject]@{{Status=$s.Status.ToString(); IsOSBinary=$s.IsOSBinary; Publisher=($s.SignerCertificate.Subject); Issuer=($s.SignerCertificate.Issuer); NotBefore=($s.SignerCertificate.NotBefore); NotAfter=($s.SignerCertificate.NotAfter)}} | ConvertTo-Json -Depth 3\"",
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        using var p = Process.Start(psi)!;
        var json = await p.StandardOutput.ReadToEndAsync(cancellationToken);
        await p.WaitForExitAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(json))
            return new SignatureDetails { IsSigned = false, IsValid = false, StatusText = "No output" };

        var doc = JsonDocument.Parse(json).RootElement;
        var status = doc.GetProperty("Status").GetString() ?? string.Empty;
        return new SignatureDetails
        {
            IsSigned = !string.Equals(status, "NotSigned", StringComparison.OrdinalIgnoreCase),
            IsValid = string.Equals(status, "Valid", StringComparison.OrdinalIgnoreCase),
            Publisher = doc.TryGetProperty("Publisher", out var pbl) ? pbl.GetString() ?? string.Empty : string.Empty,
            Issuer = doc.TryGetProperty("Issuer", out var isr) ? isr.GetString() ?? string.Empty : string.Empty,
            StatusText = status
        };
    }
}
