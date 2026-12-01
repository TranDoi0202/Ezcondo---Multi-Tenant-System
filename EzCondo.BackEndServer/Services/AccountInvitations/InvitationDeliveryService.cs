using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Entities.SchemaTenant;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Email;

namespace EzCondo.BackEndServer.Services.AccountInvitations
{
	public class InvitationDeliveryService(
		ApplicationDbContext dbcontext,
		IInvitationEmailSender emailSender,
		TimeProvider timeProvider,
		ILogger<InvitationDeliveryService> logger)
		: IInvitationDeliveryService
	{
		public async Task DeliverAsync(
			Invitation invitation, 
			InvitationEmailMessage message, 
			CancellationToken cancellationToken = default)
		{
			invitation.EmailSendAttemptCount++;
			invitation.LastEmailAttemptAt = timeProvider.GetUtcNow();

			try
			{
				await emailSender.SendAsync(
					message,
					cancellationToken);

				invitation.Status = InvitationStatusEnum.Sent;
				invitation.EmailSentAt = timeProvider.GetUtcNow();
				invitation.LastEmailErrorCode = null;
			}
			catch(OperationCanceledException)
				when (cancellationToken.IsCancellationRequested)
			{
				invitation.Status = InvitationStatusEnum.PendingDelivery;
				invitation.LastEmailErrorCode = "request_cancelled";

				await dbcontext.SaveChangesAsync(CancellationToken.None);

				throw;
			}
			catch(Exception exception)
			{
				invitation.Status = InvitationStatusEnum.PendingDelivery;
				invitation.LastEmailErrorCode =
					exception.GetType().Name[..Math.Min(
						exception.GetType().Name.Length,
						100)];

				logger.LogError(
					exception,
					"Không thể gửi lời mời {InvitationId}.",
					invitation.Id);
			}

			await dbcontext.SaveChangesAsync(CancellationToken.None);
		}
	}
}
