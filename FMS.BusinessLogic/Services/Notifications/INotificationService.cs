using FMS.BusinessLogic.DTOs.Notifications;
using FMS.Common;

namespace FMS.BusinessLogic.Services.Notifications
{
    public interface INotificationService
    {
        /// Scans for rooms about to expire with incomplete tasks and raises notices for the ones not notified yet.
        Task CheckExpiringRoomsAsync(CancellationToken cancellationToken);

        /// Called right before a room's phase is transitioned; raises a notice if its tasks were left incomplete.
        Task NotifyIfIncompleteBeforeTransitionAsync(int roomId, CancellationToken cancellationToken);

        Task<Result<List<NotificationDto>>> GetMyNotificationsAsync(int userId);
        Task<Result<string>> MarkAsReadAsync(long notificationId, int userId);
        Task<Result<string>> DeleteNotificationAsync(long notificationId, int userId);

        /// Permanently removes notification events older than one week (forgotten/unactioned ones).
        Task CleanupOldNotificationsAsync(CancellationToken cancellationToken);
    }
}
