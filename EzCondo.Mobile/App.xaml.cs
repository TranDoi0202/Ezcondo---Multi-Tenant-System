using EzCondo.Mobile.Pages.Authentication;

namespace EzCondo.Mobile;

public partial class App : Application
{
	public App(TenantLoginPage tenantLoginPage)
	{
		InitializeComponent();

		MainPage = new NavigationPage(tenantLoginPage);
	}
}
