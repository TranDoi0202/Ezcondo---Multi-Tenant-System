using EzCondo.BackEndServer.Infrastructure.Invitations.Options;
using Microsoft.Extensions.Options;
using System.Text.Encodings.Web;

namespace EzCondo.BackEndServer.Infrastructure.Email;

public sealed class SmtpInvitationEmailSender(
	SmtpEmailClient emailClient,
	IOptions<InvitationLinkOptions> linkOptions)
	: IInvitationEmailSender
{
	private readonly InvitationLinkOptions _linkOptions = linkOptions.Value;

	public Task SendAsync(
		InvitationEmailMessage email,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(email);

		var message = string.IsNullOrWhiteSpace(email.TemporaryPassword)
			? BuildInvitationMessage(email)
			: BuildCredentialsMessage(email);

		return emailClient.SendAsync(message, cancellationToken);
	}

	private SmtpEmailMessage BuildInvitationMessage(
		InvitationEmailMessage email)
	{
		var roleDisplayName = GetRoleDisplayName(email.RecipientType);
		var requiresMobileApp = RequiresMobileApp(email.RecipientType);
		var acceptUrl = BuildAcceptUrl(email.RawToken);
		var expiresAt = email.TokenExpiresAt.ToOffset(TimeSpan.FromHours(7));
		var expiresAtText = $"{expiresAt:dd/MM/yyyy HH:mm} (UTC+7)";

		var setupText = requiresMobileApp
			? "Hãy tải và cài đặt ứng dụng EzCondo trên điện thoại trước. " +
			  "Sau đó mở liên kết bên dưới bằng thiết bị đã cài ứng dụng " +
			  "để thiết lập mật khẩu."
			: "Mở liên kết bên dưới để thiết lập mật khẩu " +
			  "và chấp nhận lời mời.";

		var name = HtmlEncoder.Default.Encode(email.RecipientName);
		var tenantName = HtmlEncoder.Default.Encode(email.TenantName);
		var role = HtmlEncoder.Default.Encode(roleDisplayName);
		var encodedUrl = HtmlEncoder.Default.Encode(acceptUrl);

		return new SmtpEmailMessage(
			email.RecipientEmail,
			email.RecipientName,
			$"Lời mời {roleDisplayName} - {email.TenantName}",
			string.Join(
				Environment.NewLine,
				$"Xin chào {email.RecipientName},",
				string.Empty,
				$"Bạn được mời trở thành {roleDisplayName} của " +
				$"{email.TenantName} trên EzCondo.",
				string.Empty,
				setupText,
				string.Empty,
				"Liên kết thiết lập mật khẩu:",
				acceptUrl,
				string.Empty,
				"Liên kết thiết lập mật khẩu hết hạn lúc:",
				expiresAtText,
				string.Empty,
				"Nếu bạn không mong đợi email này, hãy bỏ qua."),
			string.Join(
				Environment.NewLine,
				"<!DOCTYPE html>",
				"<html lang=\"vi\"><body>",
				$"<p>Xin chào {name},</p>",
				$"<p>Bạn được mời trở thành <strong>{role}</strong> " +
				$"của <strong>{tenantName}</strong> trên EzCondo.</p>",
				$"<p>{HtmlEncoder.Default.Encode(setupText)}</p>",
				$"<p><a href=\"{encodedUrl}\">" +
				"Thiết lập mật khẩu và chấp nhận lời mời</a></p>",
				$"<p>Liên kết hết hạn lúc: {expiresAtText}</p>",
				"<p>Nếu bạn không mong đợi email này, hãy bỏ qua.</p>",
				"</body></html>"));
	}

	private static SmtpEmailMessage BuildCredentialsMessage(
		InvitationEmailMessage email)
	{
		var roleDisplayName = GetRoleDisplayName(email.RecipientType);
		var name = HtmlEncoder.Default.Encode(email.RecipientName);
		var tenantName = HtmlEncoder.Default.Encode(email.TenantName);
		var recipientEmail = HtmlEncoder.Default.Encode(email.RecipientEmail);
		var temporaryPassword = HtmlEncoder.Default.Encode(email.TemporaryPassword!);

		return new SmtpEmailMessage(
			email.RecipientEmail,
			email.RecipientName,
			$"Thông tin đăng nhập {roleDisplayName} - {email.TenantName}",
			string.Join(
				Environment.NewLine,
				$"Xin chào {email.RecipientName},",
				string.Empty,
				$"Bạn đã được tạo tài khoản {roleDisplayName} của " +
				$"chung cư {email.TenantName}.",
				string.Empty,
				$"Email đăng nhập: {email.RecipientEmail}",
				$"Mật khẩu tạm: {email.TemporaryPassword}",
				string.Empty,
				"Vui lòng đăng nhập và đổi mật khẩu ngay sau lần truy cập đầu tiên."),
			$"<html lang=\"vi\"><body>" +
			$"<p>Xin chào {name},</p>" +
			$"<p>Bạn đã được tạo tài khoản {roleDisplayName} của " +
			$"chung cư <strong>{tenantName}</strong>.</p>" +
			$"<p>Email đăng nhập: <strong>{recipientEmail}</strong></p>" +
			$"<p>Mật khẩu tạm: <strong>{temporaryPassword}</strong></p>" +
			"<p>Vui lòng đăng nhập và đổi mật khẩu ngay sau lần truy cập đầu tiên.</p>" +
			"</body></html>");
	}

	private string BuildAcceptUrl(string rawToken)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(rawToken);

		var baseUrl = _linkOptions.PortalBaseUrl.TrimEnd('/');
		var path = _linkOptions.AcceptPath.StartsWith('/')
			? _linkOptions.AcceptPath
			: $"/{_linkOptions.AcceptPath}";

		return $"{baseUrl}{path}#token=" + Uri.EscapeDataString(rawToken);
	}

	private static string GetRoleDisplayName(
		InvitationRecipientType recipientType)
	{
		return recipientType switch
		{
			InvitationRecipientType.TenantAdmin => "Chủ chung cư",
			InvitationRecipientType.Manager => "Quản lý",
			InvitationRecipientType.Staff => "Nhân viên",
			InvitationRecipientType.Resident => "Cư dân",
			_ => throw new ArgumentOutOfRangeException(
				nameof(recipientType), recipientType,
				"Loại người nhận invitation không được hỗ trợ.")
		};
	}

	private static bool RequiresMobileApp(
		InvitationRecipientType recipientType)
	{
		return recipientType is
			InvitationRecipientType.Staff or
			InvitationRecipientType.Resident;
	}
}
