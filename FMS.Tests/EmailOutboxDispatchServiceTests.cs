using FMS.BusinessLogic.Services.Email;
using FMS.BusinessLogic.Services.Messaging;
using FMS.Common.Messaging;
using FMS.DataAccess.Models;
using FMS.DataAccess.Repositories.EmailOutbox;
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

    private sealed class FakeMessagePublisher : IMessagePublisher
    {
        public Func<INotificationMessage, bool> ShouldFail { get; set; } = _ => false;
        public List<INotificationMessage> Published { get; } = new();

        public Task PublishAsync<TMessage>(TMessage message, CancellationToken cancellationToken = default)
            where TMessage : INotificationMessage
        {
            if (ShouldFail(message))
                throw new InvalidOperationException("Simulated publish failure");

            Published.Add(message);
            return Task.CompletedTask;
        }
    }

    private static EmailOutbox PendingMessage(int id, User recipient) => new()
    {
        Id = id,
        RecipientUserId = recipient.Id,
        RecipientUser = recipient,
        MessageType = "PasswordChanged",
        Status = "Pending",
        NextAttemptAt = DateTime.UtcNow
    };

    private static string EmailOf(INotificationMessage message) => message switch
    {
        PasswordChanged m => m.RecipientEmail,
        PasswordResetRequested m => m.RecipientEmail,
        EmailVerificationRequested m => m.RecipientEmail,
        _ => throw new InvalidOperationException("Unexpected message type")
    };

    [Fact]
    public async Task FailedPublishesIncrementAttemptsRespectBackoffAndFailPermanentlyAfterFiveTries()
    {
        var fakeTime = new FakeTimeProvider(DateTimeOffset.UtcNow);
        var now = fakeTime.GetUtcNow().UtcDateTime;
        var user = new User { Id = 1, Username = "amal", Email = "amal@example.com", Role = "User" };
        var message = PendingMessage(1, user);
        var outbox = new MemoryEmailOutbox(message);
        var publisher = new FakeMessagePublisher { ShouldFail = _ => true };
        var service = new EmailOutboxDispatchService(outbox, publisher, NullLogger<EmailOutboxDispatchService>.Instance, fakeTime);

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
    public async Task VerificationMessageCarriesTheTokenAndIsMarkedPublishedWithThePayloadCleared()
    {
        var fakeTime = new FakeTimeProvider(DateTimeOffset.UtcNow);
        var user = new User { Id = 1, Username = "amal", Email = "amal@example.com", Role = "User" };
        var message = PendingMessage(1, user);
        message.MessageType = "EmailVerification";
        message.Payload = "{\"token\":\"abc-123\",\"username\":\"amal\"}";
        var outbox = new MemoryEmailOutbox(message);
        var publisher = new FakeMessagePublisher();
        var service = new EmailOutboxDispatchService(outbox, publisher, NullLogger<EmailOutboxDispatchService>.Instance, fakeTime);

        await service.ProcessPendingAsync(CancellationToken.None);

        var published = Assert.IsType<EmailVerificationRequested>(Assert.Single(publisher.Published));
        Assert.Equal("amal@example.com", published.RecipientEmail);
        Assert.Equal("amal", published.Username);
        Assert.Equal("abc-123", published.Token);
        Assert.NotEqual(Guid.Empty, published.MessageId);
        Assert.Equal("Published", message.Status);
        Assert.Null(message.Payload);
    }

    [Fact]
    public async Task PasswordResetMessageCarriesTheTokenAndUsername()
    {
        var fakeTime = new FakeTimeProvider(DateTimeOffset.UtcNow);
        var user = new User { Id = 1, Username = "amal", Email = "amal@example.com", Role = "User" };
        var message = PendingMessage(1, user);
        message.MessageType = "PasswordReset";
        message.Payload = "{\"token\":\"reset-xyz\",\"username\":\"amal\"}";
        var outbox = new MemoryEmailOutbox(message);
        var publisher = new FakeMessagePublisher();
        var service = new EmailOutboxDispatchService(outbox, publisher, NullLogger<EmailOutboxDispatchService>.Instance, fakeTime);

        await service.ProcessPendingAsync(CancellationToken.None);

        var published = Assert.IsType<PasswordResetRequested>(Assert.Single(publisher.Published));
        Assert.Equal("reset-xyz", published.Token);
        Assert.Equal("amal", published.Username);
        Assert.Equal("Published", message.Status);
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
        var publisher = new FakeMessagePublisher { ShouldFail = m => EmailOf(m) == "a@example.com" };
        var service = new EmailOutboxDispatchService(outbox, publisher, NullLogger<EmailOutboxDispatchService>.Instance, fakeTime);

        await service.ProcessPendingAsync(CancellationToken.None);

        Assert.Equal("Pending", failing.Status);
        Assert.Equal(1, failing.Attempts);
        Assert.Equal("Published", healthy.Status);
        Assert.Contains(publisher.Published, m => EmailOf(m) == "b@example.com");
    }
}
