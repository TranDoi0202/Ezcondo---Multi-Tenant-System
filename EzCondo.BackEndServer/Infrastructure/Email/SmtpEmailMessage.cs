namespace EzCondo.BackEndServer.Infrastructure.Email;

public sealed record SmtpEmailMessage(
	string RecipientEmail,
	string RecipientName,
	string Subject,
	string TextContent,
	string HtmlContent);
