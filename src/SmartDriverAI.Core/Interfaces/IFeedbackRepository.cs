using SmartDriverAI.Core.Models;

namespace SmartDriverAI.Core.Interfaces;

public interface IFeedbackRepository
{
    Task<FeedbackRecord> GetAsync(string packageKey, CancellationToken cancellationToken = default);
    Task RecordOutcomeAsync(string packageKey, bool success, double riskPenalty, CancellationToken cancellationToken = default);
}
