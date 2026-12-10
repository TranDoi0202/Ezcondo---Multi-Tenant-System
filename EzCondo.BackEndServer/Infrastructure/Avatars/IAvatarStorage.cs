namespace EzCondo.BackEndServer.Infrastructure.Avatars;

public interface IAvatarStorage
{
	Task SaveAsync(
		Guid tenantId,
		Guid userId,
		Stream content,
		CancellationToken cancellationToken = default);

	Task<StoredAvatarContent?> OpenReadAsync(
		Guid tenantId,
		Guid userId,
		CancellationToken cancellationToken = default);

	Task DeleteAsync(
		Guid tenantId,
		Guid userId,
		CancellationToken cancellationToken = default);
}

public sealed record StoredAvatarContent(
	Stream Stream,
	long Length,
	string ContentType);
