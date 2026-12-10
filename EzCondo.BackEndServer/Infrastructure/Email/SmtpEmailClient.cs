using EzCondo.BackEndServer.Infrastructure.Email.Options;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace EzCondo.BackEndServer.Infrastructure.Email;

public sealed class SmtpEmailClient(
	IOptions<SmtpOptions> options)
{
	private readonly SmtpOptions _options = options.Value;

	public async Task SendAsync(
		SmtpEmailMessage message,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(message);

		var mimeMessage = new MimeMessage();
		mimeMessage.From.Add(
			new MailboxAddress(_options.FromName, _options.FromAddress));
		mimeMessage.To.Add(
			new MailboxAddress(message.RecipientName, message.RecipientEmail));
		mimeMessage.Subject = message.Subject;
		mimeMessage.Body = new BodyBuilder
		{
			TextBody = message.TextContent,
			HtmlBody = message.HtmlContent
		}.ToMessageBody();

		using var smtpClient = new SmtpClient();
		//using var smtpClient = new SmtpClient(new ProtocolLogger("smtp.log"));
		var secureSocketOptions = _options.UseStartTls
			? SecureSocketOptions.StartTls
			: SecureSocketOptions.Auto;

		await smtpClient.ConnectAsync(
			_options.Host,
			_options.Port,
			secureSocketOptions,
			cancellationToken);

		await smtpClient.AuthenticateAsync(
			_options.Username,
			_options.AppPassword,
			cancellationToken);

		await smtpClient.SendAsync(
			mimeMessage,
			cancellationToken);

		await smtpClient.DisconnectAsync(
			true,
			cancellationToken);
	}
}
