using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using EzCondo.Mobile.Contracts.TenantProfiles;
using EzCondo.Mobile.Services.Authentication;

namespace EzCondo.Mobile.Services.TenantProfiles;

public sealed class TenantProfileApi(
	HttpClient httpClient,
	TenantSessionStore sessionStore)
{
	public async Task<TenantProfileDto> GetAsync(
		CancellationToken cancellationToken = default)
	{
		var accessToken = sessionStore.AccessToken;

		if (string.IsNullOrWhiteSpace(accessToken))
		{
			throw new InvalidOperationException(
				"Chưa đăng nhập tài khoản tenant.");
		}

		using var request = new HttpRequestMessage(
			HttpMethod.Get,
			"api/tenant/profile");

		request.Headers.Authorization =
			new AuthenticationHeaderValue("Bearer", accessToken);

		using var response = await httpClient.SendAsync(
			request,
			cancellationToken);

		if (response.StatusCode == HttpStatusCode.Unauthorized)
		{
			sessionStore.Clear();

			throw new InvalidOperationException(
				"Phiên đăng nhập đã hết hạn.");
		}

		if (response.StatusCode == HttpStatusCode.Forbidden)
		{
			throw new InvalidOperationException(
				"Tài khoản không có quyền đọc hồ sơ.");
		}

		if (!response.IsSuccessStatusCode)
		{
			throw new InvalidOperationException(
				$"Không thể đọc hồ sơ. HTTP {(int)response.StatusCode}.");
		}

		return await response.Content.ReadFromJsonAsync<TenantProfileDto>(
			cancellationToken: cancellationToken)
			?? throw new InvalidOperationException(
				"Backend trả về dữ liệu hồ sơ rỗng.");
	}
}