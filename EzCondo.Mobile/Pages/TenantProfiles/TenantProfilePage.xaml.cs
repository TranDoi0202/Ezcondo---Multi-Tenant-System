using EzCondo.Mobile.Contracts.TenantProfiles;
using EzCondo.Mobile.Services.TenantProfiles;

namespace EzCondo.Mobile.Pages.TenantProfiles;

public partial class TenantProfilePage : ContentPage
{
    private readonly TenantProfileApi profileApi;
    private readonly VerticalStackLayout body;
    private bool loaded;

    public TenantProfilePage(TenantProfileApi profileApi)
    {
        this.profileApi = profileApi;

        InitializeComponent();

        Title = "Cá nhân";
        BackgroundColor = Ui.Background;

        body = new VerticalStackLayout
        {
            Spacing = 18,
            Padding = new Thickness(16, 16, 16, 28)
        };

        Content = new ScrollView { Content = body };
        ToolbarItems.Add(new ToolbarItem(
            "Tải lại",
            null,
            async () => await LoadAsync()));
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (!loaded)
        {
            await LoadAsync();
        }
    }

    private async Task LoadAsync()
    {
        ShowLoading();

        try
        {
            var profile = await profileApi.GetAsync();
            ShowProfile(profile);
            loaded = true;
        }
        catch (Exception exception)
        {
            body.Clear();
            body.Add(Ui.Card(
                Ui.Section("Chưa tải được hồ sơ"),
                Ui.Text(exception.Message, 14, Ui.Muted),
                Ui.Action("Thử lại", LoadAsync, secondary: true)));
            loaded = false;
        }
    }

    private void ShowLoading()
    {
        body.Clear();
        body.Add(new ActivityIndicator
        {
            IsRunning = true,
            Color = Ui.Primary,
            HorizontalOptions = LayoutOptions.Start
        });
        body.Add(Ui.Text("Đang tải hồ sơ...", 14, Ui.Muted));
    }

    private void ShowProfile(TenantProfileDto profile)
    {
        var roleText = profile.RoleCodes.Count == 0
            ? "Tenant user"
            : string.Join(" · ", profile.RoleCodes.Select(ToRoleText));

        var contactItems = new List<View>
        {
            Ui.Section("Thông tin liên hệ"),
            Ui.Text($"Email: {profile.Email}"),
            Ui.Text($"Số điện thoại: {profile.PhoneNumber ?? "Chưa cập nhật"}"),
            Ui.Text($"Ngày sinh: {FormatDate(profile.DateOfBirth)}"),
            Ui.Text($"CCCD: {profile.CitizenIdMasked ?? "Chưa cập nhật"}")
        };

        var apartmentItems = new List<View>
        {
            Ui.Section("Căn hộ và chung cư"),
            Ui.Text($"Chung cư: {profile.TenantName}"),
            Ui.Text($"Địa chỉ: {profile.TenantAddress}"),
            Ui.Text($"Căn hộ: {profile.ApartmentNumber ?? "Chưa gán"}"),
            Ui.Text($"Trạng thái chung cư: {GetTenantStatusText(profile.TenantStatus)}")
        };

        body.Clear();
        body.Add(Ui.Text("Cá nhân", 36, Ui.Primary, true));
        body.Add(Ui.Hero(
            Ui.Text(profile.FullName, 27, Colors.White, true),
            Ui.Text(roleText, 14, Ui.BlueLight),
            Ui.Pill(
                GetUserStatusText(profile.UserStatus),
                Color.FromArgb("#2B609C"),
                Colors.White)));
        body.Add(Ui.Card(contactItems.ToArray()));
        body.Add(Ui.Card(apartmentItems.ToArray()));

        if (HasRole(profile, "STAFF") || HasRole(profile, "MANAGER"))
        {
            body.Add(Ui.Card(
                Ui.Section("Thông tin lương"),
                Ui.Text($"Ngân hàng: {profile.BankName ?? "Chưa cập nhật"}"),
                Ui.Text(
                    $"Số tài khoản: {profile.BankAccountNumberMasked ?? "Chưa cập nhật"}"),
                Ui.Text(
                    $"Trạng thái làm việc: {GetStaffStatusText(profile.StaffStatus)}")));
        }

        body.Add(Ui.Text(
            $"Tài khoản tạo ngày {profile.CreatedAt.ToLocalTime():dd/MM/yyyy}",
            12,
            Ui.Muted));
    }

    private static bool HasRole(TenantProfileDto profile, string expectedRole) =>
        profile.RoleCodes.Any(role =>
            string.Equals(
                role?.Trim(),
                expectedRole,
                StringComparison.OrdinalIgnoreCase));

    private static string ToRoleText(string role) =>
        role.Trim().ToUpperInvariant() switch
        {
            "RESIDENT" => "Cư dân",
            "STAFF" => "Nhân viên",
            "MANAGER" => "Quản lý",
            "TENANT_ADMIN" => "Chủ chung cư",
            _ => role
        };

    private static string FormatDate(DateOnly? value) =>
        value?.ToString("dd/MM/yyyy") ?? "Chưa cập nhật";

    private static string GetUserStatusText(int status) =>
        status switch
        {
            0 => "Đang hoạt động",
            1 => "Đã khóa",
            2 => "Đang mời",
            _ => "Không xác định"
        };

    private static string GetStaffStatusText(int? status) =>
        status switch
        {
            0 => "Đang làm việc",
            1 => "Đã nghỉ việc",
            null => "Không áp dụng",
            _ => "Không xác định"
        };

    private static string GetTenantStatusText(int status) =>
        status switch
        {
            0 => "Dùng thử",
            1 => "Đang hoạt động",
            2 => "Tạm ngưng",
            3 => "Hết hạn",
            4 => "Đã đóng",
            _ => "Không xác định"
        };
}
