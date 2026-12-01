using EzCondo.Mobile.Contracts.Authentication;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EzCondo.Mobile.Services.Authentication
{
	public sealed class TenantSessionStore
	{
		public TenantLoginResponseDto? Current { get; private set; }

		public string? AccessToken => Current?.AccessToken;

		public bool IsAuthenticated =>
			Current is not null &&
			Current.ExpiresAt > DateTimeOffset.UtcNow;

		public void SetAccessToken(TenantLoginResponseDto session)
		{
			ArgumentNullException.ThrowIfNull(session);

			if (string.IsNullOrWhiteSpace(session.AccessToken))
			{
				throw new ArgumentException(
					"Access token không được rỗng.",
					nameof(session));
			}

			Current = session;
		}

		public void Clear()
		{
			Current = null;
		}
	}
}
