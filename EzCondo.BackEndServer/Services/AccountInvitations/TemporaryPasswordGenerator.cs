using System.Security.Cryptography;

namespace EzCondo.BackEndServer.Services.AccountInvitations;

public sealed class TemporaryPasswordGenerator
	: ITemporaryPasswordGenerator
{
	private const string Uppercase =
		"ABCDEFGHJKLMNPQRSTUVWXYZ";

	private const string Lowercase =
		"abcdefghijkmnopqrstuvwxyz";

	private const string Digits =
		"23456789";

	private const string Special =
		"!@#$%^&*";

	public string Generate(int length = 16)
	{
		if (length < 12)
		{
			throw new ArgumentOutOfRangeException(
				nameof(length),
				"Mật khẩu phải có ít nhất 12 ký tự.");
		}

		var allCharacters =
			Uppercase + Lowercase + Digits + Special;

		var characters = new List<char>
		{
			Pick(Uppercase),
			Pick(Lowercase),
			Pick(Digits),
			Pick(Special)
		};

		while (characters.Count < length)
		{
			characters.Add(Pick(allCharacters));
		}

		for (var i = characters.Count - 1; i > 0; i--)
		{
			var j = RandomNumberGenerator.GetInt32(i + 1);

			(characters[i], characters[j]) =
				(characters[j], characters[i]);
		}

		return new string(characters.ToArray());
	}

	private static char Pick(string source)
	{
		return source[
			RandomNumberGenerator.GetInt32(source.Length)];
	}
}