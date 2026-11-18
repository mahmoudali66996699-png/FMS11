using FMS.DataAccess.Models;
using BCrypt.Net;
using FMS.BusinessLogic.DTOs.Auth;
using FMS.DataAccess.Repositories.Users;

namespace FMS.BusinessLogic.Services.Auth;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly ITokenService _tokenService;

    public AuthService(IUserRepository userRepository, ITokenService tokenService)
    {
        _userRepository = userRepository;
        _tokenService = tokenService;
    }

    public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto)
    {
        if (await _userRepository.GetByEmailAsync(dto.Email) != null)
            return new AuthResponseDto { Success = false, Message = "The email is already in use" };

        if (await _userRepository.GetByUsernameAsync(dto.Username) != null)
            return new AuthResponseDto { Success = false, Message = "The username is already in use" };

        var user = new User
        {
            Username = dto.Username,
            Email = dto.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            Role = dto.Role,
            // FIX: a freshly registered account must be pending admin review,
            // not pre-approved. Previously IsApproved was hardcoded to true,
            // which made the whole approve/reject workflow pointless.
            IsActive = false,
            IsApproved = false,
            CreatedAt = DateTime.UtcNow
        };

        await _userRepository.AddAsync(user);
        await _userRepository.SaveChangesAsync();

        return new AuthResponseDto { Success = true, Message = "Your account has been created and is awaiting admin approval", UserId = user.Id };
    }

    public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
    {
        const string genericError = "Incorrect username or password";

        var user = await _userRepository.GetByUsernameAsync(dto.Username);
        if (user == null)
            return new AuthResponseDto { Success = false, Message = genericError };

        bool passwordValid = BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash);
        if (!passwordValid)
            return new AuthResponseDto { Success = false, Message = genericError };

        // FIX: check approval before activity, otherwise every pending user
        // (IsApproved=false, IsActive=false) incorrectly sees "account suspended"
        // instead of "awaiting approval".
        if (!user.IsApproved)
            return new AuthResponseDto { Success = false, Message = "The account is awaiting approval from the administration" };

        if (!user.IsActive)
            return new AuthResponseDto { Success = false, Message = "The account is suspended, contact the administration" };

        var token = _tokenService.GenerateToken(user);

        return new AuthResponseDto
        {
            Success = true,
            Message = "Logged in successfully",
            UserId = user.Id,
            Token = token,
            Username = user.Username,
            Role = user.Role
        };
    }

    public async Task<AuthResponseDto> ForgotPasswordAsync(ForgotPasswordDto dto)
    {
        var user = await _userRepository.GetByEmailAsync(dto.Email);
        if (user == null)
            return new AuthResponseDto { Success = false, Message = "The email address is not registered" };

        return new AuthResponseDto { Success = true, Message = "The email is correct you can set a new password" };
    }

    public async Task<AuthResponseDto> ResetPasswordAsync(ResetPasswordDto dto)
    {
        var user = await _userRepository.GetByEmailAsync(dto.Email);
        if (user == null)
            return new AuthResponseDto { Success = false, Message = "The email address is not registered" };

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
        await _userRepository.SaveChangesAsync();

        return new AuthResponseDto { Success = true, Message = "The password has been changed successfully" };
    }
}