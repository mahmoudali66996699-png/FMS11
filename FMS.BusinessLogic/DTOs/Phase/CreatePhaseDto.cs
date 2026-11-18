namespace FMS.BusinessLogic.DTOs.Phase
{

    public class CreatePhaseDto
    {
        public string Name { get; set; } = null!;
        public string PhaseType { get; set; } = null!; // "Test" or "Inspection"
        public short DurationDays { get; set; }

        public int? DurationMinutes { get; set; }
        public short DisplayOrder { get; set; }
    }
}