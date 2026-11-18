namespace FMS.BusinessLogic.DTOs.Staff;

public sealed class StaffMonthlyResponseDto
{
    public string Month { get; init; } = "";
    public string TimeZone { get; init; } = "";
    public IEnumerable<StaffMemberResponseDto> Staff { get; init; } = [];
}

public sealed class StaffMemberResponseDto
{
    public int Id { get; init; }
    public string Username { get; init; } = "";
    public string? FullName { get; init; }
    public int TasksCompleted { get; init; }
    public int RoomsCompleted { get; init; }
    public IEnumerable<StaffTaskResponseDto> Tasks { get; init; } = [];
}

public sealed class StaffTaskResponseDto
{
    public long Id { get; init; }
    public int RoomId { get; init; }
    public string RoomName { get; init; } = "";
    public string FloorCode { get; init; } = "";
    public string Description { get; init; } = "";
    public string? PhaseName { get; init; }
    public DateTime CompletedAt { get; init; }
}
