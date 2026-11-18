namespace FMS.DataAccess.Repositories.StaffCleanup;

public interface IStaffCleanupRepository
{
    Task CleanupPreviousMonthsAsync(DateTime monthStartUtc, CancellationToken cancellationToken);
}
