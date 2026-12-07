using FMS.BusinessLogic.DTOs.Notifications;
using FMS.Common;
using FMS.DataAccess.Repositories.Notifications;
using Microsoft.Extensions.Logging;

namespace FMS.BusinessLogic.Services.Notifications
{
    public class NotificationService : INotificationService
    {
        // Must match the values allowed by the CK_NE_Type check constraint on NotificationEvents.event_type.
        private const string ExpiringSoonEvent = "IncompleteWarning24h";
        private const string IncompleteAtTransitionEvent = "PhaseTransition";
        private static readonly TimeSpan RetentionPeriod = TimeSpan.FromDays(7);

        private readonly INotificationRepository _notificationRepository;
        private readonly ILogger<NotificationService> _logger;

        public NotificationService(INotificationRepository notificationRepository, ILogger<NotificationService> logger)
        {
            _notificationRepository = notificationRepository;
            _logger = logger;
        }

        public async Task CheckExpiringRoomsAsync(CancellationToken cancellationToken)
        {
            var rooms = await _notificationRepository.GetRoomsNeedingExpiryNoticeAsync(cancellationToken);
            if (rooms.Count == 0) return;

            var recipients = await _notificationRepository.GetActiveUserIdsAsync(cancellationToken);

            foreach (var room in rooms)
            {
                try
                {
                    await _notificationRepository.CreateNotificationAsync(
                        room.RoomId, room.PhaseRunId, ExpiringSoonEvent, recipients, cancellationToken);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to raise an expiring-soon notice for room {RoomId}.", room.RoomId);
                }
            }
        }

        public async Task NotifyIfIncompleteBeforeTransitionAsync(int roomId, CancellationToken cancellationToken)
        {
            var phaseRunId = await _notificationRepository.GetCurrentPhaseRunIdAsync(roomId, cancellationToken);
            if (phaseRunId == null) return;

            try
            {
                var incomplete = await _notificationRepository.HasIncompleteTasksAsync(roomId, phaseRunId.Value, cancellationToken);
                if (!incomplete) return;

                var alreadyNotified = await _notificationRepository.AlreadyNotifiedAsync(
                    roomId, phaseRunId.Value, IncompleteAtTransitionEvent, cancellationToken);
                if (alreadyNotified) return;

                var recipients = await _notificationRepository.GetActiveUserIdsAsync(cancellationToken);
                await _notificationRepository.CreateNotificationAsync(
                    roomId, phaseRunId.Value, IncompleteAtTransitionEvent, recipients, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to raise an incomplete-at-transition notice for room {RoomId}.", roomId);
            }
        }

        public async Task<Result<List<NotificationDto>>> GetMyNotificationsAsync(int userId)
        {
            var rows = await _notificationRepository.GetForUserAsync(userId, CancellationToken.None);

            var notifications = rows.Select(r => new NotificationDto
            {
                Id = r.Id,
                RoomId = r.RoomId,
                RoomName = r.RoomName,
                FloorCode = r.FloorCode,
                EventType = r.EventType,
                CreatedAt = r.CreatedAt,
                IsRead = r.IsRead
            }).ToList();

            return Result<List<NotificationDto>>.Ok(notifications);
        }

        public async Task<Result<string>> MarkAsReadAsync(long notificationId, int userId)
        {
            var found = await _notificationRepository.MarkAsReadAsync(notificationId, userId, CancellationToken.None);

            if (!found)
                return Result<string>.Fail("This notification was not found.", ErrorType.NotFound);

            return Result<string>.Ok("Read", "Notification marked as read.");
        }

        public async Task<Result<string>> DeleteNotificationAsync(long notificationId, int userId)
        {
            var found = await _notificationRepository.DeleteAsync(notificationId, userId, CancellationToken.None);

            if (!found)
                return Result<string>.Fail("This notification was not found.", ErrorType.NotFound);

            return Result<string>.Ok("Deleted", "Notification deleted successfully.");
        }

        public async Task CleanupOldNotificationsAsync(CancellationToken cancellationToken)
        {
            try
            {
                var cutoff = DateTime.UtcNow - RetentionPeriod;
                await _notificationRepository.DeleteOlderThanAsync(cutoff, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to clean up old notifications.");
            }
        }
    }
}
