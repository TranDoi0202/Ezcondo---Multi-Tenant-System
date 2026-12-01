using EzCondo.BackEndServer.Data.Entities.SchemaIdentity;
using EzCondo.BackEndServer.Data.Entities.SchemaSecurity;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Data.Entities.SchemaPlatform;

namespace EzCondo.BackEndServer.Data.Entities.SchemaTenant
{
	public class Invitation : ISoftDeletableEntity
	{
		public Guid Id { get; set; }
		public string Email { get; set; } = null!;
		public string TokenHash { get; set; } = null!;
		public DateTimeOffset? AcceptedAt { get; set; }
		public DateTimeOffset ExpiresAt { get; set; }
		public DateTimeOffset? RevokedAt { get; set; }
		public Guid CreatedBy { get; set; }
		public Guid RoleId { get; set; }
		public Guid TenantId { get; set; }
		public Guid? TargetUserId { get; set; }
		public InvitationStatusEnum Status { get; set; } = InvitationStatusEnum.PendingDelivery;
		public DateTimeOffset? EmailSentAt { get; set; }
		public DateTimeOffset? LastEmailAttemptAt { get; set; }
		public int EmailSendAttemptCount { get; set; }
		public string? LastEmailErrorCode { get; set; }

		public DateTimeOffset CreatedAt { get; set; }
		public bool IsDeleted { get; set; }
		public DateTimeOffset? DeletedAt { get; set; }

		public Guid? ApartmentId { get; set; }
		public Apartment? Apartment { get; set; }
		public Guid? ContractId { get; set; }
		public Contract? Contract { get; set; }
		public Tenant Tenant { get; set; } = null!;
		public Role Role { get; set; } = null!;
		public User User { get; set; } = null!;
		public User? TargetUser { get; set; }
	}
}
