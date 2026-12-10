using EzCondo.BackEndServer.Services.PlatformDashboard;
using Microsoft.Extensions.Options;

namespace EzCondo.BackEndServer.Infrastructure.PlatformDashboard;

public sealed class PlatformDashboardRefreshWorker(
	IServiceScopeFactory scopeFactory,
	IOptions<PlatformDashboardOptions> optionsAccessor,
	ILogger<PlatformDashboardRefreshWorker> logger)
	: BackgroundService
{
	protected override async Task ExecuteAsync(
		CancellationToken stoppingToken)
	{
		await RefreshSafelyAsync(stoppingToken);

		if (stoppingToken.IsCancellationRequested)
		{
			return;
		}

		using var timer = new PeriodicTimer(
			TimeSpan.FromMinutes(
				optionsAccessor.Value.RefreshIntervalMinutes));

		try
		{
			while (await timer.WaitForNextTickAsync(stoppingToken))
			{
				await RefreshSafelyAsync(stoppingToken);
			}
		}
		catch (OperationCanceledException)
			when (stoppingToken.IsCancellationRequested)
		{
		}
	}

	private async Task RefreshSafelyAsync(
		CancellationToken cancellationToken)
	{
		try
		{
			await using var scope = scopeFactory.CreateAsyncScope();
			var service = scope.ServiceProvider
				.GetRequiredService<IPlatformDashboardService>();

			var result = await service.RefreshAsync(cancellationToken);

			if (result.IsSuccess)
			{
				logger.LogInformation(
					"Platform Dashboard snapshot refreshed successfully.");
			}
		}
		catch (OperationCanceledException)
			when (cancellationToken.IsCancellationRequested)
		{
		}
		catch (Exception exception)
		{
			logger.LogError(
				exception,
				"Platform Dashboard snapshot refresh failed. " +
				"The previous snapshot, if any, will remain available.");
		}
	}
}
