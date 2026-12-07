using FMS.DataAccess.Models;
using BCrypt.Net;
using System.Text.Json;
using FMS.BusinessLogic.DTOs.Auth;
using FMS.BusinessLogic.Services.PasswordReset;
using FMS.DataAccess.Repositories.EmailOutbox;
using FMS.DataAccess.Repositories.PasswordResetTokens;
using FMS.DataAccess.Repositories.Users;

namespace FMS.BusinessLogic.Services.Auth;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly ITokenService _tokenService;
    private readonly IPasswordResetTokenRepository _passwordResetTokenRepository;
    private readonly IEmailOutboxRepository _emailOutboxRepository;
    private readonly IPasswordResetTokenGenerator _passwordResetTokenGenerator;
    private readonly TimeProvider _timeProvider;

    public AuthService(
        IUserRepository userRepository,
        ITokenService tokenService,
        IPasswordResetTokenRepository passwordResetTokenRepository,
        IEmailOutboxRepository emailOutboxRepository,
        IPasswordResetTokenGenerator passwordResetTokenGenerator,
        TimeProvider timeProvider)
    {
        _userRepository = userRepository;
        _tokenService = tokenService;
        _passwordResetTokenRepository = passwordResetTokenRepository;
        _emailOutboxRepository = emailOutboxRepository;
        _passwordResetTokenGenerator = passwordResetTokenGenerator;
        _timeProvider = timeProvider;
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
            // The role is never taken from the client: self-registered accounts are always plain users.
            Role = "User",
            // A freshly registered account must be pending admin review, not pre-approved.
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

    public async Task ForgotPasswordAsync(ForgotPasswordDto dto)
    {
        var user = await _userRepository.GetByEmailAsync(dto.Email);

        // Silently do nothing for an unknown or inactive account: the controller
        // always returns the same generic message regardless of what happens here.
        if (user == null || !user.IsActive)
            return;

        await _passwordResetTokenRepository.InvalidateActiveTokensForUserAsync(user.Id);

        var rawToken = _passwordResetTokenGenerator.GenerateRawToken();
        var tokenHash = _passwordResetTokenGenerator.Hash(rawToken);

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        await _passwordResetTokenRepository.AddAsync(new PasswordResetToken
        {
            UserId = user.Id,
            TokenHash = tokenHash,
            ExpiresAt = now.AddMinutes(30)
        });

        // The raw token only ever lives here, transiently, until the worker sends
        // the email and clears it. It is never written anywhere else.
        var payload = JsonSerializer.Serialize(new { token = rawToken, username = user.Username });
        await _emailOutboxRepository.AddAsync(new EmailOutbox
        {
            RecipientUserId = user.Id,
            MessageType = "PasswordReset",
            Payload = payload,
            Status = "Pending",
            NextAttemptAt = now
        });

        // One SaveChanges: the new token and the queued email commit together,
        // or neither does.
        await _passwordResetTokenRepository.SaveChangesAsync();
    }

    public async Task<AuthResponseDto> ResetPasswordAsync(ResetPasswordDto dto)
    {
        const string genericError = "This reset link is invalid or has expired";

        // TryClaimAsync commits the instant it runs: whichever concurrent request
        // gets here first wins the token, win or lose, before anything below runs.
        var tokenHash = _passwordResetTokenGenerator.Hash(dto.Token);
        var claimedToken = await _passwordResetTokenRepository.TryClaimAsync(tokenHash);

        // Expiry is checked here, not in the claim's SQL, so it stays testable with
        // a fake clock. The claim above already marked it used either way, which is
        // harmless: an expired token was never going to succeed.
        if (claimedToken == null || claimedToken.ExpiresAt <= _timeProvider.GetUtcNow().UtcDateTime)
            return new AuthResponseDto { Success = false, Message = genericError };

        var user = await _userRepository.GetByIdAsync(claimedToken.UserId);
        if (user == null)
            return new AuthResponseDto { Success = false, Message = genericError };

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
        // Invalidates every JWT issued before this moment, including a stolen one.
        user.SecurityStamp = Guid.NewGuid();
        _userRepository.Update(user);

        await _emailOutboxRepository.AddAsync(new EmailOutbox
        {
            RecipientUserId = user.Id,
            MessageType = "PasswordChanged",
            Status = "Pending",
            NextAttemptAt = _timeProvider.GetUtcNow().UtcDateTime
        });

        await _userRepository.SaveChangesAsync();

        return new AuthResponseDto { Success = true, Message = "Your password has been reset successfully" };
    }
}