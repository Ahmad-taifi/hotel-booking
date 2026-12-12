using System.Text.Json;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using Serilog;

namespace Hotel.Core.Services;

public static class EmailService
{
    private sealed class SmtpSettings
    {
        public string? Host { get; set; }
        public int Port { get; set; }
        public string? User { get; set; }
        public string? Password { get; set; }
        public string? From { get; set; }
    }

    public static async Task SendAsync(
        string to,
        string subject,
        string body,
        byte[]? attachment = null,
        string? attachmentName = null)
    {
        var settings = LoadSettings();
        var fromAddress = string.IsNullOrWhiteSpace(settings.From)
            ? "noreply@atlashotel.local"
            : settings.From.Trim();

        var message = new MimeMessage();
        message.From.Add(MailboxAddress.Parse(fromAddress));
        message.To.Add(MailboxAddress.Parse(to));
        message.Subject = subject;

        var builder = new BodyBuilder { TextBody = body };
        if (attachment != null && attachment.Length > 0)
        {
            builder.Attachments.Add(attachmentName ?? "attachment.pdf", attachment);
        }
        message.Body = builder.ToMessageBody();

        if (!string.IsNullOrWhiteSpace(settings.Host) && settings.Port > 0)
        {
            try
            {
                using var client = new SmtpClient();
                await client.ConnectAsync(settings.Host, settings.Port, SecureSocketOptions.Auto);

                if (!string.IsNullOrWhiteSpace(settings.User))
                {
                    await client.AuthenticateAsync(settings.User, settings.Password ?? "");
                }

                await client.SendAsync(message);
                await client.DisconnectAsync(true);

                Log.Information("Email sent via SMTP to {To} (Subject: {Subject})", to, subject);
                return;
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "SMTP send failed for {To}; saving email to outbox instead", to);
            }
        }
        else
        {
            Log.Information("SMTP is not configured; saving email for {To} to outbox", to);
        }

        await SaveToOutboxAsync(message, to, subject);
    }

    private static async Task SaveToOutboxAsync(MimeMessage message, string to, string subject)
    {
        try
        {
            var outboxDir = Path.Combine(AppContext.BaseDirectory, "outbox");
            Directory.CreateDirectory(outboxDir);

            var fileName = $"{DateTime.Now:yyyyMMdd_HHmmss_fff}_{Guid.NewGuid():N}.eml";
            var filePath = Path.Combine(outboxDir, fileName);

            await message.WriteToAsync(filePath);
            Log.Information("Saved email to outbox: {FilePath} (To: {To}, Subject: {Subject})", filePath, to, subject);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to write email to outbox for {To}", to);
        }
    }

    private static SmtpSettings LoadSettings()
    {
        var settings = new SmtpSettings();

        string[] candidatePaths =
        [
            Path.Combine(AppContext.BaseDirectory, "smtp.json"),
            Path.Combine(Directory.GetCurrentDirectory(), "smtp.json")
        ];

        var jsonPath = candidatePaths.FirstOrDefault(File.Exists);
        if (jsonPath != null)
        {
            try
            {
                var json = File.ReadAllText(jsonPath);
                var parsed = JsonSerializer.Deserialize<SmtpSettings>(
                    json,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (parsed != null)
                {
                    settings = parsed;
                }
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "Failed to read SMTP settings from {Path}", jsonPath);
            }
        }

        settings.Host = EnvOrExisting("SMTP_HOST", settings.Host);
        if (int.TryParse(Environment.GetEnvironmentVariable("SMTP_PORT"), out int envPort) && envPort > 0)
        {
            settings.Port = envPort;
        }
        settings.User = EnvOrExisting("SMTP_USER", settings.User);
        settings.Password = EnvOrExisting("SMTP_PASSWORD", settings.Password);
        settings.From = EnvOrExisting("SMTP_FROM", settings.From);

        return settings;
    }

    private static string? EnvOrExisting(string envName, string? existing)
    {
        var value = Environment.GetEnvironmentVariable(envName);
        return string.IsNullOrWhiteSpace(value) ? existing : value;
    }
}
