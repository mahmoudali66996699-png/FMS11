namespace FMS.BusinessLogic.DTOs.Archives;

public sealed class ArchiveResponseDto
{
    public int Id { get; init; }
    public int RoomId { get; init; }
    public string RoomName { get; init; } = "";
    public int FloorId { get; init; }
    public string FloorCode { get; init; } = "";
    public string FloorName { get; init; } = "";
    public byte FloorOrder { get; init; }
    public string? PhaseName { get; init; }
    public string? PhaseType { get; init; }
    public short? DurationDays { get; init; }
    public int? DurationMinutes { get; init; }
    public DateTime ArchivedAt { get; init; }
    public IEnumerable<ArchiveTaskResponseDto> Tasks { get; init; } = [];
}

public sealed class ArchiveTaskResponseDto
{
    public long Id { get; init; }
    public string Description { get; init; } = "";
    public string Status { get; init; } = "";
    public string? Note { get; init; }
    public string? ExecutorName { get; init; }
    public DateTime? CompletedAt { get; init; }
}
