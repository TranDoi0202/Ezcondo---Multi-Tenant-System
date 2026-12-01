using EzCondo.BackEndServer.Infrastructure.Contracts.Options;
using Microsoft.Extensions.Options;
using System.Text;

namespace EzCondo.BackEndServer.Infrastructure.Contracts
{
	public sealed class ContractFileValidator(
		IOptions<ContractStorageOptions> options)
		: IContractFileValidator
	{
		private readonly ContractStorageOptions _options = options.Value;

		public async Task<ContractFileValidationResult> ValidateAsync(
			IFormFile? file, 
			CancellationToken cancellationToken = default)
		{
			if(file is null || file.Length <= 0)
			{
				return ContractFileValidationResult.Failed(
					ContractFileValidationFailure.Required);
			}

			if(file.Length > _options.MaxFileSizeBytes)
			{
				return ContractFileValidationResult.Failed(
					ContractFileValidationFailure.TooLarge);
			}

			var extension = Path
				.GetExtension(file.FileName)
				.ToLowerInvariant();

			var contentType = extension switch
			{
				".pdf" => "application/pdf",
				".jpg" or ".jpeg" => "image/jpeg",
				".png" => "image/png",
				_ => null
			};

			if(contentType is null)
			{
				return ContractFileValidationResult.Failed(
					ContractFileValidationFailure.UnsupportedType);
			}

			await using var stream = file.OpenReadStream();

			var header = new byte[8];

			try
			{
				await stream.ReadExactlyAsync(
					header,
					cancellationToken);
			}
			catch (EndOfStreamException)
			{
				return ContractFileValidationResult.Failed(
					ContractFileValidationFailure.InvalidSignature);
			}

			var validSignature = extension switch
			{
				".pdf" =>
					Encoding.ASCII
						.GetString(header, 0, 5) == "%PDF-",

				".png" =>
					header.AsSpan().SequenceEqual(
						new byte[]
						{
							0x89, 0x50, 0x4E, 0x47,
							0x0D, 0x0A, 0x1A, 0x0A
						}),

				".jpg" or ".jpeg" =>
					header[0] == 0xFF &&
					header[1] == 0xD8 &&
					header[2] == 0xFF,

				_=> false
			};

			return validSignature
				? ContractFileValidationResult.Valid(
					extension,
					contentType)
				: ContractFileValidationResult.Failed(
					ContractFileValidationFailure.InvalidSignature);
		}
	}
}
