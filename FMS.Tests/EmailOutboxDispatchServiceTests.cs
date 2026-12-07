using FMS.BusinessLogic.Services.Email;
using FMS.DataAccess.Models;
using FMS.DataAccess.Repositories.EmailOutbox;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace FMS.Tests;

public sealed class EmailOutboxDispatchServiceTests
{
    private sealed class MemoryEmailOutbox : IEmailOutboxRepository
    {
        public List<EmailOutbox> Messages { get; }
        private long _nextId;

        public MemoryEmailOutbox(params EmailOutbox[] seed)
        {
            Messages = seed.ToList();
            _nextId = Messages.Count + 1;
        }

        public Task<EmailOutbox?> GetByIdAsync(int id) => Task.FromResult(Messages.SingleOrDefault(m => m.Id == id));
        public Task<IEnumerable<EmailOutbox>> GetAllAsync() => Task.FromResult<IEnumerable<EmailOutbox>>(Messages);
        public Task AddAsync(EmailOutbox entity) { entity.Id = _nextId++; Messages.Add(entity); return Task.CompletedTask; }
        public void Update(EmailOutbox entity) { }
        public void Delete(EmailOutbox entity) => Messages.Remove(entity);
        public Task SaveChangesAsync() => Task.CompletedTask;
        public Task<List<EmailOutbox>> ClaimPendingBatchAsync(int batchSize) =>
            Task.FromResult(Messages.Where(m => m.Status == "Pending").Take(batchSize).ToList());
    }

    private sealed class FakeEmailSender : IEmailSender
    {
        public Func<string, bool> ShouldFail { get; set; } = _ => false;
        public List<string> SentTo { get; } = new();

        public Task SendAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default)
        {
            if (ShouldFail(toEmail))
                throw new InvalidOperationException("Simulated send failure");

            SentTo.Add(toEmail);
            return Task.CompletedTask;
        }
    }

    private static IConfiguration EmptyConfig() => new ConfigurationBuilder().Build();

    private static EmailOutbox PendingMessage(int id, User recipient) => new()
    {
        Id = id,
        RecipientUserId = recipient.Id,
        RecipientUser = recipient,
        MessageType = "PasswordChanged",
        Status = "Pending",
        NextAttemptAt = DateTime.UtcNow
    };

    [Fact]
    public async Task FailedSendsIncrementAttemptsRespectBackoffAndFailPermanentlyAfterFiveTries()
    {
        var fakeTime = new FakeTimeProvider(DateTimeOffset.UtcNow);
        var now = fakeTime.GetUtcNow().UtcDateTime;
        var user = new User { Id = 1, Username = "amal", Email = "amal@example.com", Role = "User" };
        var message = PendingMessage(1, user);
        var outbox = new MemoryEmailOutbox(message);
        var sender = new FakeEmailSender { ShouldFail = _ => true };
        var service = new EmailOutboxDispatchService(outbox, sender, EmptyConfig(), NullLogger<EmailOutboxDispatchService>.Instance, fakeTime);

        var expectedBackoffMinutes = new[] { 1, 2, 4, 8 };
        for (var attempt = 1; attempt <= 4; attempt++)
        {
            await service.ProcessPendingAsync(CancellationToken.None);

            Assert.Equal("Pending", message.Status);
            Assert.Equal(attempt, message.Attempts);
            Assert.Equal(now.AddMinutes(expectedBackoffMinutes[attempt - 1]), message.NextAttemptAt);
        }

        // Fifth and final attempt: gives up instead of scheduling another retry.
        await service.ProcessPendingAsync(CancellationToken.None);

        Assert.Equal("Failed", message.Status);
        Assert.Equal(5, message.Attempts);
    }

    [Fact]
    public async Task OneFailingMessageDoesNotStopTheRestOfTheBatch()
    {
        var fakeTime = new FakeTimeProvider(DateTimeOffset.UtcNow);
        var userA = new User { Id = 1, Username = "a", Email = "a@example.com", Role = "User" };
        var userB = new User { Id = 2, Username = "b", Email = "b@example.com", Role = "User" };
        var failing = PendingMessage(1, userA);
        var healthy = PendingMessage(2, userB);
        var outbox = new MemoryEmailOutbox(failing, healthy);
        var sender = new FakeEmailSender { ShouldFail = email => email == "a@example.com" };
        var service = new EmailOutboxDispatchService(outbox, sender, EmptyConfig(), NullLogger<EmailOutboxDispatchService>.Instance, fakeTime);

        await service.ProcessPendingAsync(CancellationToken.None);

        Assert.Equal("Pending", failing.Status);
        Assert.Equal(1, failing.Attempts);
        Assert.Equal("Sent", healthy.Status);
        Assert.Contains("b@example.com", sender.SentTo);
    }
}
