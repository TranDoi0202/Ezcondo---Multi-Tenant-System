namespace EzCondo.BackEndServer.Data.Entities.SchemaIdentity;

/// <summary>
/// One-time capability used only to complete the first password change.
/// It is not an access token and cannot authorize tenant business APIs.
/// </summary>
public sealed class PasswordChangeChallenge
{
	public Guid Id { get; set; }
	public Guid UserId { get; set; }
	public Guid TenantId { get; set; }
	public string TokenHash { get; set; } = string.Empty;
	public DateTimeOffset CreatedAt { get; set; }
	public DateTimeOffset ExpiresAt { get; set; }
	public DateTimeOffset? UsedAt { get; set; }

	public User User { get; set; } = null!;
	public EzCondo.BackEndServer.Data.Entities.SchemaPlatform.Tenant Tenant { get; set; } = null!;
}
