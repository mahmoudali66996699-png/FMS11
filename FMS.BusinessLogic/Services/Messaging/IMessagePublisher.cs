using FMS.Common.Messaging;

namespace FMS.BusinessLogic.Services.Messaging;

public interface IMessagePublisher
{
    Task PublishAsync<TMessage>(TMessage message, CancellationToken cancellationToken = default)
        where TMessage : INotificationMessage;
}
