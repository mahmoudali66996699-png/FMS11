using FMS.Common.Messaging;

namespace FMS.Notifications.Services.Email;

public interface INotificationEmailComposer
{
    (string ToEmail, string Subject, string Body) Compose(INotificationMessage message);
}
