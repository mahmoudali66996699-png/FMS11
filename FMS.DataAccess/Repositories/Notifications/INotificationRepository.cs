using FMS.DataAccess.Models;

namespace FMS.DataAccess.Repositories.Notifications
{
    public interface INotificationRepository
    {
        Task<List<RoomNeedingNoticeDto>> GetRoomsNeedingExpiryNoticeAsync(CancellationToken cancellationToken);
        Task<int?> GetCurrentPhaseRunIdAsync(int roomId, CancellationToken cancellationToken);
        Task<bool> HasIncompleteTasksAsync(int roomId, int phaseRunId, CancellationToken cancellationToken);
        Task<bool> AlreadyNotifiedAsync(int roomId, int phaseRunId, string eventType, CancellationToken cancellationToken);
        Task<List<int>> GetActiveUserIdsAsync(CancellationToken cancellationToken);
        Task CreateNotificationAsync(int? roomId, int? phaseRunId, string eventType, List<int> recipientUserIds, CancellationToken cancellationToken);
        Task<List<NotificationRow>> GetForUserAsync(int userId, CancellationToken cancellationToken);
        Task<bool> MarkAsReadAsync(long userNotificationId, int userId, CancellationToken cancellationToken);
        Task<bool> DeleteAsync(long userNotificationId, int userId, CancellationToken cancellationToken);
        Task DeleteOlderThanAsync(DateTime cutoffUtc, CancellationToken cancellationToken);
    }

    // Flat projection of a UserNotification joined with its event and room, for the service to map to a DTO.
    public class NotificationRow
    {
        public long Id { get; set; }
        public int? RoomId { get; set; }
        public string? RoomName { get; set; }
        public string? FloorCode { get; set; }
        public string EventType { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
        public bool IsRead { get; set; }
    }
}
