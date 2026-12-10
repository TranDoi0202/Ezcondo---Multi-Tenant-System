using System.ComponentModel.DataAnnotations;

namespace EzCondo.BackEndServer.Contracts.Authentication;

public sealed record RefreshTokenRequest
(
	[Required]
	string RefreshToken);
