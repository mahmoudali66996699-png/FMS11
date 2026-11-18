using FMS.DataAccess.Data;
using FMS.DataAccess.Models;
using Microsoft.EntityFrameworkCore;
using StaffUserRow = (int Id, string Username, string? FullName);
using StaffTaskRow = (long Id, int ExecutorId, int RoomId, string RoomName, string FloorCode, string Description, string? PhaseName, System.DateTime CompletedAt);

namespace FMS.DataAccess.Repositories.Staff;

public sealed class StaffRepository(FmsContext context) : IStaffRepository
{
    public async Task<(List<StaffUserRow> Users, List<StaffTaskRow> Tasks, List<(int ExecutorId, int RoomId)> CompletedRooms)> GetMonthlyDataAsync(
        DateTime startUtc, DateTime endUtc, CancellationToken cancellationToken)
    {
        var users = await context.Users.AsNoTracking()
            .Where(u => u.IsApproved)
            .OrderBy(u => u.Username)
            .Select(u => new { u.Id, u.Username, FullName = u.Profile == null ? null : u.Profile.FullName })
            .ToListAsync(cancellationToken);

        var taskRows = await context.TaskCompletionLogs.AsNoTracking()
            .Where(t => t.VoidedAt == null && t.ExecutorId != null && t.CompletedAt >= startUtc && t.CompletedAt < endUtc)
            .OrderByDescending(t => t.CompletedAt).ThenByDescending(t => t.Id)
            .Select(t => new
            {
                Id = t.Id, ExecutorId = t.ExecutorId!.Value, RoomId = t.RoomId, RoomName = t.Room.Name,
                FloorCode = t.Room.Floor.Code, Description = t.RoomTaskColumn.Description,
                PhaseName = t.PhaseRun == null ? null : t.PhaseRun.PhaseNameSnapshot,
                CompletedAt = t.CompletedAt
            }).ToListAsync(cancellationToken);

        var tasks = taskRows.Select(t => (t.Id, t.ExecutorId, t.RoomId, t.RoomName, t.FloorCode, t.Description, t.PhaseName, t.CompletedAt)).ToList();

        // Preserve the existing completed-run and per-employee room counting rules.
        var roomRows = await context.Database
            .SqlQuery<StaffCompletedRoomDto>($"EXEC dbo.usp_GetStaffCompletedRooms @start={startUtc}, @end={endUtc}")
            .ToListAsync(cancellationToken);
        var completedRooms = roomRows.Select(r => (r.ExecutorId, r.RoomId)).ToList();

        return (users.Select(u => (u.Id, u.Username, u.FullName)).ToList(), tasks, completedRooms);
    }
}
