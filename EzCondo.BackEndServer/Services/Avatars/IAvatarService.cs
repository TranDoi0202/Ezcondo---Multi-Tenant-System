using Microsoft.AspNetCore.Http;

namespace EzCondo.BackEndServer.Services.Avatars;

public interface IAvatarService
{
	Task<AvatarResult> UpdateAsync(
		IFormFile? file,
		CancellationToken cancellationToken = default);

	Task<AvatarFileResult> OpenAsync(
		Guid? userId = null,
		CancellationToken cancellationToken = default);

	Task<AvatarResult> DeleteAsync(
		CancellationToken cancellationToken = default);
}
