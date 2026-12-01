namespace EzCondo.BackEndServer.Services.TenantInvoices
{
	public static class TenantInvoiceServiceCodes
	{
		public const string OperationFee = "OPERATION_FEE";
		public const string MaintenanceFee = "MAINTENANCE_FEE";
		public const string FireInsurance = "FIRE_INSURANCE";
		public const string Eletricity = "ELECTRICITY";
		public const string Water = "WATER";
		public const string ParkingBicycle = "PARKING_BICYCLE";
		public const string ParkingMotorbike = "PARKING_MOTORBIKE";
		public const string ParkingCar = "PARKING_CAR";
		public const string WasterCollection = "WASTE_COLLECTION";

		public static readonly IReadOnlySet<string> RequiredCodes =
			new HashSet<string>(
				new[]
				{
					OperationFee,
					MaintenanceFee,
					FireInsurance,
					Eletricity,
					Water,
					ParkingBicycle,
					ParkingMotorbike,
					ParkingCar,
					WasterCollection
				},
				StringComparer.OrdinalIgnoreCase);
	}
}
