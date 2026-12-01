using System.Text.Json;
using EzCondo.BackEndServer.Data.Entities.SchemaIdentity;

namespace EzCondo.BackEndServer.Data.Entities.SchemaNotification;

public sealed class Notification
{
	public Guid Id { get; set; }

	public Guid? TenantId { get; set; }

	public Guid RecipientUserId { get; set; }

	public Guid? ActorUserId { get; set; }

	public string Scope { get; set; } =
		NotificationScope.Tenant;

	public string Type { get; set; } = null!;

	public string Title { get; set; } = null!;

	public string Body { get; set; } = null!;

	public JsonDocument? PayloadJson { get; set; }

	public string? ReferenceType { get; set; }

	public Guid? ReferenceId { get; set; }

	public string? IdempotencyKey { get; set; }

	public DateTimeOffset CreatedAt { get; set; }

	public DateTimeOffset? ReadAt { get; set; }

	public User RecipientUser { get; set; } = null!;
}

public static class NotificationScope
{
	public const string Tenant = "tenant";
	public const string Platform = "platform";
}