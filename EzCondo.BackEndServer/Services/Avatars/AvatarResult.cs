using EzCondo.BackEndServer.Contracts.Avatars;

namespace EzCondo.BackEndServer.Services.Avatars;

public enum AvatarFailure
{
	None,
	InvalidIdentity,
	UserNotFound,
	Required,
	TooLarge,
	UnsupportedType,
	InvalidImage,
	StorageFailure,
	PersistenceFailure,
	NotFound
}

public sealed record AvatarResult(
	AvatarResponse? Value,
	AvatarFailure Failure)
{
	public bool IsSuccess => Failure == AvatarFailure.None && Value is not null;

	public static AvatarResult Success(AvatarResponse value)
		=> new(value, AvatarFailure.None);

	public static AvatarResult Failed(AvatarFailure failure)
		=> new(null, failure);
}

public sealed record AvatarFileResult(
	EzCondo.BackEndServer.Infrastructure.Avatars.StoredAvatarContent? Value,
	AvatarFailure Failure)
{
	public bool IsSuccess => Failure == AvatarFailure.None && Value is not null;

	public static AvatarFileResult Success(
		EzCondo.BackEndServer.Infrastructure.Avatars.StoredAvatarContent value)
		=> new(value, AvatarFailure.None);

	public static AvatarFileResult Failed(AvatarFailure failure)
		=> new(null, failure);
}
