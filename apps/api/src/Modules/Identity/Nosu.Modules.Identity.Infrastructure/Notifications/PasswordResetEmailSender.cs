using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nosu.Modules.Identity.Application.Abstractions;

namespace Nosu.Modules.Identity.Infrastructure.Notifications;

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    public string? ResendApiKey { get; set; }

    public string FromAddress { get; set; } = "Nōsu <no-reply@nosu.app>";

    public string ResendBaseUrl { get; set; } = "https://api.resend.com";

    public string FrontendBaseUrl { get; set; } = "http://localhost:8081";

    public string? DevOutboxDirectory { get; set; }
}

internal sealed partial class ResendPasswordResetEmailSender(
    IHttpClientFactory httpClientFactory,
    IOptions<EmailOptions> options,
    TimeProvider timeProvider,
    ILogger<ResendPasswordResetEmailSender> logger)
    : IPasswordResetEmailSender
{
    internal const string HttpClientName = "NosuResendEmail";

    private static readonly JsonSerializerOptions _devOutboxJsonOptions = new()
    {
        WriteIndented = true,
    };

    public async Task SendPasswordResetAsync(
        string recipientEmail,
        string displayName,
        string rawResetToken,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        var baseUrl = string.IsNullOrWhiteSpace(settings.FrontendBaseUrl)
            ? "http://localhost:8081"
            : settings.FrontendBaseUrl.TrimEnd('/');

        var resetUrl = $"{baseUrl}/reset-password?token={Uri.EscapeDataString(rawResetToken)}";

        if (string.IsNullOrWhiteSpace(settings.ResendApiKey))
        {
            await HandleLocalFallbackAsync(
                settings.DevOutboxDirectory,
                recipientEmail,
                displayName,
                resetUrl,
                expiresAt,
                cancellationToken);
            return;
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "/emails");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.ResendApiKey);

        var safeDisplayName = WebUtility.HtmlEncode(displayName);
        var expiresAtText = expiresAt.UtcDateTime.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture);

        request.Content = JsonContent.Create(new
        {
            from = settings.FromAddress,
            to = new[] { recipientEmail },
            subject = "Redefinição de senha — Nōsu",
            html =
                $"<p>Olá, {safeDisplayName}.</p>" +
                "<p>Recebemos uma solicitação para redefinir a senha da sua conta no Nōsu.</p>" +
                $"<p><a href=\"{WebUtility.HtmlEncode(resetUrl)}\">Clique aqui para definir uma nova senha</a></p>" +
                $"<p>Este link é de uso único e expira em 1 hora ({expiresAtText}).</p>" +
                "<p>Se você não solicitou esta alteração, ignore este e-mail com segurança.</p>",
            text =
                $"Olá, {displayName}.\n\n" +
                "Recebemos uma solicitação para redefinir a senha da sua conta no Nōsu.\n" +
                $"Acesse o link abaixo para definir uma nova senha (uso único, expira em {expiresAtText}):\n" +
                $"{resetUrl}\n\n" +
                "Se você não solicitou esta alteração, ignore este e-mail com segurança.",
        });

        var client = httpClientFactory.CreateClient(HttpClientName);
        using var response = await client.SendAsync(request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            LogResendDeliveryFailed((int)response.StatusCode);
            return;
        }

        LogPasswordResetEmailDispatched();
    }

    private async Task HandleLocalFallbackAsync(
        string? devOutboxDirectory,
        string recipientEmail,
        string displayName,
        string resetUrl,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(devOutboxDirectory))
        {
            Directory.CreateDirectory(devOutboxDirectory);
            var fileName = $"password-reset-{timeProvider.GetUtcNow():yyyyMMddHHmmssfff}-{Guid.NewGuid():N}.json";
            var path = Path.Combine(devOutboxDirectory, fileName);
            var payload = JsonSerializer.Serialize(
                new
                {
                    recipientEmail,
                    displayName,
                    resetUrl,
                    expiresAtUtc = expiresAt.UtcDateTime,
                },
                _devOutboxJsonOptions);

            await File.WriteAllTextAsync(path, payload, cancellationToken);
            LogPasswordResetEmailSavedToDevOutbox();
            return;
        }

        LogResendApiKeyNotConfigured();
    }

    [LoggerMessage(
        EventId = 3101,
        Level = LogLevel.Information,
        Message = "Password reset email dispatched via Resend.")]
    private partial void LogPasswordResetEmailDispatched();

    [LoggerMessage(
        EventId = 3102,
        Level = LogLevel.Warning,
        Message = "Password reset email dispatch via Resend failed with HTTP status {StatusCode}.")]
    private partial void LogResendDeliveryFailed(int statusCode);

    [LoggerMessage(
        EventId = 3103,
        Level = LogLevel.Information,
        Message = "Resend API key is not configured; password reset email dispatch skipped in non-production mode.")]
    private partial void LogResendApiKeyNotConfigured();

    [LoggerMessage(
        EventId = 3104,
        Level = LogLevel.Information,
        Message = "Password reset email payload written to local development outbox directory.")]
    private partial void LogPasswordResetEmailSavedToDevOutbox();
}
