using FMS.BusinessLogic.DTOs.Staff;

namespace FMS.BusinessLogic.Services.Staff;

public interface IStaffService
{
    Task<StaffMonthlyResponseDto> GetMonthlyAsync(CancellationToken cancellationToken);
}
