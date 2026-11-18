namespace FMS.BusinessLogic.Services.StaffCleanup;

public interface IStaffCleanupService
{
    Task CleanupPreviousMonthsAsync(CancellationToken cancellationToken);
}
