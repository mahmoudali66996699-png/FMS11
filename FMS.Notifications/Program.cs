using FMS.Notifications;
using FMS.Notifications.Idempotency;
using FMS.Notifications.Messaging;
using FMS.Notifications.Services.Email;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddOptions<RabbitMqOptions>()
    .Bind(builder.Configuration.GetSection(RabbitMqOptions.SectionName));

builder.Services.AddSingleton<IProcessedMessageStore, SqlProcessedMessageStore>();
builder.Services.AddSingleton<INotificationEmailComposer, NotificationEmailComposer>();

if (builder.Configuration.GetValue<bool>("Email:UseSmtp"))
{
    builder.Services.AddOptions<SmtpOptions>()
        .Bind(builder.Configuration.GetSection("Smtp"))
        .ValidateDataAnnotations()
        .ValidateOnStart();
    builder.Services.AddSingleton<IEmailSender, SmtpEmailSender>();
}
else
{
    builder.Services.AddSingleton<IEmailSender, LoggingEmailSender>();
}

builder.Services.AddHostedService<NotificationConsumerService>();

var host = builder.Build();
host.Run();
