using EzCondo.Mobile.Contracts.Authentication;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;

namespace EzCondo.Mobile.Services.Authentication
{
	public sealed class TenantAuthApi(
		HttpClient httpClient,
		TenantSessionStore sessionStore)
	{
		public async Task<TenantLoginResponseDto> SignInAsync(
			TenantLoginRequestDto request,
			CancellationToken cancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(request);

			using var response = await httpClient.PostAsJsonAsync(
				"api/tenant/auth/login",
				request,
				cancellationToken);

			if(response.StatusCode == HttpStatusCode.Unauthorized)
			{
				throw new InvalidOperationException(
					"Email, mật khẩu hoặc chung cư không hợp lệ.");
			}

			if (!response.IsSuccessStatusCode)
			{
				throw new InvalidOperationException(
					$"Không thể đăng nhập. HTTP {(int)response.StatusCode}.");
			}

			var result =
				await response.Content.ReadFromJsonAsync<TenantLoginResponseDto>(
					cancellationToken: cancellationToken)
				?? throw new InvalidOperationException(
					"Backend không thể trả về thông tin phiên đăng nhập.");

			sessionStore.SetAccessToken(result);

			return result;
		}
	}
}
