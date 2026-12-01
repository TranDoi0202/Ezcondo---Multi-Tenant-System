using EzCondo.Mobile.Pages.Authentication;
using EzCondo.Mobile.Pages.TenantProfiles;
using EzCondo.Mobile.Services.Authentication;
using EzCondo.Mobile.Services.TenantProfiles;
using Microsoft.Extensions.Logging;

namespace EzCondo.Mobile;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
				fonts.AddFont("PlusJakartaSans.ttf", "Jakarta");
				fonts.AddFont("MaterialIconsOutlined.otf", "MaterialIcons");
			});

		builder.Services.AddSingleton<TenantSessionStore>();
		builder.Services.AddTransient<TenantProfilePage>();
		builder.Services.AddTransient<TenantLoginPage>();

		builder.Services.AddHttpClient<TenantAuthApi>(client =>
		{
			client.BaseAddress = new Uri("http://10.0.2.2:5158/");
			client.Timeout = TimeSpan.FromSeconds(15);
		});

		builder.Services.AddHttpClient<TenantProfileApi>(client =>
		{
			client.BaseAddress = new Uri("http://10.0.2.2:5158/");
			client.Timeout = TimeSpan.FromSeconds(15);
		});

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
