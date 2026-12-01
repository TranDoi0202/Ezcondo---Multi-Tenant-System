using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Services.TenantInvoices
{
	public sealed class TenantInvoiceDraftCalculator
	{
		public IReadOnlyList<CalculatedInvoiceLine> Calculate(
			TenantInvoiceCalculationInput input)
		{
			ArgumentNullException.ThrowIfNull(input);

			var services = input.Services;

			var lines = new List<CalculatedInvoiceLine>();

			AddRequiredService(
				lines,
				services,
				TenantInvoiceServiceCodes.OperationFee,
				input.AreaM2,
				"Phí vận hành chung cư");

			AddRequiredService(
				lines,
				services,
				TenantInvoiceServiceCodes.MaintenanceFee,
				1,
				"Phí bảo trì định kỳ");

			AddRequiredService(
				lines,
				services,
				TenantInvoiceServiceCodes.FireInsurance,
				1,
				"Phí bảo hiểm cháy nổ");

			AddUtilityService(
				lines,
				services,
				TenantInvoiceServiceCodes.Eletricity,
				input.Electricity,
				"Tiền điện");

			AddUtilityService(
				lines,
				services,
				TenantInvoiceServiceCodes.Water,
				input.Water,
				"tiền nước sạch");

			AddParkingService(
				lines,
				services,
				VehicleTypeEnum.Bicycle,
				input.Vehicles,
				"Phí gửi xe đạp");

			AddParkingService(
				lines,
				services,
				VehicleTypeEnum.Motorbike,
				input.Vehicles,
				"Phí gửi xe máy");

			AddParkingService(
				lines,
				services,
				VehicleTypeEnum.Car,
				input.Vehicles,
				"Phí gửi ô tô");

			AddRequiredService(
				lines,
				services,
				TenantInvoiceServiceCodes.WasterCollection,
				1,
				"Phí thu gom rác định kỳ");

			return lines;
		}

		private static void AddRequiredService(
			ICollection<CalculatedInvoiceLine> lines,
			IReadOnlyDictionary<string, ServiceRateSnapshot> services,
			string code,
			decimal quantity,
			string description)
		{
			if(!services.TryGetValue(code, out var service))
			{
				throw new RequiredServiceMissingException(code);
			}

			AddLine(
				lines,
				service,
				quantity,
				description);
		}

		private static void AddUtilityService(
			ICollection<CalculatedInvoiceLine> lines,
			IReadOnlyDictionary<string, ServiceRateSnapshot> services,
			string serviceCode,
			UtilityReadingSnapshot? reading,
			string description)
		{
			if(!services.TryGetValue(serviceCode, out var service))
			{
				throw new RequiredServiceMissingException(serviceCode);
			}

			if(reading is null)
			{
				throw new UtilityReadingMissingException(serviceCode);
			}

			if(reading.CurrentReading < reading.PreviousReading)
			{
				throw new UtilityReadingInvalidException(serviceCode);
			}

			var quantity = reading.CurrentReading - reading.PreviousReading;

			AddLine(
				lines,
				service,
				quantity,
				$"{description}; chỉ số {reading.PreviousReading:0.###} " +
				$"-> {reading.CurrentReading:0.###}");
		}

		private static void AddParkingService(
			ICollection<CalculatedInvoiceLine> lines,
			IReadOnlyDictionary<string, ServiceRateSnapshot> services,
			VehicleTypeEnum vehicleType,
			IReadOnlyCollection<VehicleRegistrationSnapshot>  vehicles,
			string description)
		{
			var code = vehicleType switch
			{
				VehicleTypeEnum.Bicycle =>
					TenantInvoiceServiceCodes.ParkingBicycle,

				VehicleTypeEnum.Motorbike =>
					TenantInvoiceServiceCodes.ParkingMotorbike,

				VehicleTypeEnum.Car =>
					TenantInvoiceServiceCodes.ParkingCar,

				_ => throw new ArgumentOutOfRangeException(
						nameof(vehicleType))
			};

			if(!services.TryGetValue(code, out var service))
			{
				throw new RequiredServiceMissingException(code);
			}

			if (vehicles.Any(x => x.Quantity < 0))
			{
				throw new VehicleRegistrationInvalidException();
			}

			var quantity = vehicles
				.Where(
					x =>
						x.VehicleType == vehicleType &&
						x.Quantity > 0)
				.Sum(x => x.Quantity);

			if(quantity == 0)
			{
				return;
			}

			AddLine(
				lines,
				service,
				quantity,
				description);
		}

		private static void AddLine(
			ICollection<CalculatedInvoiceLine> lines,
			ServiceRateSnapshot service,
			decimal quantity,
			string description)
		{
			if(service .Price < 0)
			{
				throw new ServicePriceInvalidException(service.Code);
			}

			if(quantity <= 0)
			{
				return;
			}

			var amount = decimal.Round(
				quantity * service.Price,
				2,
				MidpointRounding.AwayFromZero);

			lines.Add(
				new CalculatedInvoiceLine(
					service.Id,
					service.Code,
					service.Name,
					quantity,
					service.Price,
					amount,
					description));
		}
	}

	public sealed record TenantInvoiceCalculationInput(
		decimal AreaM2,
		IReadOnlyDictionary<string, ServiceRateSnapshot> Services,
		IReadOnlyCollection<VehicleRegistrationSnapshot> Vehicles,
		UtilityReadingSnapshot? Electricity,
		UtilityReadingSnapshot? Water);

	public sealed record ServiceRateSnapshot(
		Guid Id,
		string Code,
		string Name,
		decimal Price);

	public sealed record VehicleRegistrationSnapshot(
		VehicleTypeEnum VehicleType,
		int Quantity);

	public sealed record UtilityReadingSnapshot(
		UtilityTypeEnum UtilityType,
		decimal PreviousReading,
		decimal CurrentReading);

	public sealed record CalculatedInvoiceLine(
		Guid ServiceId,
		string ServiceCode,
		string ServiceName,
		decimal Quantity,
		decimal UnitPrice,
		decimal Amount,
		string Description);

	public sealed class RequiredServiceMissingException(
		string code)
		: Exception($"Không tìm thấy dịch vụ bắt buộc: {code}");

	public sealed  class ServicePriceInvalidException(
		string code)
		: Exception($"Đơn giá dịch vụ không hợp lệ: {code}");

	public sealed  class UtilityReadingMissingException(
		string code)
		: Exception($"Thiếu chỉ số tiện ích cho dịch vụ: {code}");

	public sealed class UtilityReadingInvalidException(
		string code)
		: Exception($"Chỉ số tiện ích không hợp lệ: {code}");

	public sealed class VehicleRegistrationInvalidException
	: Exception
	{
		public VehicleRegistrationInvalidException()
			: base("Đăng ký phương tiện không hợp lệ.")
		{
		}
	}
}
