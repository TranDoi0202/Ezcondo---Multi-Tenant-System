using EzCondo.BackEndServer.Infrastructure.Contracts.Options;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;

namespace EzCondo.BackEndServer.Infrastructure.Contracts
{
	public class LocalContractFileStorage(
		IHostEnvironment environment,
		IOptions<ContractStorageOptions> options)
		: IContractFileStorage
	{
		private readonly string _rootPath=
			Path.GetFullPath(
				Path.Combine(
					environment.ContentRootPath,
					options.Value.RootPath));

		public Task DeleteAsync(
			string storageKey,
			CancellationToken cancellationToken = default)
		{
			cancellationToken.ThrowIfCancellationRequested();

			var path = ResolvePath(storageKey);

			if (File.Exists(path))
			{
				File.Delete(path);
			}

			return Task.CompletedTask;
		}

		public Task<StoredContractContent?> OpenReadAsync(
			string storageKey,
			CancellationToken cancellationToken = default)
		{
			cancellationToken.ThrowIfCancellationRequested();

			var path = ResolvePath(storageKey);

			if (!File.Exists(path))
			{
				return Task.FromResult<StoredContractContent?>(null);
			}

			try
			{
				var stream = new FileStream(
					path,
					FileMode.Open,
					FileAccess.Read,
					FileShare.Read,
					bufferSize: 81920,
					options: FileOptions.Asynchronous |
							FileOptions.SequentialScan);

				var length = new FileInfo(path).Length;

				return Task.FromResult<StoredContractContent?>(
					new StoredContractContent(stream, length));
			}
			catch (FileNotFoundException)
			{
				return Task.FromResult<StoredContractContent?>(null);
			}
		}

		public async Task<StoredContractFile> SaveAsync(
			Guid tenantId, 
			Guid contractId, 
			IFormFile file, 
			string extension, 
			string contentType, 
			CancellationToken cancellationToken = default)
		{
			var storageKey = $"{tenantId:N}/{contractId:N}{extension}";

			var targetPath = ResolvePath(storageKey);

			var directory = Path.GetDirectoryName(targetPath)!;

			Directory.CreateDirectory(directory);

			var temporaryPath = $"{targetPath}.{Guid.NewGuid():N}.tmp";

			try
			{
				await using (
					var input = file.OpenReadStream())
				await using(
					var output = new FileStream(
						temporaryPath,
						FileMode.CreateNew,
						FileAccess.Write,
						FileShare.None,
						81920,
						FileOptions.Asynchronous))
				{
					await input.CopyToAsync(
						output,
						cancellationToken);

					await output.FlushAsync(
						cancellationToken);
				}

				File.Move(temporaryPath, targetPath);

				await using var storedStream = File.OpenRead(targetPath);

				var hash = await SHA256.HashDataAsync(
					storedStream,
					cancellationToken);

				return new StoredContractFile(
					storageKey,
					Path.GetFileName(file.FileName),
					contentType,
					new FileInfo(targetPath).Length,
					Convert.ToHexString(hash).ToLowerInvariant());
			}
			catch
			{
				if (File.Exists(temporaryPath))
				{
					File.Delete(temporaryPath);
				}

				if (File.Exists(targetPath))
				{
					File.Delete(targetPath);
				}

				throw;
			}
		}

		private string ResolvePath(string storageKey)
		{
			var normalizedKey = storageKey
				.Replace(
					'/',
					Path.DirectorySeparatorChar);

			var fullPath = Path.GetFullPath(
				Path.Combine(
					_rootPath,
					normalizedKey));

			var rootWithSeparator =
				_rootPath.EndsWith(Path.DirectorySeparatorChar)
			? _rootPath
			: _rootPath + Path.DirectorySeparatorChar;

			if(!fullPath.StartsWith(
				rootWithSeparator,
				StringComparison.OrdinalIgnoreCase))
			{
				throw new InvalidOperationException(
					"Storage key không hợp lệ.");
			}

			return fullPath;
		}
	}
}
