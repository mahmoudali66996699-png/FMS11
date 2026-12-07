namespace FMS.BusinessLogic.DTOs.Scan
{
    /// What the public scan page may know about a QR code: just enough to say which room it is.
    public class ScanRoomDto
    {
        public int RoomId { get; set; }
        public string RoomName { get; set; } = null!;
        public string FloorCode { get; set; } = null!;
    }

    public class ViewerSessionDto
    {
        public string Token { get; set; } = null!;
        public int RoomId { get; set; }
        public string RoomName { get; set; } = null!;
        public string FloorCode { get; set; } = null!;
    }
}
