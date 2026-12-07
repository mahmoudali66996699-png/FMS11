using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FMS.BusinessLogic.DTOs.Auth;
using FMS.BusinessLogic.Services;
using FMS.BusinessLogic.Services.Auth;
using FMS.BusinessLogic.Services.PasswordReset;
using FMS.BusinessLogic.Services.Users;
using FMS.DataAccess.Models;
using FMS.DataAccess.Repositories.EmailOutbox;
using FMS.DataAccess.Repositories.EmailVerificationTokens;
using FMS.DataAccess.Repositories.PasswordResetTokens;
using FMS.DataAccess.Repositories.Users;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace FMS.Tests;

public sealed class EmailVerificationTests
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
        public Task<IEnumerable<User>> GetPendingApprovalAsync() => Task.FromResult<IEnumerable<User>>(Users.Where(u => !u.IsApproved && u.EmailVerified));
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

    // Mimics the real repository's single-use contract (first claim wins, a
    // second claim on the same hash gets null) without needing a real database.
    private sealed class MemoryEmailVerificationTokens : IEmailVerificationTokenRepository
    {
        public List<EmailVerificationToken> Tokens { get; } = new();
        private int _nextId = 1;

        public Task<EmailVerificationToken?> GetByIdAsync(int id) => Task.FromResult(Tokens.SingleOrDefault(t => t.Id == id));
        public Task<IEnumerable<EmailVerificationToken>> GetAllAsync() => Task.FromResult<IEnumerable<EmailVerificationToken>>(Tokens);
        public Task AddAsync(EmailVerificationToken entity) { entity.Id = _nextId++; Tokens.Add(entity); return Task.CompletedTask; }
        public void Update(EmailVerificationToken entity) { }
        public void Delete(EmailVerificationToken entity) => Tokens.Remove(entity);
        public Task SaveChangesAsync() => Task.CompletedTask;

        public Task InvalidateActiveTokensForUserAsync(int userId)
        {
            foreach (var token in Tokens.Where(t => t.UserId == userId && t.UsedAt == null))
                token.UsedAt = DateTime.UtcNow;
            return Task.CompletedTask;
        }

        public Task<EmailVerificationToken?> TryClaimAsync(byte[] tokenHash)
        {
            var token = Tokens.SingleOrDefault(t => t.TokenHash.SequenceEqual(tokenHash) && t.UsedAt == null);
            if (token == null)
                return Task.FromResult<EmailVerificationToken?>(null);

            token.UsedAt = DateTime.UtcNow;
            return Task.FromResult<EmailVerificationToken?>(token);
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

    private sealed class Harness
    {
        public MemoryUsers Users { get; } = new();
        public MemoryEmailVerificationTokens Tokens { get; } = new();
        public MemoryEmailOutbox Outbox { get; } = new();
        public FakeTimeProvider Time { get; } = new(DateTimeOffset.UtcNow);
        public AuthService Service { get; }

        public Harness()
        {
            Service = new AuthService(Users, new NoTokens(), new NoPasswordResetTokens(), Tokens, Outbox,
                new PasswordResetTokenGenerator(), Time);
        }

        public Task<AuthResponseDto> RegisterAsync(string name = "amal") =>
            Service.RegisterAsync(new RegisterDto { Username = name, Email = $"{name}@example.com", Password = "secret-pass-1" });

        public string RawTokenOf(int messageIndex) =>
            JsonDocument.Parse(Outbox.Messages[messageIndex].Payload!).RootElement.GetProperty("token").GetString()!;
    }

    [Fact]
    public async Task RegisteringQueuesAVerificationEmailAndStoresOnlyAHashOfTheToken()
    {
        var h = new Harness();

        var result = await h.RegisterAsync();

        Assert.True(result.Success);
        var user = Assert.Single(h.Users.Users);
        Assert.False(user.EmailVerified);

        var message = Assert.Single(h.Outbox.Messages);
        Assert.Equal("EmailVerification", message.MessageType);
        Assert.Equal(user.Id, message.RecipientUserId);

        var stored = Assert.Single(h.Tokens.Tokens);
        var raw = h.RawTokenOf(0);
        Assert.Equal(user.Id, stored.UserId);
        Assert.Equal(SHA256.HashData(Encoding.UTF8.GetBytes(raw)), stored.TokenHash);
        Assert.NotEqual(raw, Convert.ToBase64String(stored.TokenHash));
        Assert.Equal(h.Time.GetUtcNow().UtcDateTime.AddHours(24), stored.ExpiresAt);
    }

    [Fact]
    public async Task VerifyEmailMarksTheEmailVerifiedAndTheLinkWorksOnlyOnce()
    {
        var h = new Harness();
        await h.RegisterAsync();
        var raw = h.RawTokenOf(0);

        var first = await h.Service.VerifyEmailAsync(new VerifyEmailDto { Token = raw });
        var second = await h.Service.VerifyEmailAsync(new VerifyEmailDto { Token = raw });

        Assert.True(first.Success);
        Assert.True(h.Users.Users.Single().EmailVerified);
        Assert.False(second.Success);
    }

    [Fact]
    public async Task VerifyEmailFailsOnceTheLinkHasExpired()
    {
        var h = new Harness();
        await h.RegisterAsync();
        var raw = h.RawTokenOf(0);

        h.Time.Advance(TimeSpan.FromHours(25));
        var result = await h.Service.VerifyEmailAsync(new VerifyEmailDto { Token = raw });

        Assert.False(result.Success);
        Assert.False(h.Users.Users.Single().EmailVerified);
    }

    [Fact]
    public async Task VerifyEmailRejectsATokenThatWasNeverIssued()
    {
        var h = new Harness();
        await h.RegisterAsync();

        var result = await h.Service.VerifyEmailAsync(new VerifyEmailDto { Token = "made-up-token" });

        Assert.False(result.Success);
        Assert.False(h.Users.Users.Single().EmailVerified);
    }

    [Fact]
    public async Task LoginIsBlockedUntilTheEmailIsVerified()
    {
        var h = new Harness();
        await h.RegisterAsync();
        // Even an account an admin already switched on must prove its email first.
        var user = h.Users.Users.Single();
        user.IsApproved = true;
        user.IsActive = true;

        var before = await h.Service.LoginAsync(new LoginDto { Username = "amal", Password = "secret-pass-1" });
        await h.Service.VerifyEmailAsync(new VerifyEmailDto { Token = h.RawTokenOf(0) });
        var after = await h.Service.LoginAsync(new LoginDto { Username = "amal", Password = "secret-pass-1" });

        Assert.False(before.Success);
        Assert.Contains("not verified", before.Message);
        Assert.True(after.Success);
    }

    [Fact]
    public async Task LoginDoesNotRevealVerificationStateForAWrongPassword()
    {
        var h = new Harness();
        await h.RegisterAsync();

        var result = await h.Service.LoginAsync(new LoginDto { Username = "amal", Password = "wrong-password" });

        Assert.False(result.Success);
        Assert.Equal("Incorrect username or password", result.Message);
    }

    [Fact]
    public async Task ResendingReplacesTheOldLinkWithANewOne()
    {
        var h = new Harness();
        await h.RegisterAsync();
        var oldRaw = h.RawTokenOf(0);

        await h.Service.ResendVerificationAsync(new ResendVerificationDto { Email = "amal@example.com" });
        var newRaw = h.RawTokenOf(1);

        var oldResult = await h.Service.VerifyEmailAsync(new VerifyEmailDto { Token = oldRaw });
        var newResult = await h.Service.VerifyEmailAsync(new VerifyEmailDto { Token = newRaw });

        Assert.Equal(2, h.Outbox.Messages.Count);
        Assert.False(oldResult.Success);
        Assert.True(newResult.Success);
    }

    [Fact]
    public async Task ResendingDoesNothingForUnknownOrAlreadyVerifiedEmails()
    {
        var h = new Harness();
        await h.RegisterAsync();
        await h.Service.VerifyEmailAsync(new VerifyEmailDto { Token = h.RawTokenOf(0) });
        var queuedBefore = h.Outbox.Messages.Count;

        await h.Service.ResendVerificationAsync(new ResendVerificationDto { Email = "nobody@example.com" });
        await h.Service.ResendVerificationAsync(new ResendVerificationDto { Email = "amal@example.com" });

        Assert.Equal(queuedBefore, h.Outbox.Messages.Count);
    }

    [Fact]
    public async Task ResendVerificationReturnsTheSameResponseForKnownAndUnknownEmails()
    {
        var h = new Harness();
        await h.RegisterAsync();
        var controller = new FMS.Controllers.AuthController(h.Service);

        var known = await controller.ResendVerification(new ResendVerificationDto { Email = "amal@example.com" }) as OkObjectResult;
        var unknown = await controller.ResendVerification(new ResendVerificationDto { Email = "nobody@example.com" }) as OkObjectResult;

        Assert.NotNull(known);
        Assert.NotNull(unknown);
        Assert.Equal(known!.Value!.ToString(), unknown!.Value!.ToString());
    }

    [Fact]
    public async Task AnAdminCannotApproveAnAccountWhoseEmailIsNotVerified()
    {
        var users = new MemoryUsers();
        users.Users.Add(new User { Id = 1, Username = "u", Email = "u@example.com", Role = "User", EmailVerified = false });
        users.Users.Add(new User { Id = 2, Username = "v", Email = "v@example.com", Role = "User", EmailVerified = true });
        var service = new UserService(users, NullLogger<UserService>.Instance);

        var unverified = await service.ApproveAsync(1);
        var verified = await service.ApproveAsync(2);

        Assert.False(unverified.Success);
        Assert.False(users.Users[0].IsApproved);
        Assert.True(verified.Success);
        Assert.True(users.Users[1].IsApproved);
    }
}
