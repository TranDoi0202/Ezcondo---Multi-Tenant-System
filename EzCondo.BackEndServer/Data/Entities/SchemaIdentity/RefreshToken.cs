using EzCondo.BackEndServer.Data.Entities.SchemaPlatform;
using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Data.Entities.SchemaIdentity;

/// <summary>
/// Phiên refresh token. Chỉ lưu hash của token; token thô chỉ tồn tại trong response login/refresh.
/// </summary>
public sealed class RefreshToken
{
	public Guid Id { get; set; }
	/// <summary>
	/// Identifies the device/session. It remains stable when the refresh token rotates.
	/// </summary>
	public Guid SessionId { get; set; }
	public Guid UserId { get; set; }
	public RoleScopeEnum Scope { get; set; }
	public Guid? TenantId { get; set; }
	public string TokenHash { get; set; } = null!;
	public DateTimeOffset CreatedAt { get; set; }
	public DateTimeOffset ExpiresAt { get; set; }
	public DateTimeOffset? LastUsedAt { get; set; }
	public DateTimeOffset? RevokedAt { get; set; }
	public Guid? ReplacedByTokenId { get; set; }
	public string? RevocationReason { get; set; }

	public User User { get; set; } = null!;
	public Tenant? Tenant { get; set; }
	public RefreshToken? ReplacedByToken { get; set; }
}
