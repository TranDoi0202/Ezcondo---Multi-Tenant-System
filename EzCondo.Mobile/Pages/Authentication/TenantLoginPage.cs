using EzCondo.Mobile.Contracts.Authentication;
using EzCondo.Mobile.Pages.TenantProfiles;
using EzCondo.Mobile.Services.Authentication;

namespace EzCondo.Mobile.Pages.Authentication;

public sealed class TenantLoginPage : ContentPage
{
    private readonly TenantAuthApi authApi;
    private readonly TenantProfilePage profilePage;
    private readonly Entry emailEntry;
    private readonly Entry passwordEntry;
    private readonly Label statusLabel;

    public TenantLoginPage(
        TenantAuthApi authApi,
        TenantProfilePage profilePage)
    {
        this.authApi = authApi;
        this.profilePage = profilePage;

        Title = "EzCondo";
        BackgroundColor = Ui.Background;
        NavigationPage.SetHasNavigationBar(this, false);

        emailEntry = Ui.Entry("Email", 254);
        emailEntry.Keyboard = Keyboard.Email;
        passwordEntry = Ui.Entry("Mật khẩu", 256);
        passwordEntry.IsPassword = true;
        passwordEntry.IsTextPredictionEnabled = false;

        statusLabel = Ui.Text(string.Empty, 14, Ui.Muted);

        Content = new ScrollView
        {
            Content = Ui.Stack(
                new BoxView { HeightRequest = 24, Color = Colors.Transparent },
                Ui.Text("EzCondo", 36, Ui.Primary, true),
                Ui.Text("Kết nối cuộc sống\ntại chung cư của bạn", 26, bold: true),
                Ui.Text("Cư dân & nhân viên", 16, Ui.Muted),
                Ui.Card(
                    Ui.Text("TÀI KHOẢN EZCONDO", 12, Ui.Primary, true),
                    Ui.Text(
                        "Đăng nhập bằng email và mật khẩu của tài khoản trong chung cư.",
                        14,
                        Ui.Muted)),
                Ui.Field("Email", emailEntry),
                Ui.Field("Mật khẩu", passwordEntry),
                statusLabel,
                Ui.Action("Đăng nhập", SignInAsync))
        };
    }

    private async Task SignInAsync()
    {
        var request = new TenantLoginRequestDto(
            Ui.Required(emailEntry.Text, 5, "Email"),
            Ui.Required(passwordEntry.Text, 1, "Mật khẩu"));

        statusLabel.Text = "Đang đăng nhập...";

        await authApi.SignInAsync(request);

        passwordEntry.Text = string.Empty;
        statusLabel.Text = string.Empty;

        Application.Current!.Windows[0].Page =
            new NavigationPage(profilePage);
    }
}
