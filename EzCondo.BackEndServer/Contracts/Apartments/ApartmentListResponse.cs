namespace EzCondo.BackEndServer.Contracts.Apartments;

public sealed record ApartmentListResponse(
	IReadOnlyList<ApartmentListItemResponse> Items);
