using FMS.BusinessLogic.DTOs.Users;
using FMS.Common;
using FMS.DataAccess.Models;
using FMS.DataAccess.Repositories.Users;
using Microsoft.Extensions.Logging;

namespace FMS.BusinessLogic.Services.Users;

public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly ILogger<UserService> _logger;

    public UserService(IUserRepository userRepository, ILogger<UserService> logger)
    {
        _userRepository = userRepository;
        _logger = logger;
    }

    public async Task<Result<IEnumerable<UserDto>>> GetAllAsync()
    {
        var users = await _userRepository.GetAllWithProfileAsync();
        return Result<IEnumerable<UserDto>>.Ok(users.Select(MapToDto));
    }

    public async Task<Result<IEnumerable<UserDto>>> GetPendingApprovalAsync()
    {
        var users = await _userRepository.GetPendingApprovalAsync();
        return Result<IEnumerable<UserDto>>.Ok(users.Select(MapToDto));
    }

    public async Task<Result<UserDto>> GetByIdAsync(int id)
    {
        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
            return Result<UserDto>.Fail("User not found", ErrorType.NotFound);

        return Result<UserDto>.Ok(MapToDto(user));
    }

    public async Task<Result<UserDto>> ApproveAsync(int id)
    {
        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
            return Result<UserDto>.Fail("User not found", ErrorType.NotFound);

        if (user.IsApproved && user.IsActive)
            return Result<UserDto>.Fail("User is already approved");

        // Approval vouches for a real person; that starts with a confirmed email address.
        if (!user.EmailVerified)
            return Result<UserDto>.Fail("The user's email address has not been verified yet");

        try
        {
            user.IsApproved = true;
            user.IsActive = true;
            _userRepository.Update(user);
            await _userRepository.SaveChangesAsync();

            return Result<UserDto>.Ok(MapToDto(user), "User approved successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to approve user {UserId}.", id);
            return Result<UserDto>.Fail("Failed to approve the user.", ErrorType.Unexpected);
        }
    }

    public async Task<Result<UserDto>> RejectAsync(int id)
    {
        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
            return Result<UserDto>.Fail("User not found", ErrorType.NotFound);

        if (!user.IsApproved && !user.IsActive)
            return Result<UserDto>.Fail("User is already rejected");

        try
        {
            user.IsApproved = false;
            user.IsActive = false;
            _userRepository.Update(user);
            await _userRepository.SaveChangesAsync();

            return Result<UserDto>.Ok(MapToDto(user), "User rejected successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to reject user {UserId}.", id);
            return Result<UserDto>.Fail("Failed to reject the user.", ErrorType.Unexpected);
        }
    }

    public async Task<Result<UserDto>> ActivateAsync(int id)
    {
        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
            return Result<UserDto>.Fail("User not found", ErrorType.NotFound);

        if (!user.IsApproved)
            return Result<UserDto>.Fail("User must be approved before activation");

        if (user.IsActive)
            return Result<UserDto>.Fail("User is already active");

        try
        {
            user.IsActive = true;
            _userRepository.Update(user);
            await _userRepository.SaveChangesAsync();

            return Result<UserDto>.Ok(MapToDto(user), "User activated successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to activate user {UserId}.", id);
            return Result<UserDto>.Fail("Failed to activate the user.", ErrorType.Unexpected);
        }
    }

    public async Task<Result<UserDto>> DeactivateAsync(int id)
    {
        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
            return Result<UserDto>.Fail("User not found", ErrorType.NotFound);

        if (!user.IsActive)
            return Result<UserDto>.Fail("User is already inactive");

        try
        {
            user.IsActive = false;
            _userRepository.Update(user);
            await _userRepository.SaveChangesAsync();

            return Result<UserDto>.Ok(MapToDto(user), "User deactivated successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to deactivate user {UserId}.", id);
            return Result<UserDto>.Fail("Failed to deactivate the user.", ErrorType.Unexpected);
        }
    }

    public async Task<Result<UserDto>> ResetPasswordAsync(int id, AdminResetPasswordDto dto)
    {
        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
            return Result<UserDto>.Fail("User not found", ErrorType.NotFound);

        try
        {
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
            // Invalidates every JWT issued before this moment, same as a self-service reset.
            user.SecurityStamp = Guid.NewGuid();
            _userRepository.Update(user);
            await _userRepository.SaveChangesAsync();

            return Result<UserDto>.Ok(MapToDto(user), "Password reset successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to reset the password of user {UserId}.", id);
            return Result<UserDto>.Fail("Failed to reset the password.", ErrorType.Unexpected);
        }
    }

    private static UserDto MapToDto(User user) => new()
    {
        Id = user.Id,
        Username = user.Username,
        Email = user.Email,
        Role = user.Role,
        IsActive = user.IsActive,
        IsApproved = user.IsApproved,
        EmailVerified = user.EmailVerified,
        CreatedAt = user.CreatedAt,
        LastLoginAt = user.LastLoginAt,
        FullName = user.Profile?.FullName,
        ProfileImage = user.Profile?.ProfileImage
    };
}