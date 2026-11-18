using FMS.BusinessLogic.DTOs.Profiles;
using FMS.Common;
using FMS.DataAccess.Models;
using FMS.DataAccess.Repositories.Profiles;
using FMS.DataAccess.Repositories.Users;
using Microsoft.Extensions.Logging;

namespace FMS.BusinessLogic.Services.Profiles;

public class ProfileService : IProfileService
{
    private readonly IProfileRepository _profileRepository;
    private readonly IUserRepository _userRepository;
    private readonly ILogger<ProfileService> _logger;

    public ProfileService(IProfileRepository profileRepository, IUserRepository userRepository, ILogger<ProfileService> logger)
    {
        _profileRepository = profileRepository;
        _userRepository = userRepository;
        _logger = logger;
    }

    public async Task<Result<ProfileDto>> GetByUserIdAsync(int userId)
    {
        var profile = await _profileRepository.GetByUserIdAsync(userId);

        // A user may not have a Profile row yet (Profile is optional on User).
        // Return an empty-shell DTO built from User data instead of failing,
        // so the account page always has something to render.
        if (profile == null)
        {
            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null)
                return Result<ProfileDto>.Fail("User not found", ErrorType.NotFound);

            return Result<ProfileDto>.Ok(new ProfileDto
            {
                Id = 0,
                UserId = user.Id,
                FullName = string.Empty,
                JobTitle = null,
                PhoneNumber = null,
                ProfileImage = null,
                Username = user.Username,
                Email = user.Email,
                Role = user.Role,
                IsActive = user.IsActive,
                IsApproved = user.IsApproved
            });
        }

        return Result<ProfileDto>.Ok(MapToDto(profile));
    }

    public async Task<Result<ProfileDto>> UpdateAsync(int userId, UpdateProfileDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.FullName))
            return Result<ProfileDto>.Fail("Full name is required");

        if (dto.FullName.Length > 150)
            return Result<ProfileDto>.Fail("Full name must not exceed 150 characters");

        if (dto.JobTitle?.Length > 100)
            return Result<ProfileDto>.Fail("Job title must not exceed 100 characters");

        if (dto.PhoneNumber?.Length > 30)
            return Result<ProfileDto>.Fail("Phone number must not exceed 30 characters");

        try
        {
            var profile = await _profileRepository.GetTrackedByUserIdAsync(userId);

            if (profile == null)
            {
                var user = await _userRepository.GetByIdAsync(userId);
                if (user == null)
                    return Result<ProfileDto>.Fail("User not found", ErrorType.NotFound);

                profile = new Profile
                {
                    UserId = userId,
                    FullName = dto.FullName,
                    JobTitle = dto.JobTitle,
                    PhoneNumber = dto.PhoneNumber
                };
                await _profileRepository.AddAsync(profile);
            }
            else
            {
                profile.FullName = dto.FullName;
                profile.JobTitle = dto.JobTitle;
                profile.PhoneNumber = dto.PhoneNumber;
                _profileRepository.Update(profile);
            }

            await _profileRepository.SaveChangesAsync();

            var saved = await _profileRepository.GetByUserIdAsync(userId);
            return Result<ProfileDto>.Ok(MapToDto(saved!), "Profile updated successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update profile for user {UserId}.", userId);
            return Result<ProfileDto>.Fail("Failed to update the profile.", ErrorType.Unexpected);
        }
    }

    public async Task<Result<ProfileDto>> UpdateImageAsync(int userId, string imagePath)
    {
        if (string.IsNullOrWhiteSpace(imagePath))
            return Result<ProfileDto>.Fail("Image path is required");

        if (imagePath.Length > 255)
            return Result<ProfileDto>.Fail("Image path must not exceed 255 characters");

        try
        {
            var profile = await _profileRepository.GetTrackedByUserIdAsync(userId);

            if (profile == null)
            {
                var user = await _userRepository.GetByIdAsync(userId);
                if (user == null)
                    return Result<ProfileDto>.Fail("User not found", ErrorType.NotFound);

                profile = new Profile
                {
                    UserId = userId,
                    FullName = string.Empty,
                    ProfileImage = imagePath
                };
                await _profileRepository.AddAsync(profile);
            }
            else
            {
                profile.ProfileImage = imagePath;
                _profileRepository.Update(profile);
            }

            await _profileRepository.SaveChangesAsync();

            var saved = await _profileRepository.GetByUserIdAsync(userId);
            return Result<ProfileDto>.Ok(MapToDto(saved!), "Profile image updated successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update profile image for user {UserId}.", userId);
            return Result<ProfileDto>.Fail("Failed to update the profile image.", ErrorType.Unexpected);
        }
    }

    public async Task<Result<ProfileDto>> DeleteImageAsync(int userId)
    {
        var profile = await _profileRepository.GetTrackedByUserIdAsync(userId);
        if (profile == null)
            return Result<ProfileDto>.Fail("Profile not found", ErrorType.NotFound);

        if (profile.ProfileImage == null)
            return Result<ProfileDto>.Fail("Profile has no image to delete");

        try
        {
            profile.ProfileImage = null;
            _profileRepository.Update(profile);
            await _profileRepository.SaveChangesAsync();

            var saved = await _profileRepository.GetByUserIdAsync(userId);
            return Result<ProfileDto>.Ok(MapToDto(saved!), "Profile image deleted successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete profile image for user {UserId}.", userId);
            return Result<ProfileDto>.Fail("Failed to delete the profile image.", ErrorType.Unexpected);
        }
    }

    private static ProfileDto MapToDto(Profile profile) => new()
    {
        Id = profile.Id,
        UserId = profile.UserId,
        FullName = profile.FullName,
        JobTitle = profile.JobTitle,
        PhoneNumber = profile.PhoneNumber,
        ProfileImage = profile.ProfileImage,
        Username = profile.User.Username,
        Email = profile.User.Email,
        Role = profile.User.Role,
        IsActive = profile.User.IsActive,
        IsApproved = profile.User.IsApproved
    };
}