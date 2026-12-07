using FMS.DataAccess.Data;
using FMS.DataAccess.Models;
using Microsoft.EntityFrameworkCore;

namespace FMS.DataAccess.Repositories.Notifications
{
    public class NotificationRepository : INotificationRepository
    {
        // No more than this many notifications are scheduled to land in the same one-minute slot.
        private const int MaxPerMinute = 5;

        private readonly FmsContext _context;

        public NotificationRepository(FmsContext context)
        {
            _context = context;
        }

        public async Task<List<RoomNeedingNoticeDto>> GetRoomsNeedingExpiryNoticeAsync(CancellationToken cancellationToken)
        {
            return await _context.Database
                .SqlQuery<RoomNeedingNoticeDto>($"EXEC usp_GetRoomsNeedingExpiryNotice")
                .ToListAsync(cancellationToken);
        }

        public Task<int?> GetCurrentPhaseRunIdAsync(int roomId, CancellationToken cancellationToken)
        {
            return _context.RoomPhaseStates
                .Where(s => s.RoomId == roomId)
                .Select(s => s.CurrentPhaseRunId)
                .FirstOrDefaultAsync(cancellationToken);
        }

        public Task<bool> HasIncompleteTasksAsync(int roomId, int phaseRunId, CancellationToken cancellationToken)
        {
            return _context.TaskInstances
                .Join(_context.RoomTaskColumns, ti => ti.RoomTaskColumnId, rtc => rtc.Id, (ti, rtc) => new { ti, rtc })
                .AnyAsync(x =>
                    x.ti.PhaseRunId == phaseRunId &&
                    x.rtc.RoomId == roomId &&
                    x.rtc.IsActive &&
                    x.ti.Status != "Done",
                    cancellationToken);
        }

        public Task<bool> AlreadyNotifiedAsync(int roomId, int phaseRunId, string eventType, CancellationToken cancellationToken)
        {
            return _context.NotificationEvents.AnyAsync(e =>
                e.RoomId == roomId && e.PhaseRunId == phaseRunId && e.EventType == eventType,
                cancellationToken);
        }

        public Task<List<int>> GetActiveUserIdsAsync(CancellationToken cancellationToken)
        {
            return _context.Users
                .Where(u => u.IsActive && u.IsApproved)
                .Select(u => u.Id)
                .ToListAsync(cancellationToken);
        }

        public async Task CreateNotificationAsync(int? roomId, int? phaseRunId, string eventType, List<int> recipientUserIds, CancellationToken cancellationToken)
        {
            if (recipientUserIds.Count == 0) return;

            var now = DateTime.UtcNow;

            var alreadyScheduled = await _context.UserNotifications
                .CountAsync(n => n.DispatchAt >= now, cancellationToken);

            var startSlot = alreadyScheduled / MaxPerMinute;

            var notificationEvent = new NotificationEvent
            {
                RoomId = roomId,
                PhaseRunId = phaseRunId,
                EventType = eventType,
                CreatedAt = now
            };
            _context.NotificationEvents.Add(notificationEvent);
            await _context.SaveChangesAsync(cancellationToken);

            var userNotifications = recipientUserIds.Select((userId, index) => new UserNotification
            {
                NotificationEventId = notificationEvent.Id,
                UserId = userId,
                IsRead = false,
                DispatchAt = now.AddMinutes(startSlot + index / MaxPerMinute)
            }).ToList();

            _context.UserNotifications.AddRange(userNotifications);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<List<NotificationRow>> GetForUserAsync(int userId, CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;

            return await _context.UserNotifications
                .Where(n => n.UserId == userId && n.DispatchAt <= now && !n.IsRead)
                .OrderByDescending(n => n.NotificationEvent.CreatedAt)
                .Select(n => new NotificationRow
                {
                    Id = n.Id,
                    RoomId = n.NotificationEvent.RoomId,
                    RoomName = n.NotificationEvent.Room != null ? n.NotificationEvent.Room.Name : null,
                    FloorCode = n.NotificationEvent.Room != null ? n.NotificationEvent.Room.Floor.Code : null,
                    EventType = n.NotificationEvent.EventType,
                    CreatedAt = n.NotificationEvent.CreatedAt,
                    IsRead = n.IsRead
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<bool> MarkAsReadAsync(long userNotificationId, int userId, CancellationToken cancellationToken)
        {
            var notification = await _context.UserNotifications
                .FirstOrDefaultAsync(n => n.Id == userNotificationId && n.UserId == userId, cancellationToken);

            if (notification == null) return false;

            if (!notification.IsRead)
            {
                notification.IsRead = true;
                notification.ReadAt = DateTime.UtcNow;
                await _context.SaveChangesAsync(cancellationToken);
            }

            return true;
        }

        public async Task<bool> DeleteAsync(long userNotificationId, int userId, CancellationToken cancellationToken)
        {
            var notification = await _context.UserNotifications
                .FirstOrDefaultAsync(n => n.Id == userNotificationId && n.UserId == userId, cancellationToken);

            if (notification == null) return false;

            _context.UserNotifications.Remove(notification);
            await _context.SaveChangesAsync(cancellationToken);

            return true;
        }

        public async Task DeleteOlderThanAsync(DateTime cutoffUtc, CancellationToken cancellationToken)
        {
            // Cascades (FK_UN_Event, FK_EO_Event) remove the matching UserNotification/EmailOutbox rows too.
            await _context.NotificationEvents
                .Where(e => e.CreatedAt < cutoffUtc)
                .ExecuteDeleteAsync(cancellationToken);
        }
    }
}
