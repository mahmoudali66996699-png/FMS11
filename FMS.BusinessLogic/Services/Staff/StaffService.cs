using FMS.BusinessLogic.DTOs.Staff;
using FMS.DataAccess.Repositories.Staff;

namespace FMS.BusinessLogic.Services.Staff;

public sealed class StaffService(IStaffRepository repository) : IStaffService
{
    public async Task<StaffMonthlyResponseDto> GetMonthlyAsync(CancellationToken cancellationToken)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Jordan Standard Time");
        var localNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone);
        var monthStart = new DateTime(localNow.Year, localNow.Month, 1);
        var startUtc = TimeZoneInfo.ConvertTimeToUtc(monthStart, zone);
        var endUtc = TimeZoneInfo.ConvertTimeToUtc(monthStart.AddMonths(1), zone);

        var (users, tasks, roomCredits) = await repository.GetMonthlyDataAsync(startUtc, endUtc, cancellationToken);
        var completedRooms = new Dictionary<int, HashSet<int>>();
        foreach (var (userId, roomId) in roomCredits)
        {
            if (!completedRooms.TryGetValue(userId, out var rooms)) completedRooms[userId] = rooms = [];
            rooms.Add(roomId);
        }

        return new StaffMonthlyResponseDto
        {
            Month = monthStart.ToString("yyyy-MM"), TimeZone = "Asia/Amman",
            Staff = users.Select(u => new StaffMemberResponseDto
            {
                Id = u.Id, Username = u.Username, FullName = u.FullName,
                TasksCompleted = tasks.Count(t => t.ExecutorId == u.Id),
                RoomsCompleted = completedRooms.TryGetValue(u.Id, out var rooms) ? rooms.Count : 0,
                Tasks = tasks.Where(t => t.ExecutorId == u.Id).OrderByDescending(t => t.CompletedAt).ThenByDescending(t => t.Id).Select(t => new StaffTaskResponseDto
                {
                    Id = t.Id, RoomId = t.RoomId, RoomName = t.RoomName, FloorCode = t.FloorCode, Description = t.Description, PhaseName = t.PhaseName,
                    CompletedAt = DateTime.SpecifyKind(t.CompletedAt, DateTimeKind.Utc)
                })
            })
        };
    }
}
