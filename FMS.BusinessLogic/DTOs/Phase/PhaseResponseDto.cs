

namespace FMS.BusinessLogic.DTOs.Phase
{
    public class PhaseResponseDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string PhaseType { get; set; } = string.Empty;
        public int DurationDays { get; set; }

        public int? DurationMinutes { get; set; }
        public int DisplayOrder { get; set; }
    }
}
