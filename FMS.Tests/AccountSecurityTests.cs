using FMS.BusinessLogic.DTOs.Auth;
using FMS.BusinessLogic.DTOs.Users;
using FMS.BusinessLogic.Services;
using FMS.BusinessLogic.Services.Auth;
using FMS.BusinessLogic.Services.PasswordReset;
using FMS.BusinessLogic.Services.Users;
using FMS.Controllers;
using FMS.DataAccess.Models;
using FMS.DataAccess.Repositories.EmailOutbox;
using FMS.DataAccess.Repositories.EmailVerificationTokens;
using FMS.DataAccess.Repositories.PasswordResetTokens;
using FMS.DataAccess.Repositories.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging.Abstractions;
using System.Reflection;
using Xunit;

namespace FMS.Tests;

public sealed class AccountSecurityTests
{
    private sealed class MemoryUsers : IUserRepository
    {
        public List<User> Users { get; } = new();

        public Task<User?> GetByIdAsync(int id) => Task.FromResult(Users.SingleOrDefault(u => u.Id == id));
        public Task<IEnumerable<User>> GetAllAsync() => Task.FromResult<IEnumerable<User>>(Users);
        public Task AddAsync(User entity) { entity.Id = Users.Count + 1; Users.Add(entity); return Task.CompletedTask; }
        public void Update(User entity) { }
        public void Delete(User entity) => Users.Remove(entity);
        public Task SaveChangesAsync() => Task.CompletedTask;
        public Task<User?> GetByEmailAsync(string email) => Task.FromResult(Users.SingleOrDefault(u => u.Email == email));
        public Task<User?> GetByUsernameAsync(string username) => Task.FromResult(Users.SingleOrDefault(u => u.Username == username));
        public Task<IEnumerable<User>> GetAllWithProfileAsync() => GetAllAsync();
        public Task<IEnumerable<User>> GetPendingApprovalAsync() => Task.FromResult<IEnumerable<User>>(Users.Where(u => !u.IsApproved));
    }

    private sealed class NoTokens : ITokenService
    {
        public string GenerateToken(User user) => "token";
        public string GenerateViewerToken(int roomId) => $"viewer-{roomId}";
    }

    private sealed class NoPasswordResetTokens : IPasswordResetTokenRepository
    {
        public Task<PasswordResetToken?> GetByIdAsync(int id) => Task.FromResult<PasswordResetToken?>(null);
        public Task<IEnumerable<PasswordResetToken>> GetAllAsync() => Task.FromResult<IEnumerable<PasswordResetToken>>(Array.Empty<PasswordResetToken>());
        public Task AddAsync(PasswordResetToken entity) => Task.CompletedTask;
        public void Update(PasswordResetToken entity) { }
        public void Delete(PasswordResetToken entity) { }
        public Task SaveChangesAsync() => Task.CompletedTask;
        public Task<PasswordResetToken?> GetByTokenHashAsync(byte[] tokenHash) => Task.FromResult<PasswordResetToken?>(null);
        public Task InvalidateActiveTokensForUserAsync(int userId) => Task.CompletedTask;
        public Task<PasswordResetToken?> TryClaimAsync(byte[] tokenHash) => Task.FromResult<PasswordResetToken?>(null);
    }

    private sealed class NoEmailVerificationTokens : IEmailVerificationTokenRepository
    {
        public Task<EmailVerificationToken?> GetByIdAsync(int id) => Task.FromResult<EmailVerificationToken?>(null);
        public Task<IEnumerable<EmailVerificationToken>> GetAllAsync() => Task.FromResult<IEnumerable<EmailVerificationToken>>(Array.Empty<EmailVerificationToken>());
        public Task AddAsync(EmailVerificationToken entity) => Task.CompletedTask;
        public void Update(EmailVerificationToken entity) { }
        public void Delete(EmailVerificationToken entity) { }
        public Task SaveChangesAsync() => Task.CompletedTask;
        public Task InvalidateActiveTokensForUserAsync(int userId) => Task.CompletedTask;
        public Task<EmailVerificationToken?> TryClaimAsync(byte[] tokenHash) => Task.FromResult<EmailVerificationToken?>(null);
    }

    private sealed class NoEmailOutbox : IEmailOutboxRepository
    {
        public Task<EmailOutbox?> GetByIdAsync(int id) => Task.FromResult<EmailOutbox?>(null);
        public Task<IEnumerable<EmailOutbox>> GetAllAsync() => Task.FromResult<IEnumerable<EmailOutbox>>(Array.Empty<EmailOutbox>());
        public Task AddAsync(EmailOutbox entity) => Task.CompletedTask;
        public void Update(EmailOutbox entity) { }
        public void Delete(EmailOutbox entity) { }
        public Task SaveChangesAsync() => Task.CompletedTask;
        public Task<List<EmailOutbox>> ClaimPendingBatchAsync(int batchSize) => Task.FromResult(new List<EmailOutbox>());
    }

    private static AuthService CreateAuthService(MemoryUsers users) =>
        new(users, new NoTokens(), new NoPasswordResetTokens(), new NoEmailVerificationTokens(), new NoEmailOutbox(), new PasswordResetTokenGenerator(), TimeProvider.System);

    [Fact]
    public async Task SelfRegistrationAlwaysCreatesAPendingPlainUser()
    {
        var users = new MemoryUsers();
        var service = CreateAuthService(users);

        var result = await service.RegisterAsync(new RegisterDto { Username = "mallory", Email = "m@example.com", Password = "secret1" });

        Assert.True(result.Success);
        var created = users.Users.Single();
        Assert.Equal("User", created.Role);
        Assert.False(created.IsApproved);
        Assert.False(created.IsActive);
        Assert.False(created.EmailVerified);
    }

    [Fact]
    public void RegisterRequestCannotCarryARole()
    {
        Assert.Null(typeof(RegisterDto).GetProperty("Role"));
    }

    [Fact]
    public async Task AdminResetReplacesThePasswordHashAndRejectsUnknownUsers()
    {
        var users = new MemoryUsers();
        users.Users.Add(new User { Id = 5, Username = "u", Email = "u@example.com", Role = "User", PasswordHash = BCrypt.Net.BCrypt.HashPassword("old-pass") });
        var service = new UserService(users, NullLogger<UserService>.Instance);

        var ok = await service.ResetPasswordAsync(5, new AdminResetPasswordDto { NewPassword = "new-pass-1" });
        var missing = await service.ResetPasswordAsync(99, new AdminResetPasswordDto { NewPassword = "new-pass-1" });

        Assert.True(ok.Success);
        Assert.True(BCrypt.Net.BCrypt.Verify("new-pass-1", users.Users[0].PasswordHash));
        Assert.False(BCrypt.Net.BCrypt.Verify("old-pass", users.Users[0].PasswordHash));
        Assert.False(missing.Success);
        Assert.Equal(FMS.Common.ErrorType.NotFound, missing.ErrorType);
    }

    [Fact]
    public void AuthExposesOnlyTheIntendedAnonymousActionsAndUserManagementStaysAdminOnly()
    {
        // The self-service reset flow (forgot/reset-password) is intentional and token-based;
        // this just pins the anonymous surface so a stray admin-style action can't sneak in here.
        var authActions = typeof(AuthController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Select(m => m.Name)
            .OrderBy(n => n)
            .ToArray();
        Assert.Equal(new[] { "ForgotPassword", "Login", "Register", "ResendVerification", "ResetPassword", "VerifyEmail" }, authActions);

        var authorize = typeof(UsersController).GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(authorize);
        Assert.Equal("Admin", authorize!.Roles);
    }
}
