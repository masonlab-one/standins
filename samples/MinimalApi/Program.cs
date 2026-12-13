using MasonLab.StandIns;

var builder = WebApplication.CreateBuilder(args);

// The branch that picks a fallback records it. Run with ASPNETCORE_ENVIRONMENT=Production to see start-up refuse it.
if (string.IsNullOrEmpty(builder.Configuration["Smtp:Host"]))
{
    builder.Services.AddSingleton<IEmailSender, LogOnlyEmailSender>();
    builder.AddStandIn(
        "email.log-only",
        "No SMTP host is configured, so email is only logged and never sent. Set Smtp:Host.",
        optOutKey: "Email:AllowStandIn");
}
else
{
    builder.Services.AddSingleton<IEmailSender, SmtpEmailSender>();
}

builder.Services.AddHealthChecks().AddStandIns();

var app = builder.Build();

app.MapHealthChecks("/health");
app.MapGet("/stand-ins", (IStandIns standIns) => standIns.All);
app.MapPost("/email", (IEmailSender sender) => sender.Send("someone@example.com", "Hello"));

app.Run();

internal interface IEmailSender
{
    string Send(string to, string subject);
}

internal sealed class LogOnlyEmailSender(ILogger<LogOnlyEmailSender> logger) : IEmailSender
{
    public string Send(string to, string subject)
    {
        logger.LogInformation("Email to {To} not sent: {Subject}", to, subject);
        return "logged";
    }
}

internal sealed class SmtpEmailSender : IEmailSender
{
    public string Send(string to, string subject) => "sent";
}
