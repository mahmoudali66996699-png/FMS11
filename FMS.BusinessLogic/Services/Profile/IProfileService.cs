using FMS.BusinessLogic.DTOs.Profiles;
using FMS.Common;

namespace FMS.BusinessLogic.Services.Profiles;

public interface IProfileService
{
    Task<Result<ProfileDto>> GetByUserIdAsync(int userId);
    Task<Result<ProfileDto>> UpdateAsync(int userId, UpdateProfileDto dto);
    Task<Result<ProfileDto>> UpdateImageAsync(int userId, string imagePath);
    Task<Result<ProfileDto>> DeleteImageAsync(int userId);
}