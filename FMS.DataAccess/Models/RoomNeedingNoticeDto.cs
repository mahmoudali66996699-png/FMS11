namespace FMS.DataAccess.Models
{
    public class RoomNeedingNoticeDto
    {
        public int RoomId { get; set; }
        public string RoomName { get; set; } = null!;
        public string FloorCode { get; set; } = null!;
        public int PhaseRunId { get; set; }
    }
}
