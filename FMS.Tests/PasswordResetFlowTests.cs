using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FMS.BusinessLogic.DTOs.Auth;
using FMS.BusinessLogic.Services;
using FMS.BusinessLogic.Services.Auth;
using FMS.BusinessLogic.Services.PasswordReset;
using FMS.DataAccess.Models;
using FMS.DataAccess.Repositories.EmailOutbox;
using FMS.DataAccess.Repositories.EmailVerificationTokens;
using FMS.DataAccess.Repositories.PasswordResetTokens;
using FMS.DataAccess.Repositories.Users;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace FMS.Tests;

public sealed class PasswordResetFlowTests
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

    // Mimics the real repository's single-use contract (first claim wins, a
    // second claim on the same hash gets null) without needing a real database.
    private sealed class MemoryPasswordResetTokens : IPasswordResetTokenRepository
    {
        public List<PasswordResetToken> Tokens { get; } = new();
        private int _nextId = 1;

        public Task<PasswordResetToken?> GetByIdAsync(int id) => Task.FromResult(Tokens.SingleOrDefault(t => t.Id == id));
        public Task<IEnumerable<PasswordResetToken>> GetAllAsync() => Task.FromResult<IEnumerable<PasswordResetToken>>(Tokens);
        public Task AddAsync(PasswordResetToken entity) { entity.Id = _nextId++; Tokens.Add(entity); return Task.CompletedTask; }
        public void Update(PasswordResetToken entity) { }
        public void Delete(PasswordResetToken entity) => Tokens.Remove(entity);
        public Task SaveChangesAsync() => Task.CompletedTask;

        public Task<PasswordResetToken?> GetByTokenHashAsync(byte[] tokenHash) =>
            Task.FromResult(Tokens.SingleOrDefault(t => t.TokenHash.SequenceEqual(tokenHash)));

        public Task InvalidateActiveTokensForUserAsync(int userId)
        {
            foreach (var token in Tokens.Where(t => t.UserId == userId && t.UsedAt == null))
                token.UsedAt = DateTime.UtcNow;
            return Task.CompletedTask;
        }

        public Task<PasswordResetToken?> TryClaimAsync(byte[] tokenHash)
        {
            var token = Tokens.SingleOrDefault(t => t.TokenHash.SequenceEqual(tokenHash) && t.UsedAt == null);
            if (token == null)
                return Task.FromResult<PasswordResetToken?>(null);

            token.UsedAt = DateTime.UtcNow;
            return Task.FromResult<PasswordResetToken?>(token);
        }
    }

    private sealed class MemoryEmailOutbox : IEmailOutboxRepository
    {
        public List<EmailOutbox> Messages { get; } = new();
        private long _nextId = 1;

        public Task<EmailOutbox?> GetByIdAsync(int id) => Task.FromResult(Messages.SingleOrDefault(m => m.Id == id));
        public Task<IEnumerable<EmailOutbox>> GetAllAsync() => Task.FromResult<IEnumerable<EmailOutbox>>(Messages);
        public Task AddAsync(EmailOutbox entity) { entity.Id = _nextId++; Messages.Add(entity); return Task.CompletedTask; }
        public void Update(EmailOutbox entity) { }
        public void Delete(EmailOutbox entity) => Messages.Remove(entity);
        public Task SaveChangesAsync() => Task.CompletedTask;
        public Task<List<EmailOutbox>> ClaimPendingBatchAsync(int batchSize) =>
            Task.FromResult(Messages.Where(m => m.Status == "Pending").Take(batchSize).ToList());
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

    private static AuthService CreateAuthService(
        MemoryUsers users, MemoryPasswordResetTokens tokens, MemoryEmailOutbox outbox, TimeProvider? timeProvider = null) =>
        new(users, new NoTokens(), tokens, new NoEmailVerificationTokens(), outbox, new PasswordResetTokenGenerator(), timeProvider ?? TimeProvider.System);

    private static string ExtractRawToken(EmailOutbox message) =>
        JsonDocument.Parse(message.Payload!).RootElement.GetProperty("token").GetString()!;

    private static User ActiveUser(int id = 1) => new()
    {
        Id = id,
        Username = $"user{id}",
        Email = $"user{id}@example.com",
        Role = "User",
        PasswordHash = "old-hash",
        IsActive = true,
        IsApproved = true
    };

    [Fact]
    public async Task ForgotPasswordReturnsTheSameResponseForKnownAndUnknownEmails()
    {
        var users = new MemoryUsers();
        users.Users.Add(ActiveUser());
        var controller = new FMS.Controllers.AuthController(CreateAuthService(users, new MemoryPasswordResetTokens(), new MemoryEmailOutbox()));

        var known = await controller.ForgotPassword(new ForgotPasswordDto { Email = "user1@example.com" }) as Microsoft.AspNetCore.Mvc.OkObjectResult;
        var unknown = await controller.ForgotPassword(new ForgotPasswordDto { Email = "nobody@example.com" }) as Microsoft.AspNetCore.Mvc.OkObjectResult;

        Assert.NotNull(known);
        Assert.NotNull(unknown);
        Assert.Equal(known!.Value!.ToString(), unknown!.Value!.ToString());
    }

    [Fact]
    public async Task ForgotPasswordStoresAHashNotTheRawTokenSentByEmail()
    {
        var users = new MemoryUsers();
        users.Users.Add(ActiveUser());
        var tokens = new MemoryPasswordResetTokens();
        var outbox = new MemoryEmailOutbox();
        var service = CreateAuthService(users, tokens, outbox);

        await service.ForgotPasswordAsync(new ForgotPasswordDto { Email = "user1@example.com" });

        var storedToken = Assert.Single(tokens.Tokens);
        var queuedMessage = Assert.Single(outbox.Messages);
        var rawToken = ExtractRawToken(queuedMessage);

        Assert.NotEqual(rawToken, Convert.ToBase64String(storedToken.TokenHash));
        Assert.Equal(storedToken.TokenHash, SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));
    }

    [Fact]
    public async Task ResetPasswordFailsOnceTheTokenHasExpired()
    {
        var fakeTime = new FakeTimeProvider(DateTimeOffset.UtcNow);
        var users = new MemoryUsers();
        users.Users.Add(ActiveUser());
        var tokens = new MemoryPasswordResetTokens();
        var outbox = new MemoryEmailOutbox();
        var service = CreateAuthService(users, tokens, outbox, fakeTime);

        await service.ForgotPasswordAsync(new ForgotPasswordDto { Email = "user1@example.com" });
        var rawToken = ExtractRawToken(outbox.Messages.Single());

        fakeTime.Advance(TimeSpan.FromMinutes(31));

        var result = await service.ResetPasswordAsync(new ResetPasswordDto { Token = rawToken, NewPassword = "new-pass-1" });

        Assert.False(result.Success);
        Assert.Equal("old-hash", users.Users[0].PasswordHash);
    }

    [Fact]
    public async Task ResetPasswordFailsTheSecondTimeTheSameTokenIsUsed()
    {
        var users = new MemoryUsers();
        users.Users.Add(ActiveUser());
        var tokens = new MemoryPasswordResetTokens();
        var outbox = new MemoryEmailOutbox();
        var service = CreateAuthService(users, tokens, outbox);

        await service.ForgotPasswordAsync(new ForgotPasswordDto { Email = "user1@example.com" });
        var rawToken = ExtractRawToken(outbox.Messages.Single());

        var first = await service.ResetPasswordAsync(new ResetPasswordDto { Token = rawToken, NewPassword = "new-pass-1" });
        var second = await service.ResetPasswordAsync(new ResetPasswordDto { Token = rawToken, NewPassword = "another-pass-2" });

        Assert.True(first.Success);
        Assert.False(second.Success);
        Assert.True(BCrypt.Net.BCrypt.Verify("new-pass-1", users.Users[0].PasswordHash));
    }

    [Fact]
    public async Task RequestingANewTokenInvalidatesTheOldOne()
    {
        var users = new MemoryUsers();
        users.Users.Add(ActiveUser());
        var tokens = new MemoryPasswordResetTokens();
        var outbox = new MemoryEmailOutbox();
        var service = CreateAuthService(users, tokens, outbox);

        await service.ForgotPasswordAsync(new ForgotPasswordDto { Email = "user1@example.com" });
        var oldRawToken = ExtractRawToken(outbox.Messages[0]);

        await service.ForgotPasswordAsync(new ForgotPasswordDto { Email = "user1@example.com" });
        var newRawToken = ExtractRawToken(outbox.Messages[1]);

        var oldResult = await service.ResetPasswordAsync(new ResetPasswordDto { Token = oldRawToken, NewPassword = "new-pass-1" });
        var newResult = await service.ResetPasswordAsync(new ResetPasswordDto { Token = newRawToken, NewPassword = "new-pass-1" });

        Assert.False(oldResult.Success);
        Assert.True(newResult.Success);
    }
}
