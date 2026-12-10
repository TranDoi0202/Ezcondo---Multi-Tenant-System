using EzCondo.BackEndServer.Data.Entities.SchemaIdentity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EzCondo.BackEndServer.Infrastructure.Configurations.SchemaIdentity;

internal sealed class PasswordChangeChallengeConfiguration()
	: EntityConfigurationBase<PasswordChangeChallenge>("password_change_challenges", "identity")
{
	protected override void ConfigureEntity(EntityTypeBuilder<PasswordChangeChallenge> b)
	{
		ConfigureUuidPrimaryKey(b);

		b.Property(x => x.TokenHash)
			.HasMaxLength(128)
			.IsRequired();

		b.Property(x => x.CreatedAt)
			.HasColumnType("timestamptz")
			.HasDefaultValueSql("now()")
			.IsRequired();

		b.Property(x => x.ExpiresAt)
			.HasColumnType("timestamptz")
			.IsRequired();

		b.Property(x => x.UsedAt)
			.HasColumnType("timestamptz");

		b.HasOne(x => x.User)
			.WithMany()
			.HasForeignKey(x => x.UserId)
			.OnDelete(Microsoft.EntityFrameworkCore.DeleteBehavior.Cascade);

		b.HasOne(x => x.Tenant)
			.WithMany()
			.HasForeignKey(x => x.TenantId)
			.OnDelete(Microsoft.EntityFrameworkCore.DeleteBehavior.Restrict);

		b.HasIndex(x => x.TokenHash)
			.HasDatabaseName("ux_password_change_challenges_token_hash")
			.IsUnique();

		b.HasIndex(x => new { x.UserId, x.UsedAt, x.ExpiresAt })
			.HasDatabaseName("ix_password_change_challenges_active");

		b.ToTable(t => t.HasCheckConstraint(
			"ck_password_change_challenges_expiry",
			"expires_at > created_at"));
	}
}
