using EzCondo.BackEndServer.Data.Entities.SchemaIdentity;
using EzCondo.BackEndServer.Data.Entities.SchemaNotification;
using EzCondo.BackEndServer.Data.Entities.SchemaPlatform;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EzCondo.BackEndServer.Infrastructure.Configurations.SchemaNotification;

internal sealed class NotificationConfiguration
	: IEntityTypeConfiguration<Notification>
{
	public void Configure(
		EntityTypeBuilder<Notification> builder)
	{
		builder.ToTable("notifications", "notification");

		builder.HasKey(x => x.Id);

		builder.Property(x => x.Id)
			.HasColumnName("id");

		builder.Property(x => x.TenantId)
			.HasColumnName("tenant_id");

		builder.Property(x => x.RecipientUserId)
			.HasColumnName("recipient_user_id");

		builder.Property(x => x.ActorUserId)
			.HasColumnName("actor_user_id");

		builder.Property(x => x.Scope)
			.HasColumnName("scope")
			.HasMaxLength(20)
			.IsRequired();

		builder.Property(x => x.Type)
			.HasColumnName("type")
			.HasMaxLength(120)
			.IsRequired();

		builder.Property(x => x.Title)
			.HasColumnName("title")
			.HasMaxLength(200)
			.IsRequired();

		builder.Property(x => x.Body)
			.HasColumnName("body")
			.HasColumnType("text")
			.IsRequired();

		builder.Property(x => x.PayloadJson)
			.HasColumnName("payload_json")
			.HasColumnType("jsonb");

		builder.Property(x => x.ReferenceType)
			.HasColumnName("reference_type")
			.HasMaxLength(80);

		builder.Property(x => x.IdempotencyKey)
			.HasColumnName("idempotency_key")
			.HasMaxLength(250);

		builder.Property(x => x.ReferenceId)
			.HasColumnName("reference_id");

		builder.Property(x => x.CreatedAt)
			.HasColumnName("created_at")
			.HasColumnType("timestamptz")
			.IsRequired();

		builder.Property(x => x.ReadAt)
			.HasColumnName("read_at")
			.HasColumnType("timestamptz");

		builder.HasOne(x => x.RecipientUser)
			.WithMany()
			.HasForeignKey(x => x.RecipientUserId)
			.OnDelete(DeleteBehavior.Restrict);

		builder.HasOne<User>()
			.WithMany()
			.HasForeignKey(x => x.ActorUserId)
			.OnDelete(DeleteBehavior.NoAction);

		builder.HasOne<Tenant>()
			.WithMany()
			.HasForeignKey(x => x.TenantId)
			.OnDelete(DeleteBehavior.Restrict);

		builder.HasIndex(x => new
		{
			x.RecipientUserId,
			x.ReadAt,
			x.CreatedAt
		})
		.HasDatabaseName("ix_notifications_recipient_read_created");

		builder.HasIndex(x => new
		{
			x.TenantId,
			x.RecipientUserId,
			x.IdempotencyKey,
			x.Type
		})
		.IsUnique()
		.HasDatabaseName("ux_notifications_tenant_idempotency")
		.HasFilter("tenant_id IS NOT NULL AND idempotency_key IS NOT NULL");

		builder.HasIndex(x => new
		{
			x.RecipientUserId,
			x.IdempotencyKey,
			x.Type
		})
		.IsUnique()
		.HasDatabaseName("ux_notifications_platform_idempotency")
		.HasFilter("tenant_id IS NULL AND idempotency_key IS NOT NULL");

		builder.ToTable(table =>
		{
			table.HasCheckConstraint(
				"ck_notifications_scope_tenant",
				"(scope = 'tenant' AND tenant_id IS NOT NULL) " +
				"OR " +
				"(scope = 'platform' AND tenant_id IS NULL)");
		});
	}
}
