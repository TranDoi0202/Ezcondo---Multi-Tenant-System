using Microsoft.Extensions.Options;

namespace EzCondo.BackEndServer.Infrastructure.Avatars;

public sealed class LocalAvatarStorage(
	IHostEnvironment environment,
	IOptions<AvatarStorageOptions> options)
	: IAvatarStorage
{
	private const string FileExtension = ".webp";
	private readonly string rootPath = Path.GetFullPath(
		Path.Combine(environment.ContentRootPath, options.Value.RootPath));

	public async Task SaveAsync(
		Guid tenantId,
		Guid userId,
		Stream content,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(content);

		var targetPath = ResolvePath(tenantId, userId);
		Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);
		var temporaryPath = $"{targetPath}.{Guid.NewGuid():N}.tmp";

		try
		{
			await using (var output = new FileStream(
				temporaryPath,
				FileMode.CreateNew,
				FileAccess.Write,
				FileShare.None,
				bufferSize: 81920,
				options: FileOptions.Asynchronous | FileOptions.SequentialScan))
			{
				await content.CopyToAsync(output, cancellationToken);
				await output.FlushAsync(cancellationToken);
			}

			File.Move(temporaryPath, targetPath, overwrite: true);
		}
		catch
		{
			if (File.Exists(temporaryPath))
			{
				File.Delete(temporaryPath);
			}

			throw;
		}
	}

	public Task<StoredAvatarContent?> OpenReadAsync(
		Guid tenantId,
		Guid userId,
		CancellationToken cancellationToken = default)
	{
		cancellationToken.ThrowIfCancellationRequested();
		var path = ResolvePath(tenantId, userId);

		if (!File.Exists(path))
		{
			return Task.FromResult<StoredAvatarContent?>(null);
		}

		try
		{
			var stream = new FileStream(
				path,
				FileMode.Open,
				FileAccess.Read,
				FileShare.Read,
				bufferSize: 81920,
				options: FileOptions.Asynchronous | FileOptions.SequentialScan);

			return Task.FromResult<StoredAvatarContent?>(
				new StoredAvatarContent(
					stream,
					new FileInfo(path).Length,
					"image/webp"));
		}
		catch (FileNotFoundException)
		{
			return Task.FromResult<StoredAvatarContent?>(null);
		}
	}

	public Task DeleteAsync(
		Guid tenantId,
		Guid userId,
		CancellationToken cancellationToken = default)
	{
		cancellationToken.ThrowIfCancellationRequested();
		var path = ResolvePath(tenantId, userId);

		if (File.Exists(path))
		{
			File.Delete(path);
		}

		return Task.CompletedTask;
	}

	private string ResolvePath(Guid tenantId, Guid userId)
	{
		var relativePath = Path.Combine(
			tenantId.ToString("N"),
			$"{userId:N}{FileExtension}");
		var fullPath = Path.GetFullPath(Path.Combine(rootPath, relativePath));
		var rootWithSeparator = rootPath.EndsWith(Path.DirectorySeparatorChar)
			? rootPath
			: rootPath + Path.DirectorySeparatorChar;

		if (!fullPath.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase))
		{
			throw new InvalidOperationException("Đường dẫn lưu avatar không hợp lệ.");
		}

		return fullPath;
	}
}
