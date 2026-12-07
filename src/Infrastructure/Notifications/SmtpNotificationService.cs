using Application.Common.Interfaces.Notifications;
using Application.Notifications;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using MimeKit.Text;

namespace Infrastructure.Notifications;

public class SmtpNotificationService(
    IOptions<SmtpOptions> options,
    ILogger<SmtpNotificationService> logger) : INotificationService
{
    public async Task SendPetCreatedAsync(
        PetCreatedNotification notification,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(notification.OwnerEmail))
        {
            logger.LogInformation(
                "Skipping pet-created notification for pet {PetId}: owner has no email.",
                notification.PetId);
            return;
        }

        var settings = options.Value;

        if (string.IsNullOrWhiteSpace(settings.Host) ||
            string.IsNullOrWhiteSpace(settings.Username) ||
            string.IsNullOrWhiteSpace(settings.Password) ||
            string.IsNullOrWhiteSpace(settings.FromAddress))
        {
            throw new InvalidOperationException(
                "SMTP is not configured. Set the Smtp configuration section.");
        }

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(
            settings.FromName,
            settings.FromAddress));
        message.To.Add(MailboxAddress.Parse(notification.OwnerEmail));
        message.Subject = "Pet created";

        message.Body = new TextPart(TextFormat.Plain)
        {
            Text =
                $"""
                A new pet has been registered.

                Pet: {notification.PetTitle} ({notification.PetName})
                Owner: {notification.OwnerFullName}
                Created at: {notification.CreatedAt:O}
                """
        };

        using var client = new SmtpClient();

        await client.ConnectAsync(
            settings.Host,
            settings.Port,
            settings.UseStartTls
                ? SecureSocketOptions.StartTls
                : SecureSocketOptions.Auto,
            cancellationToken);

        await client.AuthenticateAsync(
            settings.Username,
            settings.Password,
            cancellationToken);

        await client.SendAsync(message, cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
    }
}
