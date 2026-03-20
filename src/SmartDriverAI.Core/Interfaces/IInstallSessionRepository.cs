using SmartDriverAI.Core.Models;

namespace SmartDriverAI.Core.Interfaces;

public interface IInstallSessionRepository
{
    Task<long> InsertAsync(InstallSession session, CancellationToken cancellationToken = default);
    Task UpdateAsync(InstallSession session, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<InstallSession>> GetRecentAsync(int take = 50, CancellationToken cancellationToken = default);
}
