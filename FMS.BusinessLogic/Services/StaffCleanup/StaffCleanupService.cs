using FMS.DataAccess;
using FMS.DataAccess.Repositories.StaffCleanup;

namespace FMS.BusinessLogic.Services.StaffCleanup;

public sealed class StaffCleanupService(IStaffCleanupRepository repository) : IStaffCleanupService
{
    public Task CleanupPreviousMonthsAsync(CancellationToken cancellationToken)
    {
        var (startUtc, _) = MonthlyPeriod.Current();
        return repository.CleanupPreviousMonthsAsync(startUtc, cancellationToken);
    }
}
