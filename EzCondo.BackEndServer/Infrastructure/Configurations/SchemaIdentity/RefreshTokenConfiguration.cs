using EzCondo.BackEndServer.Data.Entities.SchemaIdentity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EzCondo.BackEndServer.Infrastructure.Configurations.SchemaIdentity;

internal sealed class RefreshTokenConfiguration()
	: EntityConfigurationBase<RefreshToken>("refresh_tokens", "identity")
{
	protected override void ConfigureEntity(EntityTypeBuilder<RefreshToken> b)
	{
		ConfigureUuidPrimaryKey(b);
		ConfigureCreatedAt(b);

		b.Property(x => x.SessionId)
			.IsRequired();

		b.Property(x => x.Scope)
			.HasColumnType("security.role_scope_enum")
			.IsRequired();

		b.Property(x => x.TokenHash)
			.HasMaxLength(128)
			.IsRequired();

		b.Property(x => x.ExpiresAt)
			.HasColumnType("timestamptz")
			.IsRequired();

		b.Property(x => x.LastUsedAt)
			.HasColumnType("timestamptz");

		b.Property(x => x.RevokedAt)
			.HasColumnType("timestamptz");

		b.Property(x => x.RevocationReason)
			.HasMaxLength(100);

		b.HasOne(x => x.User)
			.WithMany()
			.HasForeignKey(x => x.UserId)
			.OnDelete(DeleteBehavior.Cascade);

		b.HasOne(x => x.Tenant)
			.WithMany()
			.HasForeignKey(x => x.TenantId)
			.OnDelete(DeleteBehavior.Restrict);

		b.HasOne(x => x.ReplacedByToken)
			.WithMany()
			.HasForeignKey(x => x.ReplacedByTokenId)
			.OnDelete(DeleteBehavior.NoAction);

		b.HasIndex(x => x.TokenHash)
			.HasDatabaseName("ux_refresh_tokens_token_hash")
			.IsUnique();

		b.HasIndex(x => new { x.UserId, x.RevokedAt, x.ExpiresAt })
			.HasDatabaseName("ix_refresh_tokens_user_active");

		b.HasIndex(x => new { x.SessionId, x.RevokedAt, x.ExpiresAt })
			.HasDatabaseName("ix_refresh_tokens_session_active");

		b.HasIndex(x => new { x.TenantId, x.Scope, x.ExpiresAt })
			.HasDatabaseName("ix_refresh_tokens_scope_expiry");

		b.ToTable(t =>
		{
			t.HasCheckConstraint(
				"ck_refresh_tokens_scope_tenant",
				"(scope = 'platform'::security.role_scope_enum AND tenant_id IS NULL) " +
				"OR (scope = 'tenant'::security.role_scope_enum AND tenant_id IS NOT NULL)");
			t.HasCheckConstraint(
				"ck_refresh_tokens_expiry",
				"expires_at > created_at");
		});
	}
}
