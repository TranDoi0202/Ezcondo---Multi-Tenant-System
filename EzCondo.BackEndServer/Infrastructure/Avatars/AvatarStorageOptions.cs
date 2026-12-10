namespace EzCondo.BackEndServer.Infrastructure.Avatars;

public sealed class AvatarStorageOptions
{
	public const string SectionName = "AvatarStorage";

	public string RootPath { get; set; } = "App_Data/avatars";

	public long MaxFileSizeBytes { get; set; } = 5 * 1024 * 1024;

	public int ImageSizePixels { get; set; } = 512;
}
