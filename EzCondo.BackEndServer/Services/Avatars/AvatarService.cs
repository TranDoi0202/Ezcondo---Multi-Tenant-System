using EzCondo.BackEndServer.Contracts.Avatars;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Avatars;
using EzCondo.BackEndServer.Services.AccountInvitations;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;

namespace EzCondo.BackEndServer.Services.Avatars;

public sealed class AvatarService(
	ApplicationDbContext dbcontext,
	ICurrentIdentityContext identityContext,
	IAvatarStorage storage,
	IOptions<AvatarStorageOptions> options,
	ILogger<AvatarService> logger)
	: IAvatarService
{
	private readonly AvatarStorageOptions storageOptions = options.Value;

	public async Task<AvatarResult> UpdateAsync(
		IFormFile? file,
		CancellationToken cancellationToken = default)
	{
		if (!TryGetTenantIdentity(out var userId, out var tenantId))
		{
			return AvatarResult.Failed(AvatarFailure.InvalidIdentity);
		}

		if (file is null || file.Length <= 0)
		{
			return AvatarResult.Failed(AvatarFailure.Required);
		}

		if (file.Length > storageOptions.MaxFileSizeBytes)
		{
			return AvatarResult.Failed(AvatarFailure.TooLarge);
		}

		var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
		var contentType = file.ContentType?.ToLowerInvariant();
		if (extension is not (".jpg" or ".jpeg" or ".png" or ".webp") ||
			contentType is not ("image/jpeg" or "image/png" or "image/webp"))
		{
			return AvatarResult.Failed(AvatarFailure.UnsupportedType);
		}

		var user = await dbcontext.Users
			.SingleOrDefaultAsync(
				x => x.Id == userId &&
					x.TenantId == tenantId &&
					!x.IsDeleted,
				cancellationToken);

		if (user is null)
		{
			return AvatarResult.Failed(AvatarFailure.UserNotFound);
		}

		await using var input = file.OpenReadStream();
		await using var normalizedImage = new MemoryStream();

		try
		{
			using var image = await Image.LoadAsync(input, cancellationToken);
			image.Metadata.ExifProfile = null;
			image.Mutate(context => context.Resize(new ResizeOptions
			{
				Size = new Size(
					storageOptions.ImageSizePixels,
					storageOptions.ImageSizePixels),
				Mode = ResizeMode.Crop
			}));

			await image.SaveAsWebpAsync(
				normalizedImage,
				new WebpEncoder { Quality = 85 },
				cancellationToken);
			normalizedImage.Position = 0;
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception exception)
		{
			logger.LogWarning(
				exception,
				"Avatar không phải ảnh hợp lệ. UserId={UserId}",
				userId);
			return AvatarResult.Failed(AvatarFailure.InvalidImage);
		}

		try
		{
			await storage.SaveAsync(
				tenantId,
				userId,
				normalizedImage,
				cancellationToken);

			user.AvatarUrl =
				$"/api/tenant/users/{userId:D}/avatar?v={Guid.NewGuid():N}";
			await dbcontext.SaveChangesAsync(cancellationToken);

			return AvatarResult.Success(
				new AvatarResponse(user.AvatarUrl, user.UpdatedAt));
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (DbUpdateException exception)
		{
			logger.LogError(
				exception,
				"Không thể lưu URL avatar. UserId={UserId}",
				userId);
			return AvatarResult.Failed(AvatarFailure.PersistenceFailure);
		}
		catch (Exception exception) when (
			exception is IOException or UnauthorizedAccessException)
		{
			logger.LogError(
				exception,
				"Không thể lưu file avatar. UserId={UserId}",
				userId);
			return AvatarResult.Failed(AvatarFailure.StorageFailure);
		}
	}

	public async Task<AvatarFileResult> OpenAsync(
		Guid? userId = null,
		CancellationToken cancellationToken = default)
	{
		if (!TryGetTenantIdentity(out var currentUserId, out var tenantId))
		{
			return AvatarFileResult.Failed(AvatarFailure.InvalidIdentity);
		}

		var targetUserId = userId ?? currentUserId;
		var userExists = await dbcontext.Users
			.AsNoTracking()
			.AnyAsync(
				x => x.Id == targetUserId &&
					x.TenantId == tenantId &&
					!x.IsDeleted,
				cancellationToken);

		if (!userExists)
		{
			return AvatarFileResult.Failed(AvatarFailure.NotFound);
		}

		var content = await storage.OpenReadAsync(
			tenantId,
			targetUserId,
			cancellationToken);

		return content is null
			? AvatarFileResult.Failed(AvatarFailure.NotFound)
			: AvatarFileResult.Success(content);
	}

	public async Task<AvatarResult> DeleteAsync(
		CancellationToken cancellationToken = default)
	{
		if (!TryGetTenantIdentity(out var userId, out var tenantId))
		{
			return AvatarResult.Failed(AvatarFailure.InvalidIdentity);
		}

		var user = await dbcontext.Users
			.SingleOrDefaultAsync(
				x => x.Id == userId &&
					x.TenantId == tenantId &&
					!x.IsDeleted,
				cancellationToken);

		if (user is null)
		{
			return AvatarResult.Failed(AvatarFailure.UserNotFound);
		}

		try
		{
			user.AvatarUrl = null;
			await dbcontext.SaveChangesAsync(cancellationToken);
			await storage.DeleteAsync(tenantId, userId, cancellationToken);
			return AvatarResult.Success(new AvatarResponse("", user.UpdatedAt));
		}
		catch (DbUpdateException exception)
		{
			logger.LogError(exception, "Không thể xóa URL avatar. UserId={UserId}", userId);
			return AvatarResult.Failed(AvatarFailure.PersistenceFailure);
		}
		catch (Exception exception) when (
			exception is IOException or UnauthorizedAccessException)
		{
			logger.LogError(exception, "Không thể xóa file avatar. UserId={UserId}", userId);
			return AvatarResult.Failed(AvatarFailure.StorageFailure);
		}
	}

	private bool TryGetTenantIdentity(out Guid userId, out Guid tenantId)
	{
		userId = Guid.Empty;
		tenantId = Guid.Empty;

		try
		{
			var identity = identityContext.GetRequired();
			if (identity.Scope != RoleScopeEnum.Tenant ||
				identity.TenantId is not Guid parsedTenantId)
			{
				return false;
			}

			userId = identity.UserId;
			tenantId = parsedTenantId;
			return userId != Guid.Empty && tenantId != Guid.Empty;
		}
		catch (UnauthorizedAccessException)
		{
			return false;
		}
	}
}
