using EzCondo.BackEndServer.Services.TenantOperationsDashboard;
using Microsoft.Extensions.Options;

namespace EzCondo.BackEndServer.Infrastructure;

public sealed class TenantOperationsDashboardRefreshWorker(
	IServiceScopeFactory scopeFactory,
	IOptions<TenantOperationsDashboardOptions> optionsAccessor,
	ILogger<TenantOperationsDashboardRefreshWorker> logger)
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
			while (await timer.WaitForNextTickAsync(
				stoppingToken))
			{
				await RefreshSafelyAsync(
					stoppingToken);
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
			await using var scope =
				scopeFactory.CreateAsyncScope();

			var service = scope.ServiceProvider
				.GetRequiredService<
					ITenantOperationsDashboardRefreshService>();

			await service.RefreshAllAsync(
				cancellationToken);

			logger.LogInformation(
				"Tenant Operations Dashboard snapshots " +
				"đã được refresh.");
		}
		catch (OperationCanceledException)
			when (cancellationToken.IsCancellationRequested)
		{
		}
		catch (Exception exception)
		{
			logger.LogError(
				exception,
				"Không thể refresh Tenant Operations Dashboard.");
		}
	}
}