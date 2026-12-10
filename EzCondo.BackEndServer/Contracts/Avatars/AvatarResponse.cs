namespace EzCondo.BackEndServer.Contracts.Avatars;

public sealed record AvatarResponse(
	string AvatarUrl,
	DateTimeOffset? UpdatedAt);
