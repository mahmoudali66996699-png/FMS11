using StaffUserRow = (int Id, string Username, string? FullName);
using StaffTaskRow = (long Id, int ExecutorId, int RoomId, string RoomName, string FloorCode, string Description, string? PhaseName, System.DateTime CompletedAt);

namespace FMS.DataAccess.Repositories.Staff;

public interface IStaffRepository
{
    Task<(List<StaffUserRow> Users, List<StaffTaskRow> Tasks, List<(int ExecutorId, int RoomId)> CompletedRooms)> GetMonthlyDataAsync(
        DateTime startUtc, DateTime endUtc, CancellationToken cancellationToken);
}
