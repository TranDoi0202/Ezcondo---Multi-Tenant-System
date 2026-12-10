using EzCondo.BackEndServer.Contracts.PlatformDashboard;

namespace EzCondo.BackEndServer.Services.PlatformDashboard;

public sealed record GetPlatformDashboardResult(
	PlatformDashboardResponse? Value,
	GetPlatformDashboardFailure Failure)
{
	public bool IsSuccess =>
		Failure == GetPlatformDashboardFailure.None &&
		Value is not null;

	public static GetPlatformDashboardResult Success(
		PlatformDashboardResponse value)
	{
		ArgumentNullException.ThrowIfNull(value);

		return new(
			value,
			GetPlatformDashboardFailure.None);
	}

	public static GetPlatformDashboardResult Failed(
		GetPlatformDashboardFailure failure)
	{
		if (failure == GetPlatformDashboardFailure.None)
		{
			throw new ArgumentException(
				"Kết quả thất bại phải có nguyên nhân.",
				nameof(failure));
		}

		return new(null, failure);
	}
}