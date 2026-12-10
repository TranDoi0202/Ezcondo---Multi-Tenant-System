using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Entities.SchemaIdentity;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure;
using EzCondo.BackEndServer.Infrastructure.Avatars;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using EzCondo.BackEndServer.Infrastructure.Authentication.Options;
using EzCondo.BackEndServer.Infrastructure.Contracts;
using EzCondo.BackEndServer.Infrastructure.Contracts.Options;
using EzCondo.BackEndServer.Infrastructure.Email;
using EzCondo.BackEndServer.Infrastructure.Email.Options;
using EzCondo.BackEndServer.Infrastructure.Invitations;
using EzCondo.BackEndServer.Infrastructure.Invitations.Options;
using EzCondo.BackEndServer.Infrastructure.Notifications;
using EzCondo.BackEndServer.Infrastructure.Payments.PayOS;
using EzCondo.BackEndServer.Infrastructure.Payments.PayOS.Options;
using EzCondo.BackEndServer.Infrastructure.PlatformDashboard;
using EzCondo.BackEndServer.Infrastructure.Subscriptions;
using EzCondo.BackEndServer.Infrastructure.Subscriptions.Options;
using EzCondo.BackEndServer.Services.AccountInvitations;
using EzCondo.BackEndServer.Services.Apartments;
using EzCondo.BackEndServer.Services.Attendance;
using EzCondo.BackEndServer.Services.Avatars;
using EzCondo.BackEndServer.Services.Authentication;
using EzCondo.BackEndServer.Services.Complaints;
using EzCondo.BackEndServer.Services.Contracts;
using EzCondo.BackEndServer.Services.Invitations;
using EzCondo.BackEndServer.Services.ManagementReports;
using EzCondo.BackEndServer.Services.Managers;
using EzCondo.BackEndServer.Services.Payments.PayOS;
using EzCondo.BackEndServer.Services.Payrolls;
using EzCondo.BackEndServer.Services.PlatformDashboard;
using EzCondo.BackEndServer.Services.Residents;
using EzCondo.BackEndServer.Services.Staff;
using EzCondo.BackEndServer.Services.SubscriptionInvoices;
using EzCondo.BackEndServer.Services.SubscriptionPlans;
using EzCondo.BackEndServer.Services.SubscriptionRenewals;
using EzCondo.BackEndServer.Services.TenantInformation;
using EzCondo.BackEndServer.Services.TenantInvoices;
using EzCondo.BackEndServer.Services.ResidentInvoices;
using EzCondo.BackEndServer.Services.TenantOperationsDashboard;
using EzCondo.BackEndServer.Services.TenantProfiles;
using EzCondo.BackEndServer.Services.Tenants;
using EzCondo.BackEndServer.Services.TenantServices;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Npgsql;
using PayOS;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

//Đăng ký Cors
const string ReactCorsPolicy = "ReactApp";

var allowedOrigins = builder.Configuration
	.GetSection("Cors:AllowedOrigins")
	.Get<string[]>()
	?? [];

builder.Services.AddCors(options =>
{
	options.AddPolicy(ReactCorsPolicy, policy =>
	{
		policy
		.WithOrigins(allowedOrigins)
		.AllowAnyHeader()
		.AllowAnyMethod();
	});
});

//Đăng ký UserManager<User>
builder.Services
	.AddIdentityCore<User>(options =>
	{
		options.User.RequireUniqueEmail = false;
		//Mật khẩu: tối thiểu 12 kí tự, ít nhất 1 chữ in hoa, 1 chữ thường, 1 kí tự đặc biệt.
		options.Password.RequiredLength = 12;
		options.Password.RequireUppercase = true;
		options.Password.RequireLowercase = true;
		options.Password.RequireDigit = true;
		options.Password.RequireNonAlphanumeric = true;

		options.Lockout.AllowedForNewUsers = true;
		options.Lockout.MaxFailedAccessAttempts = 5;
		options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
	})
	.AddSignInManager()
	.AddEntityFrameworkStores<ApplicationDbContext>();

//Đăng ký TimeProvider
builder.Services.AddSingleton(TimeProvider.System);

//Đăng ký SubscriptionRenewalReminderOptions
builder.Services
	.AddOptions<SubscriptionRenewalReminderOptions>()
	.Bind(
		builder.Configuration.GetSection(
			SubscriptionRenewalReminderOptions.SectionName))
	.Validate(
		x => x.CheckIntervalHours is >= 1 and <= 24,
		"CheckIntervalHours phải từ 1 đến 24 giờ.")
	.Validate(
		x => x.TrialReminderDays is >= 1 and <= 29,
		"TrialReminderDays phải từ 1 đến 29 ngày.")
	.Validate(
		x => x.PaidReminderMonths is >= 1 and <= 3,
		"PaidReminderMonths phải từ 1 đến 3 tháng.")
	.ValidateOnStart();

// Đăng ký cấu hình tích hợp PayOS
builder.Services
	.AddOptions<PayOSIntegrationOptions>()
	.Bind(
		builder.Configuration.GetSection(
			PayOSIntegrationOptions.SectionName))
	.Validate(
		x =>
			!string.IsNullOrWhiteSpace(x.ProviderAccountCode) &&
			x.ProviderAccountCode.Trim().Length <= 80,
		"PayOS:ProviderAccountCode phải có từ 1 đến 80 ký tự.")
	.Validate(
		x => !string.IsNullOrWhiteSpace(x.ClientId),
		"PayOS:ClientId không được để trống.")
	.Validate(
		x => !string.IsNullOrWhiteSpace(x.ApiKey),
		"PayOS:ApiKey không được để trống.")
	.Validate(
		x => !string.IsNullOrWhiteSpace(x.ChecksumKey),
		"PayOS:ChecksumKey không được để trống.")
	.Validate(
		x =>
			Uri.TryCreate(
				x.ReturnUrl,
				UriKind.Absolute,
				out var returnUri) &&
			(
				returnUri.Scheme == Uri.UriSchemeHttp ||
				returnUri.Scheme == Uri.UriSchemeHttps
			),
		"PayOS:ReturnUrl phải là URL HTTP/HTTPS tuyệt đối.")
	.Validate(
		x =>
			Uri.TryCreate(
				x.CancelUrl,
				UriKind.Absolute,
				out var cancelUri) &&
			(
				cancelUri.Scheme == Uri.UriSchemeHttp ||
				cancelUri.Scheme == Uri.UriSchemeHttps
			),
		"PayOS:CancelUrl phải là URL HTTP/HTTPS tuyệt đối.")
	.Validate(
		x => x.PaymentLinkMinutes is >= 5 and <= 60,
		"PayOS:PaymentLinkMinutes phải từ 5 đến 60 phút.")
	.Validate(
		x => x.TimeoutSeconds is >= 5 and <= 60,
		"PayOS:TimeoutSeconds phải từ 5 đến 60 giây.")
	.Validate(
		x => x.MaxRetries is >= 0 and <= 3,
		"PayOS:MaxRetries phải từ 0 đến 3.")
	.ValidateOnStart();


// Đăng ký PayOS SDK client
builder.Services.AddSingleton<PayOSClient>(
	serviceProvider =>
	{
		var integrationOptions = serviceProvider
			.GetRequiredService<
				IOptions<PayOSIntegrationOptions>>()
			.Value;

		var sdkOptions =
			new global::PayOS.PayOSOptions
			{
				ClientId =
					integrationOptions.ClientId,

				ApiKey =
					integrationOptions.ApiKey,

				ChecksumKey =
					integrationOptions.ChecksumKey,

				TimeoutMs = checked(
					integrationOptions.TimeoutSeconds * 1000),

				MaxRetries =
					integrationOptions.MaxRetries,

				LogLevel =
					LogLevel.Warning
			};

		return new PayOSClient(sdkOptions);
	});

//Đăng ký PayOS gateway
builder.Services.AddSingleton<
	IPayOSGateway,
	PayOSGateway>();

//Đăng ký Invitation service
builder.Services.AddSingleton<
	IInvitationTokenService,
	InvitationTokenService>();

//đăng ký chức năng invitation hêt hạn
builder.Services
	.AddOptions<InvitationExpiryOptions>()
	.Bind(
		builder.Configuration.GetSection(
			InvitationExpiryOptions.SectionName))
	.Validate(
		x => x.CheckIntervalMinutes is >= 1 and <= 1440,
		"Invitations:Expiry:CheckIntervalMinutes không hợp lệ.")
	.ValidateOnStart();

builder.Services.AddScoped<
	IInvitationExpiryProcessor,
	InvitationExpiryProcessor>();

var invitationExpiryEnabled = builder.Configuration.GetValue<bool>(
	$"{InvitationExpiryOptions.SectionName}:Enabled");

if (invitationExpiryEnabled)
{
	builder.Services.AddHostedService<
		InvitationExpiryWorker>();
}

//Đăng ký luồng tạo hóa đơn nháp của Nhân viên
builder.Services.AddSingleton<TenantInvoiceDraftCalculator>();

builder.Services.AddScoped<
	ITenantInvoiceDraftService,
	TenantInvoiceDraftService>();

builder.Services.AddScoped<IResidentInvoiceQueryService, ResidentInvoiceQueryService>();

//Đăng ký service chức năng xem hồ sơ cá nhân
builder.Services.AddScoped<
	ITenantProfileService,
	TenantProfileService>();

builder.Services
	.AddOptions<AvatarStorageOptions>()
	.BindConfiguration(AvatarStorageOptions.SectionName)
	.Validate(
		x => !string.IsNullOrWhiteSpace(x.RootPath),
		"AvatarStorage.RootPath không được để trống.")
	.Validate(
		x => x.MaxFileSizeBytes is > 0 and <= 5 * 1024 * 1024,
		"AvatarStorage.MaxFileSizeBytes không hợp lệ.")
	.Validate(
		x => x.ImageSizePixels is >= 128 and <= 2048,
		"AvatarStorage.ImageSizePixels không hợp lệ.")
	.ValidateOnStart();

builder.Services.AddSingleton<IAvatarStorage, LocalAvatarStorage>();
builder.Services.AddScoped<IAvatarService, AvatarService>();

//Đăng ký service Quản lý bảng lương
builder.Services.AddScoped<
	IPayrollPeriodService,
	PayrollPeriodService>();

builder.Services.AddScoped<
	IStaffPayrollQueryService,
	StaffPayrollQueryService>();

builder.Services.AddScoped<
	IStaffPayrollConfirmationService,
	StaffPayrollConfirmationService>();

//Đăng ký luồng phát hành hóa đơn nháp của Nhân viên
builder.Services.AddScoped<
	ITenantInvoicePublishService,
	TenantInvoicePublishService>();

//Đăng ký service chức năng báo cáo vận hàng chung cư của Quản lý
builder.Services.AddScoped<
	ITenantManagementReportService,
	TenantManagementReportService>();

//Đăng ký service xem danh sách nhân viên
builder.Services.AddScoped<
	IStaffListService,
	StaffListService>();

//Đăng ký luồng Tenant_admin từ Decline gia hạn Subscription
builder.Services
	.AddOptions<SubscriptionLifecycleOptions>()
	.Bind(
			builder.Configuration.GetSection(
				SubscriptionLifecycleOptions.SectionName))
	.Validate(
			x => x.CheckIntervalMinutes is >= 5 and <= 1440,
			"CheckIntervalMinutes không hợp lệ.")
	.Validate(
			x => x.ExpiryNoticeLeadHours is >= 1 and <= 72,
			"ExpiryNoticeLeadHours  không hợp lệ.")
	.Validate(
			x => x.RetryAfterMinutes is >= 5 and <= 120,
			"RetryAfterMinutes không hợp lệ.")
	.ValidateOnStart();

builder.Services.AddSingleton<
	ITenantBackgroundJobCoordinator,
	TenantBackgroundJobCoordinator>();

builder.Services.AddScoped<
	ISubscriptionLifecycleProcessor,
	SubscriptionLifecycleProcessor>();

//Đăng ký worker
var lifecycleEnabled = builder.Configuration.GetValue<bool>(
	$"{SubscriptionLifecycleOptions.SectionName}:Enabled");

if (lifecycleEnabled)
{
	builder.Services.AddHostedService<SubscriptionLifecycleWorker>();
}

//Đăng ký service webhook
builder.Services.AddScoped<
	IPayOSWebhookProcessingService,
	PayOSWebhookProcessingService>();

//Đăng ký JwtTokenService
builder.Services.AddSingleton<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<IRefreshTokenService, RefreshTokenService>();

// Đăng ký SMTP qua MailKit. Các secret được đọc từ User Secrets hoặc biến
// môi trường; không ghi mật khẩu ứng dụng vào source control.
builder.Services
	.AddOptions<SmtpOptions>()
	.Bind(
		builder.Configuration.GetSection(
			SmtpOptions.SectionName))
	.Validate(
		x => !string.IsNullOrWhiteSpace(x.Host),
		"Email:Smtp:Host không được để trống.")
	.Validate(
		x => x.Port is > 0 and <= 65535,
		"Email:Smtp:Port không hợp lệ.")
	.Validate(
		x => !string.IsNullOrWhiteSpace(x.Username),
		"Email:Smtp:Username không được để trống.")
	.Validate(
		x => !string.IsNullOrWhiteSpace(x.AppPassword),
		"Email:Smtp:AppPassword không được để trống.")
	.Validate(
		x => !string.IsNullOrWhiteSpace(x.FromAddress),
		"Email:Smtp:FromAddress không được để trống.")
	.Validate(
		x => !string.IsNullOrWhiteSpace(x.FromName),
		"Email:Smtp:FromName không được để trống.")
	.ValidateOnStart();

builder.Services.AddScoped<SmtpEmailClient>();

//Đăng ký invitation link options
builder.Services
	.AddOptions<InvitationLinkOptions>()
	.Bind(
		builder.Configuration.GetSection(
			InvitationLinkOptions.SectionName))
	.Validate(
		x =>
			Uri.TryCreate(
				x.PortalBaseUrl,
				UriKind.Absolute,
				out var uri) &&
			(
				uri.Scheme == Uri.UriSchemeHttp ||
				uri.Scheme == Uri.UriSchemeHttps
			),
		"Invitations:PortalBaseUrl phải là URL HTTP/HTTPS hợp lệ.")
	.Validate(
		x => !string.IsNullOrWhiteSpace(x.AcceptPath),
		"Invitations:AcceptPath không được để trống.")
	.ValidateOnStart();

// Đăng ký sender invitation qua SMTP MailKit
builder.Services.AddScoped<
	IInvitationEmailSender,
	SmtpInvitationEmailSender>();

//Đăng ký AuthService
builder.Services.AddScoped<IAuthService, AuthService>();

//Đăng ký service cập nhật trạng thái khiếu nại
builder.Services.AddScoped<
	IComplaintStatusService,
	ComplaintStatusService>();

//Đăng ký service thông báo trên hệ thống
builder.Services.AddScoped<
	INotificationService,
	NotificationService>();

builder.Services.AddScoped<
	INotificationQueryService,
	NotificationQueryService>();

//Đăn ký service xem danh sách cư dân
builder.Services.AddScoped<
	IResidentListService,
	ResidentListService>();

//Đăng ky service tìm kiếm cư dân
builder.Services.AddScoped<
	IResidentQueryService,
	ResidentQueryService>();

//Đăng ký service tìm kiếm nhân viên
builder.Services.AddScoped<
	IStaffQueryService,
	StaffQueryService>();

//Đăng ký InvitationAcceptanceService
builder.Services.AddScoped<IInvitationAcceptanceService, InvitationAcceptanceService>();

//Đăng ký service chung cho chức năng tạo và gửi email mời user mới
builder.Services.AddScoped<
	ICurrentIdentityContext,
	CurrentIdentityContext>();

builder.Services.AddScoped<
	IInvitationTargetResolver,
	InvitationTargetResolver>();

builder.Services.AddScoped<
	IInvitationDeliveryService,
	InvitationDeliveryService>();

builder.Services.AddScoped<
	IAccountInvitationWorkflowService,
	AccountInvitationWorkflowService>();

//Đăng ký renewal Service
builder.Services.AddScoped<
	ITenantSubscriptionRenewalService,
	TenantSubscriptionRenewalService>();

//Đăng ký service xem chi tiết thông tin nhân viên
builder.Services.AddScoped<
	IStaffDetailService,
	StaffDetailService>();

// Đăng ký service Chủ chung cư xem thông tin quản lý.
builder.Services.AddScoped<
	IManagerProfileQueryService,
	ManagerProfileQueryService>();

//Đăng ký pending review service
builder.Services.AddScoped<
	IPlatformSubscriptionRenewalService,
	PlatformSubscriptionRenewalService>();

//Đăng ký service tạo hóa đơn nháp cho subscription
builder.Services.AddScoped<
	ISubscriptionInvoiceService,
	SubscriptionInvoiceService>();

//Đăng ký service cập nhật trạng thái nghiệp cụ của nhân viên
builder.Services.AddScoped<
	IStaffStatusService,
	StaffStatusService>();

builder.Services.AddScoped<IAttendanceService, AttendanceService>();

//Đăng ký service chức năng Đổi mật khẩu trong Tenant
builder.Services.AddScoped<
	ITenantPasswordChangeService,
	TenantPasswordChangeService>();

builder.Services.AddScoped<
	IPasswordChangeChallengeService,
	PasswordChangeChallengeService>();

// Đăng ký service đọc hóa đơn subscription cho Tenant Admin
builder.Services.AddScoped<
	ITenantSubscriptionInvoiceService,
	TenantSubscriptionInvoiceService>(); 
builder.Services.AddScoped<
	ITenantServiceManagementService,
	TenantServiceManagementService>();

//Đăng ký password generator
builder.Services.AddSingleton<
	ITemporaryPasswordGenerator,
	TemporaryPasswordGenerator>();

//Đăng ký service chức năng xem thông tin chi tiết của chung cư của chủ chung cư
builder.Services.AddScoped<
	ITenantInformationService,
	TenantInformationService>();

//Đăng ky service chức năng Platform Dashboard
builder.Services
	.AddOptions<PlatformDashboardOptions>()
	.Bind(builder.Configuration.GetSection(
		PlatformDashboardOptions.SectionName))
	.Validate(
		x => x.RefreshIntervalMinutes is >= 1 and <= 1440,
		"PlatformDashboard:RefreshIntervalMinutes phải từ 1 đến 1440.")
	.Validate(
		x => x.StaleAfterMinutes >= x.RefreshIntervalMinutes &&
			x.StaleAfterMinutes <= 10080,
		"PlatformDashboard:StaleAfterMinutes phải lớn hơn hoặc bằng " +
		"RefreshIntervalMinutes và không quá 10080.")
	.ValidateOnStart();

builder.Services.AddScoped<
	IPlatformDashboardService,
	PlatformDashboardService>();

var platformDashboardEnabled = builder.Configuration.GetValue<bool>(
	$"{PlatformDashboardOptions.SectionName}:Enabled");

if (platformDashboardEnabled)
{
	builder.Services.AddHostedService<PlatformDashboardRefreshWorker>();
}

// Đăng ký service tạo hoặc tái sử dụng PayOS payment link
builder.Services.AddScoped<
	ITenantSubscriptionPaymentLinkService,
	TenantSubscriptionPaymentLinkService>();

//Đăng ký service update hóa đơn nháp - Draft invoice service
builder.Services.AddScoped<
	ITenantInvoiceDraftUpdateService,
	TenantInvoiceDraftUpdateService>();

//Đăng ký handler
builder.Services.AddScoped<JwtBearerEventsHandler>();

//Đăng ký PlatformAccounts
builder.Services.Configure<PlatformAccountsOptions>(
	builder.Configuration.GetSection(PlatformAccountsOptions.SectionName));

//Đăng ký Jwt
builder.Services
	.AddOptions<JwtOptions>()
	.Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
	.Validate(
		x => !string.IsNullOrWhiteSpace(x.Issuer),
		"Jwt:Issuer không được để trống.")
	.Validate(
		x => !string.IsNullOrWhiteSpace(x.Audience),
		"Jwt:Audience không được để trống.")
	.Validate(
		x => IsValidSigningKey(x.SigningKey),
		"Jwt:SigningKey phải là Base64 hợp lệ và chứa ít nhất 32 byte.")
	.Validate(
		x =>
			x.AccessTokenMinutes is > 0 and <= 60,
		"Jwt:AccessTokenMinutes phải nằm trong khoảng 1 đến 60.")
	.Validate(
		x =>
			x.RefreshTokenDays is >= 1 and <= 365,
		"Jwt:RefreshTokenDays phải nằm trong khoảng 1 đến 365.")
	.ValidateOnStart();

//Đăng ký Authentication
var jwtOptions = builder.Configuration
	.GetRequiredSection(JwtOptions.SectionName)
	.Get<JwtOptions>()
	?? throw new InvalidOperationException("Không tìm thấy cấu hình Jwt.");

if (!IsValidSigningKey(jwtOptions.SigningKey))
{
	throw new InvalidOperationException(
		"Jwt:SigningKey phải là Base64 hợp lệ và chứa ít nhất 32 bytes.");
}

var signingKeyBytes = Convert.FromBase64String(jwtOptions.SigningKey);

builder.Services.AddAuthentication(x =>
{
	x.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
	x.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
	.AddJwtBearer(x =>
	{
		x.MapInboundClaims = false;

		x.EventsType = typeof(JwtBearerEventsHandler);

		x.TokenValidationParameters = new TokenValidationParameters
		{
			ValidateIssuer = true,
			ValidIssuer = jwtOptions.Issuer,

			ValidateAudience = true,
			ValidAudience = jwtOptions.Audience,

			ValidateIssuerSigningKey = true,
			IssuerSigningKey = new SymmetricSecurityKey(signingKeyBytes),

			ValidateLifetime = true,
			RequireExpirationTime = true,
			RequireSignedTokens = true,

			ClockSkew = TimeSpan.Zero,

			NameClaimType = "name",
			RoleClaimType = "role"
		};
	});

//Đăng ký service Auth chức năng Invitation
builder.Services.AddScoped<
	IAuthorizationHandler,
	PermissionAuthorizationHandler>();

builder.Services.AddAuthorization(options =>
{
	options.AddPolicy(
		AuthPolicies.PlatformScope,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"platform");
		});

	options.AddPolicy(
		AuthPolicies.PlatformDashboardRead,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"platform");

			policy.AddRequirements(
				new PermissionRequirement(
					"platform.reports.read"));
		});

	options.AddPolicy(
		AuthPolicies.PlatformTenantRead,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"platform");

			policy.AddRequirements(
				new PermissionRequirement(
					"platform.tenants.read"));
		});

	options.AddPolicy(
		AuthPolicies.PlatformSubscriptionInvoiceRead,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"platform");

			policy.AddRequirements(
				new PermissionRequirement(
					"platform.subscription_invoices.read"));
		});

	options.AddPolicy(
		AuthPolicies.TenantInformationRead,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.tenant_info.read"));
		});

	options.AddPolicy(
		AuthPolicies.TenantPayrollRead,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.payroll_batches.read"));
		});

	options.AddPolicy(
		AuthPolicies.TenantOwnPayrollRead,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.payroll_entries.read_own"));
		});

	options.AddPolicy(
		AuthPolicies.TenantOwnPayrollConfirm,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.payroll_entries.confirm_own"));
		});

	options.AddPolicy(
		AuthPolicies.TenantPayrollApprove,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.payroll_batches.approve"));
		});

	options.AddPolicy(
		AuthPolicies.TenantOperationsDashboardRead,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.operations_dashboard.read"));
		});

	options.AddPolicy(
		AuthPolicies.TenantManagementReportApprove,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.reports.approve"));
		});

	options.AddPolicy(
		AuthPolicies.TenantManagementReportRead,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.reports.read"));
		});

	options.AddPolicy(
		AuthPolicies.TenantManagementReportSubmit,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.reports.submit"));
		});

	options.AddPolicy(
		AuthPolicies.TenantManagementReportCreate,
		policy =>
		{
			policy.RequireAuthenticatedUser();
			policy.RequireClaim(AppClaimTypes.Scope, "tenant");
			policy.AddRequirements(
				new PermissionRequirement("tenant.reports.create"));
		});

	options.AddPolicy(
		AuthPolicies.TenantManagementReportUpdate,
		policy =>
		{
			policy.RequireAuthenticatedUser();
			policy.RequireClaim(AppClaimTypes.Scope, "tenant");
			policy.AddRequirements(
				new PermissionRequirement("tenant.reports.update"));
		});

	options.AddPolicy(
		AuthPolicies.TenantServiceRead,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.services.read"));
		});

	options.AddPolicy(
		AuthPolicies.TenantServiceUpdate,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.services.update"));
		});

	options.AddPolicy(
		AuthPolicies.TenantServiceCreate,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.services.create"));
		});

	options.AddPolicy(
		AuthPolicies.TenantPayrollSubmit,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.payroll_batches.submit"));
		});

	options.AddPolicy(
		AuthPolicies.TenantPayrollIssue,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.payroll_batches.issue"));
		});

	options.AddPolicy(
		AuthPolicies.TenantPayrollUpdate,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.payroll_batches.update"));
		});

	options.AddPolicy(
		AuthPolicies.TenantStaffDetailRead,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.staff.read"));

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.payroll_batches.read"));
		});

	options.AddPolicy(
		AuthPolicies.TenantPayrollCreate,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.payroll_batches.create"));
		});

	options.AddPolicy(
		AuthPolicies.TenantStaffUpdate,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.staff.update"));
		});

	options.AddPolicy(
		AuthPolicies.TenantStaffRead,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.staff.read"));
		});

	options.AddPolicy(
		AuthPolicies.TenantAttendanceQrCreate,
		policy =>
		{
			policy.RequireAuthenticatedUser();
			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");
			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.attendance.qr.create"));
		});

	options.AddPolicy(
		AuthPolicies.TenantAttendanceCheckIn,
		policy =>
		{
			policy.RequireAuthenticatedUser();
			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");
			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.attendance.check_in"));
		});

	options.AddPolicy(
	AuthPolicies.TenantManagerInvitationCreate,
	policy =>
	{
		policy.RequireAuthenticatedUser();
		policy.RequireClaim(
			AppClaimTypes.Scope,
			"tenant");

		policy.AddRequirements(
			new PermissionRequirement(
				"tenant.managers.invite"));
	});

	options.AddPolicy(
		AuthPolicies.TenantManagerProfileRead,
		policy =>
		{
			policy.RequireAuthenticatedUser();
			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.managers.read"));
		});

	options.AddPolicy(
		AuthPolicies.TenantStaffInvitationCreate,
		policy =>
		{
			policy.RequireAuthenticatedUser();
			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.staff.invite"));
		});

	options.AddPolicy(
		AuthPolicies.TenantNotificationRead,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.notifications.read"));
		});

	options.AddPolicy(
		AuthPolicies.TenantComplaintRead,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.complaints.read"));
		});

	options.AddPolicy(
		AuthPolicies.TenantComplaintUpdate,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.complaints.update"));
		});

	options.AddPolicy(
		AuthPolicies.TenantComplaintResolve,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.complaints.resolve"));
		});

	options.AddPolicy(
		AuthPolicies.TenantResidentRead,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.residents.read"));
		});

	options.AddPolicy(
	AuthPolicies.TenantResidentCreateAndInvite,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.residents.create"));

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.residents.invite"));
		});

	options.AddPolicy(
		AuthPolicies.TenantApartmentStatusUpdate,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.apartments.update_status"));
		});

	options.AddPolicy(
		AuthPolicies.TenantContractRead,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.contracts.read"));
		});

	options.AddPolicy(
		AuthPolicies.TenantApartmentUpdate,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.apartments.update"));
		});

	options.AddPolicy(
		AuthPolicies.TenantScope,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");
		});

	options.AddPolicy(
		AuthPolicies.TenantContractImport,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.contracts.import"));
		});

	options.AddPolicy(
		AuthPolicies.PlatformTenantInvitationCreate,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"platform");

			policy.AddRequirements(
				new PermissionRequirement(
					"platform.tenant_invitations.create"));
		});

	options.AddPolicy(
		AuthPolicies.TenantInvoiceCreate,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.invoices.create"));
		});

	options.AddPolicy(
		AuthPolicies.TenantInvoiceUpdate,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.invoices.update"));
		});

	options.AddPolicy(
		AuthPolicies.TenantInvoiceIssue,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.invoices.issue"));
		});
    options.AddPolicy(
        AuthPolicies.TenantInvoiceReadOwn,
        policy =>
        {
            policy.RequireAuthenticatedUser();
            policy.RequireClaim(AppClaimTypes.Scope, "tenant");
            policy.AddRequirements(new PermissionRequirement("tenant.invoices.read_own"));
        });

	options.AddPolicy(
		AuthPolicies.TenantApartmentRead,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.apartments.read"));
		});

	options.AddPolicy(
		AuthPolicies.TenantApartmentCreate,
		policy =>
		{
			policy.RequireAuthenticatedUser();

			policy.RequireClaim(
				AppClaimTypes.Scope,
				"tenant");

			policy.AddRequirements(
				new PermissionRequirement(
					"tenant.apartments.create"));
		});
});

// Đăng ký service tạo căn hộ
builder.Services.AddScoped<
	IApartmentCreateService,
	ApartmentCreateService>();

// Đăng ký service xem danh sách toàn bộ căn hộ
builder.Services.AddScoped<
	IApartmentListService,
	ApartmentListService>();

//Đăng ký service cập nhật thông tin căn hộ
builder.Services.AddScoped<
	IApartmentUpdateService,
	ApartmentUpdateService>();

//Đăng ký service cập nhật trạng thái căn hộ
builder.Services.AddScoped<
	IApartmentStatusService,
	ApartmentStatusService>();

//Đăng ký service chức năng Dashboard tổng quan vận hành chung cư của Chủ chung cư
builder.Services
	.AddOptions<TenantOperationsDashboardOptions>()
	.Bind(builder.Configuration.GetSection(
		TenantOperationsDashboardOptions.SectionName))
	.Validate(
		x => x.RefreshIntervalMinutes is >= 1 and <= 1440,
		"TenantOperationsDashboard:RefreshIntervalMinutes " +
		"phải từ 1 đến 1440.")
	.Validate(
		x =>
			x.StaleAfterMinutes >= x.RefreshIntervalMinutes &&
			x.StaleAfterMinutes <= 10080,
		"TenantOperationsDashboard:StaleAfterMinutes " +
		"phải lớn hơn hoặc bằng RefreshIntervalMinutes.")
	.ValidateOnStart();

builder.Services.AddSingleton<
	TenantDashboardPeriodResolver>();

builder.Services.AddScoped<
	ITenantOperationsDashboardCalculator,
	TenantOperationsDashboardCalculator>();

builder.Services.AddScoped<
	ITenantOperationsDashboardRefreshService,
	TenantOperationsDashboardRefreshService>();

builder.Services.AddScoped<
	ITenantOperationsDashboardService,
	TenantOperationsDashboardService>();

var tenantOperationsDashboardEnabled =
	builder.Configuration.GetValue<bool>(
		$"{TenantOperationsDashboardOptions.SectionName}:Enabled");

if (tenantOperationsDashboardEnabled)
{
	builder.Services.AddHostedService<
		TenantOperationsDashboardRefreshWorker>();
}

//Đăng ký service import hợp đồng
builder.Services
	.AddOptions<ContractStorageOptions>()
	.Bind(builder.Configuration.GetSection(
		ContractStorageOptions.SectionName))
	.Validate(
		x => x.MaxFileSizeBytes > 0,
		"MaxFileSizeBytes phải lớn hơn 0.")
	.ValidateOnStart();

builder.Services.AddScoped<
	IContractFileValidator,
	ContractFileValidator>();

builder.Services.AddScoped<
	IContractFileStorage,
	LocalContractFileStorage>();

builder.Services.AddScoped<
	IContractImportService,
	ContractImportService>();

//Đăng ký service xem danh sách khiếu nại
builder.Services.AddScoped<
	IComplaintListService,
	ComplaintListService>();

//Đăng ký service đọc Contract
builder.Services.AddScoped<
	IContractQueryService,
	ContractQueryService>();

//Đăng ký ConnectionString
var connectionString = builder.Configuration
	.GetConnectionString("DefaultConnection")
	?? throw new InvalidOperationException("The 'DefaultConnection' connectionString is not found.");

//Cấu hình Data Source cho enums
var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);
//Bật tính năng Jsonb
dataSourceBuilder.EnableDynamicJson();
//Map enums
dataSourceBuilder.MapEnum<SubscriptionInvoiceStatus>("platform.subscription_invoice_status");
dataSourceBuilder.MapEnum<SubscriptionRenewalRequestStatus>("platform.subscription_renewal_request_status");
dataSourceBuilder.MapEnum<SubscriptionPaymentAttemptStatus>("platform.subscription_payment_attempt_status");
dataSourceBuilder.MapEnum<SubscriptionStatusEnum>("platform.subscription_status_enum");
dataSourceBuilder.MapEnum<TenantStatusEnum>("platform.tenant_status_enum");
dataSourceBuilder.MapEnum<RoleScopeEnum>("security.role_scope_enum");
dataSourceBuilder.MapEnum<UserStatusEnum>("identity.user_status_enum");
dataSourceBuilder.MapEnum<InvoicePaymentAttemptStatus>("tenant.invoice_payment_attempt_status");
dataSourceBuilder.MapEnum<InvitationStatusEnum>("tenant.invitation_status_enum");
dataSourceBuilder.MapEnum<PayrollStatusEnum>("tenant.payroll_status_enum");
dataSourceBuilder.MapEnum<PayrollDetailStatusEnum>("tenant.payroll_detail_status_enum");
dataSourceBuilder.MapEnum<TenantInvoiceStatus>("tenant.tenant_invoice_status");
dataSourceBuilder.MapEnum<UtilityTypeEnum>("tenant.utility_type_enum");
dataSourceBuilder.MapEnum<VehicleTypeEnum>("tenant.vehicle_type_enum");
dataSourceBuilder.MapEnum<PaymentRequestStatus>("payment.payment_request_status");
dataSourceBuilder.MapEnum<PaymentTransactionStatus>("payment.payment_transaction_status");
dataSourceBuilder.MapEnum<ProcessingStatusEnum>("payment.processing_status_enum");
dataSourceBuilder.MapEnum<ProviderOwnerScope>("payment.provider_owner_scope");
dataSourceBuilder.MapEnum<ApartmentOccupancyStatusEnum>("tenant.apartment_occupancy_status_enum");
dataSourceBuilder.MapEnum<ComplaintStatusEnum>("tenant.complaint_status_enum");
dataSourceBuilder.MapEnum<StaffStatusEnum>("identity.staff_status_enum");
dataSourceBuilder.MapEnum<ServiceKindEnum>("tenant.service_kind_enum");
dataSourceBuilder.MapEnum<ServiceStatusEnum>("tenant.service_status_enum");
dataSourceBuilder.MapEnum<TenantManagementReportStatusEnum>("tenant.tenant_management_report_status_enum");

var dataSource = dataSourceBuilder.Build();

builder.Services.AddDbContext<ApplicationDbContext>(option =>
option.UseNpgsql(dataSource));

builder.Services.AddScoped<
	PlatformPayOSProviderAccountSeeder>();

builder.Services.AddScoped<DbInitializer>();

builder.Services.AddScoped<
	ISubscriptionRenewalReminderProcessor,
	SubscriptionRenewalReminderProcessor>();

var renewalReminderEnabled =
	builder.Configuration.GetValue<bool>(
		$"{SubscriptionRenewalReminderOptions.SectionName}:Enabled");

if (renewalReminderEnabled)
{
	builder.Services.AddHostedService<
		SubscriptionRenewalReminderWorker>();
}

//Đăng ký service cho SubscriptionPlan
builder.Services.AddScoped<ISubscriptionPlanService, SubscriptionPlanService>();
builder.Services.AddHttpContextAccessor();

//Đăng ký service cho Tenant
builder.Services.AddSingleton<
	ITenantIdentityGenerator,
	TenantIdentityGenerator>();

builder.Services.AddScoped<
	ITenantService,
	TenantService>();

builder.Services.AddScoped<
	IPlatformTenantListService,
	PlatformTenantListService>();


builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
	options.AddSecurityDefinition(
		"Bearer",
		new OpenApiSecurityScheme
		{
			Name = "Authorization",
			Type = SecuritySchemeType.Http,
			Scheme = "bearer",
			BearerFormat = "JWT",
			In = ParameterLocation.Header,
			Description =
				"Nhập JWT access token. Không cần nhập tiền tố Bearer."
		});

	options.AddSecurityRequirement(
		new OpenApiSecurityRequirement
		{
			{
				new OpenApiSecurityScheme
				{
					Reference = new OpenApiReference
					{
						Type = ReferenceType.SecurityScheme,
						Id = "Bearer"
					}
				},
				Array.Empty<string>()
			}
		});
});

// Cho phép mở Swagger có chủ đích ở môi trường demo/staging mà không cần
// chuyển toàn bộ ứng dụng sang Development.
var swaggerEnabled = builder.Configuration.GetValue<bool>("Swagger:Enabled");

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
	var initializer =
		scope.ServiceProvider.GetRequiredService<DbInitializer>();

	await initializer.InitializeAsync(
		CancellationToken.None);

	var payOSProviderAccountSeeder =
		scope.ServiceProvider.GetRequiredService<
			PlatformPayOSProviderAccountSeeder>();

	await payOSProviderAccountSeeder.SeedAsync(
		CancellationToken.None);
}

//Gọi seeder
await DataBaseSeeder.SeedPlatformAccountsAsync(
	app.Services,
	CancellationToken.None);

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment() || swaggerEnabled)
{
	app.UseSwagger();
	app.UseSwaggerUI(options =>
	{
		options.SwaggerEndpoint(
			"/swagger/v1/swagger.json",
			"EzCondo API v1");
		options.RoutePrefix = "swagger";
	});
}

app.UseHttpsRedirection();

app.UseCors(ReactCorsPolicy);

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();

static bool IsValidSigningKey(string? value)
{
	if (string.IsNullOrWhiteSpace(value))
	{
		return false;
	}

	try
	{
		return Convert.FromBase64String(value).Length >= 32;
	}
	catch (FormatException)
	{
		return false;
	}
}
