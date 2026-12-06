using FMS.Notifications;
using FMS.Notifications.Idempotency;
using FMS.Notifications.Messaging;
using FMS.Notifications.Services.Email;

var builder = WebApplication.CreateBuilder(args);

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

var app = builder.Build();

// Used by the Gateway (and ops) to confirm this service is up; no dependency checks,
// just proof the process is alive and listening.
app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));

app.Run();
