using FMS.BusinessLogic.DTOs.Archives;
using FMS.DataAccess.Repositories.Archives;

namespace FMS.BusinessLogic.Services.Archives;

public sealed class ArchiveService(IArchiveRepository repository) : IArchiveService
{
    public async Task<IEnumerable<ArchiveResponseDto>> GetAsync(CancellationToken cancellationToken)
    {
        var snapshots = await repository.GetAsync(cancellationToken);

        return snapshots.Select(a => new ArchiveResponseDto
        {
            Id = a.Id, RoomId = a.RoomId, RoomName = a.Room.Name,
            FloorId = a.Room.Floor.Id, FloorCode = a.Room.Floor.Code,
            FloorName = a.Room.Floor.Name, FloorOrder = a.Room.Floor.DisplayOrder,
            PhaseName = a.PhaseRun?.PhaseNameSnapshot,
            PhaseType = a.PhaseRun?.PhaseTypeSnapshot,
            DurationDays = a.PhaseRun?.DurationDays,
            DurationMinutes = a.PhaseRun?.DurationMinutes,
            ArchivedAt = DateTime.SpecifyKind(a.ArchivedAt, DateTimeKind.Utc),
            Tasks = a.ArchiveTaskSnapshots.OrderBy(t => t.DisplayOrderSnap).ThenBy(t => t.Id).Select(t => new ArchiveTaskResponseDto
            {
                Id = t.Id, Description = t.TaskDescriptionSnap, Status = t.Status, Note = t.Note,
                ExecutorName = t.ExecutorNameSnap ?? t.Executor?.Username,
                CompletedAt = t.CompletedAt.HasValue ? DateTime.SpecifyKind(t.CompletedAt.Value, DateTimeKind.Utc) : (DateTime?)null
            })
        });
    }
}
