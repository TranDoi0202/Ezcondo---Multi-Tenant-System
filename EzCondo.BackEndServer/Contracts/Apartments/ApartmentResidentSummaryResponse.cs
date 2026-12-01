namespace EzCondo.BackEndServer.Contracts.Apartments
{
	public sealed record ApartmentResidentSummaryResponse
	(
		Guid Id,
		string FullName,
		string? Email,
		string? PhoneNumber
	);
}
