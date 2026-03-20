using SmartDriverAI.Core.Models;

namespace SmartDriverAI.Core.Interfaces;

public interface ISignatureVerifier
{
    Task<SignatureDetails> VerifyAsync(string filePath, CancellationToken cancellationToken = default);
}
