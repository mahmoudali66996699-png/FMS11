using FMS.BusinessLogic.DTOs.Phase;

namespace FMS.BusinessLogic.DTOs.Rooms
{

    public class CreateRoomDto
    {
        public string Name { get; set; } = null!;
        public int FloorId { get; set; }
        public int CategoryId { get; set; }
        public List<CreatePhaseDto> Phases { get; set; } = new();
    }
}