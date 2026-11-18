using FMS.BusinessLogic.DTOs.Phase;

namespace FMS.BusinessLogic.DTOs.Rooms
{
    public class RoomResponseDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int FloorId { get; set; }
        public int CategoryId { get; set; }
        public string QrCodeToken { get; set; } = string.Empty;
        public List<PhaseResponseDto> Phases { get; set; } = new();
    }

    
}
