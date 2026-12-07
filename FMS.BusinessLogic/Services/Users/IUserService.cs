using FMS.BusinessLogic.DTOs.Users;
using FMS.Common;

namespace FMS.BusinessLogic.Services.Users;

public interface IUserService
{
    Task<Result<IEnumerable<UserDto>>> GetAllAsync();
    Task<Result<IEnumerable<UserDto>>> GetPendingApprovalAsync();
    Task<Result<UserDto>> GetByIdAsync(int id);

    Task<Result<UserDto>> ApproveAsync(int id);
    Task<Result<UserDto>> RejectAsync(int id);
    Task<Result<UserDto>> ActivateAsync(int id);
    Task<Result<UserDto>> DeactivateAsync(int id);
    Task<Result<UserDto>> ResetPasswordAsync(int id, AdminResetPasswordDto dto);
}