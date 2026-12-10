# EzCondo — Ngữ cảnh hệ thống và quyết định nghiệp vụ

> Cập nhật: 20/11/2026.
> Mục đích: Ngữ cảnh lâu dài để hỗ trợ thiết kế, lập trình, review, kiểm thử và viết tài liệu khóa luận EzCondo.
> Nguồn: Markdown ban đầu, năm sơ đồ phân rã chức năng và các quyết định của chủ dự án trong cuộc trao đổi.
> Tài liệu mô tả yêu cầu và định hướng; không xác nhận các chức năng đã được triển khai trong mã nguồn.

## 1. Thông tin dự án

- **Tên đề tài:** Xây dựng EzCondo – Hệ thống SaaS Multi-tenant quản lý vận hành chung cư đa nền tảng tích hợp AI.
- **Loại dự án:** Khóa luận tốt nghiệp; hệ thống B2B SaaS quản lý vận hành chung cư.
- **Mục tiêu:** Số hóa hoạt động quản lý, vận hành chung cư trên web/mobile; cung cấp quản trị nền tảng SaaS, thanh toán và AI hỗ trợ.
- Không mô tả EzCondo là hệ thống thương mại điện tử hoặc hệ thống mua bán căn hộ.

## 2. Hai scope độc lập

| Scope | Phạm vi | Tác nhân |
|---|---|---|
| `platform` | Nhà cung cấp SaaS EzCondo: tenant, gói dịch vụ, bản quyền/subscription, thanh toán thương mại, hỗ trợ và vận hành nền tảng | Quản trị viên |
| `tenant` | Hoạt động của một chung cư: căn hộ, cư dân, hợp đồng, dịch vụ, hóa đơn, nhân sự, lương, khiếu nại và tài liệu | Chủ chung cư, Quản lý, Nhân viên, Cư dân |

### 2.1. Ràng buộc đã xác lập

1. Platform RBAC và Tenant RBAC là hai hệ phân quyền độc lập; không gộp danh mục hoặc gán quyền chéo scope.
2. Quản trị viên thuộc Platform; các tác nhân còn lại thuộc Tenant.
3. Quản trị viên Platform không mặc nhiên có quyền xem hoặc thao tác dữ liệu nghiệp vụ Tenant, kể cả khi có quyền quản trị cao nhất ở Platform.
4. Quản trị viên chỉ được can thiệp nghiệp vụ của một tenant khi có sự cho phép hoặc yêu cầu hỗ trợ từ Chủ chung cư của tenant cụ thể đó.
5. Sự cho phép/yêu cầu hỗ trợ của tenant A không tạo quyền truy cập tenant B; không được suy diễn thành quyền Tenant thường trực cho Platform.
6. Quản lý hồ sơ SaaS, trạng thái tenant, gói dịch vụ và thanh toán thương mại trong Platform không đồng nghĩa với quyền truy cập dữ liệu vận hành nội bộ của tenant.
7. Báo cáo, giám sát toàn nền tảng không được trở thành đường vòng để truy cập dữ liệu nghiệp vụ Tenant ngoài điều kiện hỗ trợ đã nêu.

### 2.2. Cơ chế hỗ trợ cần thiết kế tiếp

Điều kiện phải có sự cho phép hoặc yêu cầu hỗ trợ của Chủ chung cư đã được chốt. Các chi tiết sau chưa được chốt: cách ghi nhận yêu cầu, danh tính người hỗ trợ, thao tác được phép, thời hạn, thu hồi và cơ chế thực thi tại database.

Định hướng đề xuất: một phiên hoặc bản ghi cấp quyền hỗ trợ gắn với tenant, người hỗ trợ, mục đích, phạm vi và thời hạn; có nhật ký thao tác và khả năng thu hồi. Một ticket hỗ trợ không nên tự động được hiểu là quyền truy cập toàn bộ dữ liệu. Đây là đề xuất thiết kế, không phải chức năng đã triển khai.

## 3. Multi-tenancy và cô lập dữ liệu

1. Mọi dữ liệu nghiệp vụ thuộc chung cư phải có `TenantId`.
2. Mỗi request xử lý nghiệp vụ Tenant chỉ được chạy trong một tenant context xác định.
3. Không tin `TenantId` từ client nếu chưa đối chiếu với membership, quyền và tenant context hiện tại; truy cập hỗ trợ phải có căn cứ cấp quyền tương ứng.
4. Một người thuộc hai tenant có thể có hai bản ghi nghiệp vụ trong cùng bảng với hai `TenantId` khác nhau để giảm độ phức tạp database. Quyết định này không mặc nhiên yêu cầu tạo hai tài khoản đăng nhập Identity.
5. Kiểm tra cô lập dữ liệu ở cả application layer và database layer.
6. PostgreSQL RLS được định hướng dùng với session context như `app.tenant_id` và `app.user_id`.
7. Tenant isolation áp dụng cho API, background job, báo cáo, xuất dữ liệu, truy vấn tài liệu AI và AI tool call.
8. Cùng tenant chưa đủ để được đọc mọi bản ghi: Cư dân còn phải đáp ứng điều kiện liên quan đến dữ liệu cá nhân, căn hộ, hóa đơn, hợp đồng và khiếu nại được phép truy cập.

## 4. Công nghệ

| Thành phần | Công nghệ/định hướng |
|---|---|
| Backend | C# / .NET 8.x; ASP.NET Core Web API 8.x và MVC 8.x |
| Database access | EF Core 8, Fluent API, Code First Migration |
| Database | PostgreSQL, Npgsql |
| Xác thực | ASP.NET Core Identity và JWT |
| Phân quyền | Permission-based RBAC |
| Client | Web; định hướng .NET MAUI/mobile |
| Thanh toán | PayOS .NET SDK |
| AI ban đầu | Google Gemini API |
| AI nâng cao | Vertex AI/AI Agent là hướng phát triển sau |
| Kiểm thử | xUnit |
| Tìm kiếm tài liệu | PostgreSQL `tsvector` và GIN index |

Không tự ý chuyển ví dụ hoặc kiến trúc sang Java/Spring.

## 5. Tác nhân và role

| Tác nhân | Scope | Role code | Trách nhiệm |
|---|---|---|---|
| Quản trị viên | Platform | Chưa chốt mã role | Quản trị và vận hành nền tảng SaaS |
| Chủ chung cư | Tenant | `TENANT_ADMIN` | Quản trị cao nhất trong tenant; phê duyệt nghiệp vụ tài chính được quy định |
| Quản lý | Tenant | `MANAGER` | Quản lý nhân sự, dịch vụ, báo cáo; lập và phát hành nghiệp vụ tài chính sau phê duyệt |
| Nhân viên | Tenant | `STAFF` | Thực hiện nghiệp vụ vận hành theo bộ quyền chung |
| Cư dân | Tenant | `RESIDENT` | Tự phục vụ, giới hạn theo dữ liệu được phép truy cập |

- Chủ chung cư chính là `TENANT_ADMIN`; không tạo thêm một role chủ sở hữu cao hơn role này chỉ vì khác tên gọi.
- Giữ một role `STAFF`; không yêu cầu chia thành role kế toán, lễ tân, kỹ thuật, bảo vệ, buồng phòng hoặc giữ xe.
- Tenant role không phải ASP.NET Identity Role. Role được tạo/copy theo từng tenant và có thể tùy chỉnh độc lập.
- Việc có role chung không loại bỏ kiểm tra dữ liệu sở hữu hoặc điều kiện nghiệp vụ.
- Không suy diễn `HierarchyLevel` thành cơ chế tự động kế thừa mọi permission hoặc bỏ qua quy trình phê duyệt; cơ chế kế thừa cụ thể chưa chốt.

## 6. Chức năng Platform — Quản trị viên

### 6.1. Quản lý chung cư/tenant

- Khởi tạo hồ sơ chung cư; nhập đại diện pháp lý, cấp mã và slug, cập nhật liên hệ.
- Thiết lập thời gian dùng thử.
- Khi tạo tenant, Quản trị viên chọn một gói dịch vụ đang khả dụng làm gói dùng thử theo thông tin đã thống nhất với Chủ chung cư; backend tạo subscription trạng thái `Trial` cho gói đó. Thời hạn trial là chính sách cố định 30 ngày, client không được tự chọn ngày kết thúc.
- Kích hoạt, tạm ngưng và khôi phục tenant.
- Xem lịch sử trạng thái tenant.
- Mời Tenant Admin.

### 6.2. Bản quyền sử dụng và chính sách thương mại

- Theo dõi bản quyền/subscription; hủy bản quyền, xem lịch sử và gửi thông báo gia hạn.
- Tạo gói, cấu hình thông tin gói, ngừng kinh doanh gói.
- Xem tenant đang sử dụng từng gói.

### 6.3. Thanh toán thương mại SaaS

- Tra cứu theo tenant, hợp đồng hoặc kỳ thanh toán.
- Xử lý thanh toán thất bại; hoàn tiền hoặc hủy giao dịch thuộc Platform.
- Theo dõi công nợ; gửi nhắc nhở thanh toán.
- Xuất báo cáo doanh thu.

Phạm vi được chủ dự án chọn để triển khai theo từng vertical slice trong Sprint 1:

1. Tạo, cập nhật, xóa mềm và phát hành hóa đơn subscription của tenant. Hóa đơn đã phát hành không có chức năng hủy trong phạm vi đã chốt.
2. Tạo và quản lý link/QR thanh toán PayOS.
3. Nhận webhook PayOS, xác minh và ghi nhận tiền vào hóa đơn/subscription.
4. Báo cáo tổng hợp đơn giản được gộp vào chức năng “Thống kê doanh thu”, thuộc nhóm “Thống kê nền tảng” và sẽ xây dựng sau.

Ưu tiên tận dụng các bảng `subscription_invoices`, `subscription_payment_attempts`, `subscription_payment_allocations`, `provider_accounts`, `payment_requests`, `payment_transactions` và `webhook_events` hiện có; hạn chế tối đa phát sinh bảng mới. Bộ bốn bảng trong `docs/proposals/platform-payments` là proposal cũ, không tự động được tích hợp nếu trùng trách nhiệm với model hiện tại.

Thanh toán thương mại là quan hệ giữa nhà cung cấp EzCondo và khách hàng tenant. Quyền xử lý giao dịch Platform không tạo quyền xử lý hóa đơn hoặc tiền lương nội bộ của Tenant. Quy trình phê duyệt hoàn tiền Platform chưa được chốt.

#### Luồng gia hạn subscription đã chốt

- Thời hạn subscription dùng quy ước nửa mở `[StartsAt, EndsAt)`: có hiệu lực từ `StartsAt` và hết hiệu lực tại `EndsAt`. Kỳ kế tiếp bắt đầu đúng bằng `EndsAt` của kỳ hiện tại.
- Thanh toán lần đầu trong trial không cắt ngắn trial; kỳ trả phí bắt đầu khi trial kết thúc. Thanh toán gia hạn không cắt ngắn kỳ đang dùng; kỳ mới bắt đầu khi kỳ hiện tại kết thúc.
- Trial 30 ngày được nhắc gia hạn trước 7 ngày. Subscription trả phí được nhắc trước một tháng theo lịch bằng `EndsAt.AddMonths(-1)`.
- Worker tạo yêu cầu gia hạn chạy một lượt khi backend khởi động và sau đó mỗi 6 giờ; dùng cửa sổ catch-up thay vì chỉ so sánh đúng ngày nhắc, đồng thời dựa vào unique constraint để bảo đảm idempotent.
- Worker chỉ xử lý cặp trạng thái đồng bộ `Tenant Trial + Subscription Trial` và `Tenant Active + Subscription Active`; tenant `Suspended` không được tạo yêu cầu. Trạng thái tenant/subscription không đồng bộ phải được bỏ qua và ghi warning, không tự sửa.
- Yêu cầu gia hạn vẫn được tạo nếu tenant chưa có Tenant Admin hoạt động để sự kiện không bị mất; worker ghi warning để Platform có thể theo dõi. Giai đoạn đầu không gửi email hoặc SignalR, bản ghi renewal request chính là thông báo bền vững trên dashboard.
- Ngày nghiệp vụ của subscription/reminder dùng UTC+7. Tenant mới phải tính `StartsAt`/`EndsAt` theo ngày Việt Nam, không dùng trực tiếp ngày UTC.
- Tenant Admin chọn một `SubscriptionPlanId` đang khả dụng; billing cycle và giá được backend lấy từ plan. Client không gửi giá được tin cậy.
- Cần một workflow/yêu cầu gia hạn bền vững để lưu quyết định của Tenant Admin, snapshot plan/giá/kỳ, trạng thái Platform review, invoice liên quan và trạng thái chờ kích hoạt. Ưu tiên một bảng `platform.subscription_renewal_requests`, không tạo thêm bảng notification chung chỉ cho luồng này.
- Tenant Admin xác nhận chỉ tạo đề xuất có snapshot. Platform Admin xác nhận mới tạo hóa đơn nháp với audit Platform Admin thật; thao tác phát hành/gửi hóa đơn là bước riêng.
- Webhook thanh toán thành công ghi nhận hóa đơn đã trả và yêu cầu ở trạng thái chờ kích hoạt; background worker kích hoạt subscription đúng `BillingPeriodFrom`.
- Hóa đơn renewal dùng vòng đời nghiệp vụ tối giản `Draft -> Issued -> Paid`. Platform Admin chỉ được phát hành hóa đơn `Draft` chưa xóa mềm; thao tác phát hành ghi nhận người/thời điểm phát hành và đồng thời chuyển renewal từ `InvoiceDraftCreated` sang `InvoiceIssued`. Hóa đơn đã phát hành không được thu hồi, hủy hoặc sửa dữ liệu thương mại.
- Hóa đơn renewal nháp không được sửa gói, giá, currency, chu kỳ hoặc kỳ thanh toán vì đây là snapshot Tenant Admin đã xác nhận. Nếu draft sai, Platform Admin chỉ được xóa mềm; trong cùng giao dịch phải gỡ liên kết invoice, xóa audit review tương ứng và đưa renewal về `AwaitingPlatformReview` để xử lý lại. Nếu cần đổi lựa chọn thương mại thì Tenant Admin phải xác nhận lại.
- Thông báo thanh toán trên UI giai đoạn đầu được suy ra từ hóa đơn `Issued` chưa thanh toán đủ, không tạo bảng notification riêng. Endpoint Tenant trả dữ liệu hành động cần thực hiện, hạn thanh toán và nút thanh toán; thông báo tự biến mất khi invoice `Paid`.
- Tenant Admin bấm Thanh toán chỉ khởi tạo hoặc lấy lại PayOS payment link/QR cho số tiền còn thiếu; không tự động trừ tiền và backend không đọc/kiểm tra được số dư tài khoản người trả. Tài khoản/kênh PayOS nhận tiền thuộc Platform. Chỉ webhook PayOS đã xác minh mới được ghi nhận tiền và chuyển invoice sang `Paid` khi `PaidAmount >= TotalAmount`.
- Để tối giản trạng thái invoice, thanh toán thiếu không chuyển invoice sang `PartiallyPaid`: invoice vẫn `Issued`, còn `PaidAmount` và trạng thái `Underpaid` của payment request phản ánh số tiền đã nhận/còn thiếu. Quá hạn được suy ra từ `Status == Issued && DueAt <= now`, không bắt buộc chuyển invoice sang `OverDue`. Các enum `PartiallyPaid`, `OverDue`, `Cancelled` hiện hữu được giữ để tương thích database nhưng service của luồng renewal không tạo các chuyển trạng thái đó.
- Hủy hoặc hết hạn PayOS payment link không hủy invoice. Tenant Admin có thể tạo payment link mới cho invoice vẫn `Issued` và còn nợ.
- Nếu Tenant Admin từ chối gia hạn, hệ thống nhắc hết hạn theo cấu hình lifecycle và đến thời điểm kết thúc sẽ chuyển tenant sang trạng thái `Expired`, xóa mềm các entity tenant hỗ trợ soft delete, vô hiệu token và từ chối đăng nhập; migration bổ sung enum/cột lifecycle phải được áp dụng trước khi phát hành.
- `Expired` được định hướng là hết quyền sử dụng và có thể phục hồi/gia hạn lại, khác với `Closed` mang tính đóng vĩnh viễn.

### 6.4. Hỗ trợ và sự cố

- Xem yêu cầu hỗ trợ, trao đổi với tenant, cập nhật trạng thái và ghi phương án xử lý.
- Xem sự cố hệ thống, chỉ định Admin xử lý, cập nhật tiến độ, xem lịch sử.
- Đưa hệ thống vào chế độ bảo trì và thông báo tenant bị ảnh hưởng.
- Nếu việc hỗ trợ cần truy cập nghiệp vụ Tenant thì áp dụng điều kiện tại mục 2.

### 6.5. Giám sát và báo cáo toàn nền tảng

- Giám sát tenant mất kết nối/lỗi, bản quyền sắp hết hạn, email/SMS thất bại, import thất bại, đăng nhập bất thường, OTP quá nhiều, API lỗi, ticket quá hạn, sự cố tồn đọng và job nền thất bại.
- Dashboard: số tenant theo trạng thái, bản quyền sắp hết hạn, doanh thu theo thời gian/gói, tỷ lệ gia hạn, người dùng hoạt động, ticket và tỷ lệ xử lý đúng hạn, sự cố theo mức độ, đăng nhập thất bại, lượng OTP/email và mức dùng tài nguyên theo tenant.
- Các chỉ số vận hành không mặc nhiên cho phép mở nội dung hồ sơ, hợp đồng, hóa đơn, bảng lương hoặc tài liệu nội bộ Tenant.
- Liên hệ mua bán/kinh doanh là chức năng nêu trong Markdown ban đầu nhưng chưa được phân rã chi tiết trong các sơ đồ đã cung cấp.

## 7. Chức năng Tenant — Chủ chung cư

- Xem báo cáo lợi nhuận, thống kê nhân viên, biến động nhân khẩu và tình trạng cơ sở hạ tầng.
- Xem và cấu hình thông tin chung cư.
- Thiết lập nội quy và quản lý tài liệu pháp lý.
- Cập nhật quyền nhân sự cấp cao; đóng băng/mở quyền Quản lý.
- Phê duyệt thanh toán lương và hoàn tiền Tenant do Quản lý trình.
- Cho phép hoặc yêu cầu Platform hỗ trợ trong tenant của mình.
- AI hỗ trợ nâng cao; sơ đồ ghi chú tính năng Premium.

### 7.1. Quản lý nhân sự cấp cao

- Chủ chung cư được tạo hồ sơ và mời một Quản lý trong chính tenant; role đích luôn do backend suy ra là `MANAGER`.
- Mỗi tenant chỉ được có một Quản lý hoạt động. Kiểm tra phải áp dụng cho cả Quản lý đã kích hoạt và lời mời Quản lý đang chờ xử lý.
- Không xây dựng chức năng danh sách nhiều Quản lý trong phạm vi hiện tại; giao diện chỉ cần xem chi tiết Quản lý duy nhất.
- Trạng thái công việc của Quản lý dùng lại `User.StaffStatus`/`StaffStatusEnum` để biểu diễn `Working` hoặc `Resigned`; trường này không tự động thu hồi invitation, khóa tài khoản hoặc thu hồi role.
- Vì mục tiêu demo khóa luận, email mời Quản lý sẽ hiển thị email đăng nhập và mật khẩu tạm; mật khẩu phải được lưu trong database dưới dạng hash, không lưu plaintext. Sau lần đăng nhập đầu tiên, hệ thống phải yêu cầu đổi mật khẩu; không đặt thời hạn cho mật khẩu tạm trong phạm vi demo. Luồng đã chốt là tài khoản được kích hoạt ngay với role `MANAGER`, không chờ link invitation để tự đặt mật khẩu.
- Invitation của Quản lý không hết hạn theo nghiệp vụ đã chốt. Đây là ngoại lệ so với thời hạn token 48 giờ của các invitation thông thường.
- Luồng mời `MANAGER -> STAFF` và `STAFF -> RESIDENT` hiện vẫn dùng thiết kế invitation cũ; sau khi hoàn thiện luồng Quản lý phải quay lại đánh giá và đồng bộ cơ chế mật khẩu tạm/đổi mật khẩu lần đầu nếu chủ dự án vẫn muốn áp dụng thống nhất.

## 8. Chức năng Tenant — Quản lý

- Tra cứu thông tin nhân viên; cập nhật vai trò nhân viên.
- Tạo, tra cứu và thu hồi lời mời nhân sự.
- Tạo kỳ lương; lập nháp thanh toán lương, trình Chủ chung cư duyệt và phát hành sau khi được duyệt.
- Lập nháp hoàn tiền thuộc Tenant, trình Chủ chung cư duyệt và phát hành sau khi được duyệt.
- Báo cáo lại Chủ chung cư sau khi thay đổi vai trò nhân viên; không yêu cầu phê duyệt trước thao tác này.
- Xem báo cáo tài chính tháng/quý/năm, thống kê nhân viên, biến động nhân khẩu và cơ sở hạ tầng.
- Thêm, cập nhật dịch vụ; xem lịch sử thay đổi đơn giá.
- Markdown ban đầu còn nêu AI hỗ trợ công việc và báo cáo tình trạng khai thác căn hộ/vận hành, xử lý sự cố. Các chức năng này chưa được phân rã đầy đủ trong sơ đồ Quản lý; không mặc nhiên loại bỏ chỉ vì sơ đồ chưa thể hiện.

Quyền đổi vai trò nhân viên không được suy diễn thành quyền thay đổi Chủ chung cư hoặc tự nâng quyền Quản lý. Chi tiết giới hạn gán role và hình thức báo cáo sau thay đổi còn cần thiết kế.

## 9. Chức năng Tenant — Nhân viên

### 9.1. Truy cập nội bộ

- Tra cứu bảng lương.
- AI hướng dẫn quy trình làm việc.
- Phạm vi bảng lương được xem (cá nhân hay rộng hơn) chưa được chốt; không mặc nhiên cho mọi STAFF xem lương của toàn bộ nhân sự.

### 9.2. Hóa đơn và căn hộ

- Cập nhật hóa đơn; gửi thông báo hóa đơn; AI gắn cờ bất thường.
- Tra cứu và cập nhật thông tin căn hộ.
- Sơ đồ ghi chú cập nhật/gia hạn hợp đồng; cần thể hiện thành nghiệp vụ hợp đồng khi thiết kế chi tiết.

### 9.3. Cư dân và hợp đồng

- Nhập và đối soát dữ liệu cư dân.
- Gửi email kích hoạt tài khoản và xem danh sách email đã gửi.
- Import và xem hợp đồng căn hộ.

### 9.4. Dịch vụ và khiếu nại

- Tra cứu dịch vụ, xem dịch vụ căn hộ đang sử dụng.
- Hủy/tạm ngưng dịch vụ cho căn hộ.
- Xem khiếu nại dịch vụ.
- Tiếp nhận, xem danh sách và cập nhật tiến độ xử lý khiếu nại chung cư.

## 10. Chức năng Tenant — Cư dân

- Tra cứu và thanh toán hóa đơn được phép thanh toán.
- Xem hồ sơ cá nhân; đổi mật khẩu.
- Xem hợp đồng và thông tin căn hộ được phép truy cập.
- AI hỏi đáp.
- Tạo khiếu nại, theo dõi và xem lịch sử khiếu nại.
- Sơ đồ chưa nêu sửa hồ sơ cá nhân; không tự hiểu “quản lý thông tin cá nhân” là quyền sửa mọi trường hồ sơ.

Quan hệ chính xác giữa cư dân, căn hộ, người ở và bên đứng tên hợp đồng cần được thiết kế để kiểm tra quyền truy cập bản ghi; không chỉ dựa trên cùng `TenantId`.

## 11. Quy trình thanh toán lương và hoàn tiền Tenant

### 11.1. Quyết định đã chốt

1. Quản lý được phép lập bản nháp thanh toán lương và hoàn tiền.
2. Quản lý gửi bản nháp cho Chủ chung cư phê duyệt.
3. Quản lý chỉ được phát hành sau khi Chủ chung cư phê duyệt.
4. Chủ chung cư phê duyệt theo vai trò `TENANT_ADMIN`.
5. Các nghiệp vụ này thuộc Tenant, độc lập với xử lý giao dịch SaaS trong Platform.

### 11.2. Mô hình trạng thái đề xuất để triển khai

```text
Draft -> PendingApproval -> Approved -> Issued
                        -> Rejected -> chỉnh sửa và trình duyệt lại
```

- Các tên trạng thái và cách xử lý từ chối là đề xuất kỹ thuật; chưa xác nhận enum hoặc thiết kế database hiện có.
- Permission, trạng thái hợp lệ, tenant context và dữ liệu được duyệt đều cần được kiểm tra tại server.
- Đề xuất: sửa nội dung tài chính sau phê duyệt phải trình duyệt lại; lưu người lập, người duyệt, người phát hành và phiên bản/nội dung được duyệt.
- `Issued` chỉ thể hiện phát hành; không tự đồng nghĩa với giao dịch thanh toán thành công. Trạng thái xử lý của cổng thanh toán cần thiết kế riêng.

## 12. Permission-based RBAC

### 12.1. Nguyên tắc danh mục và seed

- Permission biểu diễn một khả năng nghiệp vụ có thể cấp/thu hồi riêng.
- `PermissionSeed(Code, Description)` là danh mục permission.
- `TenantRoleSeed(Code, Name, HierarchyLevel, PermissionCodes)` là role mẫu và danh sách quyền.
- Mọi code trong `TenantRoleSeed.PermissionCodes` phải tồn tại trong `TenantPermissions`.
- `TenantPermissions` có thể chứa permission chưa được role mặc định sử dụng để phục vụ mở rộng.
- Platform và Tenant có danh mục riêng; không gán chéo scope.
- Quy ước chung: `<scope>.<resource>.<action>`, ví dụ `tenant.invoices.read`, `platform.subscriptions.manage`.
- Không dùng một quyền `manage` bao trùm lập nháp, duyệt và phát hành khi các thao tác do các tác nhân khác nhau thực hiện.
- Permission không thay thế tenant isolation, kiểm tra quyền sở hữu, trạng thái nghiệp vụ hoặc quyền lợi gói SaaS.
- `HierarchyLevel` không được dùng một mình để cho phép gán role vượt thẩm quyền hoặc bỏ qua phê duyệt.

### 12.2. Nhóm quyền phải được bao phủ

| Scope | Nhóm tài nguyên/nghiệp vụ |
|---|---|
| Platform | Hồ sơ và trạng thái tenant; lời mời Tenant Admin |
| Platform | Subscription/bản quyền, gói dịch vụ và chính sách thương mại |
| Platform | Thanh toán SaaS, hoàn tiền/hủy giao dịch, công nợ và nhắc thanh toán |
| Platform | Yêu cầu hỗ trợ, sự cố, bảo trì, thông báo ảnh hưởng |
| Platform | Giám sát, dashboard và báo cáo nền tảng |
| Tenant | Thông tin chung cư, nội quy, tài liệu pháp lý |
| Tenant | Nhân sự, lời mời, gán vai trò, quyền nhân sự cấp cao |
| Tenant | Kỳ lương và thanh toán lương theo quy trình phê duyệt |
| Tenant | Căn hộ, cư dân, hợp đồng, import và gia hạn |
| Tenant | Hóa đơn, thanh toán cư dân, thông báo và hoàn tiền Tenant |
| Tenant | Danh mục dịch vụ, lịch sử giá và dịch vụ căn hộ |
| Tenant | Khiếu nại và tiến độ xử lý |
| Tenant | Báo cáo tài chính, lợi nhuận, nhân sự, nhân khẩu, khai thác và hạ tầng |
| Tenant | Hồ sơ cá nhân, dữ liệu tự phục vụ và AI |
| Tenant/Platform hỗ trợ | Điều kiện cho phép hỗ trợ tenant cụ thể; không gán chéo danh mục RBAC |

### 12.3. Mã quyền tài chính đề xuất

Các mã dưới đây là đề xuất thống nhất để thiết kế tiếp, chưa phải danh mục seed đã xác nhận tồn tại trong mã nguồn.

| Nhóm | Actions | Role thực hiện theo nghiệp vụ |
|---|---|---|
| `tenant.payroll_batches.*` | `read`, `create`, `update`, `submit`, `issue` | Quản lý; quyền đọc của Chủ chung cư phục vụ phê duyệt |
| `tenant.payroll_batches.*` | `approve`, `reject` | Chủ chung cư |
| `tenant.refunds.*` | `read`, `create`, `update`, `submit`, `issue` | Quản lý; quyền đọc của Chủ chung cư phục vụ phê duyệt |
| `tenant.refunds.*` | `approve`, `reject` | Chủ chung cư |

`*` ở đây là cách viết gọn bảng, không quy định hỗ trợ wildcard trong hệ thống. Quyền `reject` và mô hình hồ sơ thanh toán cụ thể vẫn thuộc phần đề xuất thiết kế.

Các mã như `tenant.payments.reconcile` hoặc `tenant.resident.tickets.create` từng xuất hiện dưới dạng ví dụ. Không vì vậy mà coi mọi nghiệp vụ đối soát thanh toán đã được chốt, hoặc tự đổi tên permission đã lưu trong database. Cần kiểm tra code/seed và thống nhất tên trước khi thay đổi.

## 13. AI và quyền truy cập

- Cư dân: hỏi đáp trong phạm vi được phép.
- Nhân viên: quy trình làm việc và hỗ trợ phát hiện bất thường hóa đơn.
- Quản lý: AI hỗ trợ công việc theo mô tả ban đầu; cần phân rã chi tiết tiếp.
- Chủ chung cư: AI hỗ trợ nâng cao, được định hướng Premium.
- AI không được mở rộng quyền của người sử dụng. Truy xuất tài liệu và tool call phải giữ tenant context và kiểm tra quyền trên dữ liệu/hành động.
- Không mặc nhiên cho AI thực hiện thanh toán, phê duyệt, phát hành hoặc thay đổi role vì có quyền hỏi đáp.
- Kiểm tra quyền lợi gói và permission người dùng là hai điều kiện riêng khi áp dụng tính năng Premium; chi tiết entitlement cần thiết kế tiếp.

## 14. Những điểm chưa chốt

Các điểm này không thay đổi những quyết định đã chốt; chỉ yêu cầu làm rõ khi xây dựng chức năng liên quan.

- Danh mục permission đầy đủ, tên code chính thức và ma trận gán quyền mặc định cho các role.
- Cơ chế hỗ trợ Tenant của Platform: cấp quyền, phạm vi, thời hạn, thu hồi, audit và thực thi RLS.
- Quy trình hoàn tiền giao dịch thương mại Platform.
- Phạm vi tra cứu bảng lương của STAFF.
- Giới hạn gán role của Quản lý và cơ chế báo cáo sau thay đổi vai trò.
- Quan hệ dữ liệu xác định hóa đơn, hợp đồng, căn hộ mà từng Cư dân được truy cập.
- Những chức năng chưa phân rã đầy đủ: liên hệ kinh doanh; AI Quản lý; khai thác căn hộ; ghi nhận hạ tầng/sự cố để lập báo cáo.
- Thao tác tạo/phát hành/hủy hóa đơn, chi tiết vòng đời hợp đồng, đăng ký/khôi phục dịch vụ và kết thúc khiếu nại chưa đủ thông tin để tự bổ sung thành yêu cầu đã chốt.
- Các mốc thời gian hiệu lực giá dịch vụ, nội dung bản duyệt và kết quả giao dịch thanh toán.

## 15. Nguyên tắc sử dụng tài liệu khi hỗ trợ dự án

- Dùng tài liệu này làm ngữ cảnh nghiệp vụ chung; ưu tiên quyết định mới được chủ dự án xác nhận rõ ràng nếu có thay đổi.
- Phân biệt yêu cầu đã chốt, đề xuất thiết kế và trạng thái triển khai thực tế.
- Không tự mở rộng quyền, thêm tác nhân hoặc thay đổi scope dựa trên chức danh quản trị.
- Không chia STAFF theo phòng ban nếu chưa có yêu cầu mới.
- Khi tài liệu và code khác nhau, nêu chênh lệch và đối chiếu yêu cầu hiện tại; không khẳng định code đã đáp ứng tài liệu khi chưa kiểm tra.
- Khi thay đổi nghiệp vụ được xác nhận, cập nhật tài liệu này để duy trì ngữ cảnh lâu dài.

## 16. Nguồn tham chiếu

- Markdown “EzCondo — AI Project Context” do chủ dự án cung cấp.
- Năm sơ đồ: `Nhân viên.drawio`, `Quản lý.drawio`, `Quản trị viên.drawio`, `Chủ chung cư.drawio`, `Cư Dân.drawio`.
- Đường dẫn sơ đồ tại thời điểm đọc: `G:/My Drive/MyData/DuyTanUniversity/Khoa_Luan_Tot_Nghiep/KLTN2/Sơ đồ/`.
- Các quyết định trong cuộc trao đổi: STAFF chung; Chủ chung cư = TENANT_ADMIN; Quản lý lập/trình/phát hành tài chính sau phê duyệt; đổi vai trò nhân viên rồi báo cáo; hai scope độc lập và Platform chỉ can thiệp Tenant khi Chủ chung cư cho phép/yêu cầu hỗ trợ.

Nội dung chức năng từ các sơ đồ đã được tổng hợp ở đây để giảm phụ thuộc vào đường dẫn nguồn bên ngoài repository.

## 17. Quyết định triển khai SmarterASP.NET

Ngày 11/11/2026, chủ dự án chọn SmarterASP.NET làm Windows hosting/IIS dự kiến cho EzCondo. Source chính cần triển khai là `EzCondo_Integration`; project backend cần publish là `EzCondo.BackEndServer` (.NET 8, EF Core 8, Npgsql/PostgreSQL).

Giai đoạn đầu chỉ nhằm đưa Swagger và các chức năng đã xây dựng lên môi trường demo/staging để kiểm tra. Giữ environment là `Production`, bật Swagger bằng một cờ cấu hình riêng, dùng PostgreSQL do hosting cấp, Web Deploy từ Visual Studio 2022, secret qua biến môi trường và HTTPS bằng Managed Let's Encrypt. Ưu tiên kiểm tra bằng temporary URL trước khi gắn `api-dev.<domain>`.

Đây không phải xác nhận hệ thống sẵn sàng production. Authentication/authorization, login/logout và permission policy vẫn đang được chủ dự án hoãn; endpoint Platform chưa an toàn để phát hành công khai cho đến khi hoàn thiện và retest. Chi tiết thao tác, biến môi trường, kiểm tra và xử lý lỗi nằm trong `docs/SMARTERASP_DEPLOYMENT.md`.

### Quy tắc Tenant Admin đầu tiên

- Mỗi tenant chỉ được có tối đa một tài khoản `TENANT_ADMIN` đang hoạt động hoặc một lời mời `TENANT_ADMIN` còn hiệu lực.
- Platform Admin tạo tài khoản Tenant Admin từ giao diện; không cấu hình tài khoản này trong source code hoặc `appsettings`.
- Tài khoản được tạo ban đầu với trạng thái `Inviting`, chưa có mật khẩu và chưa được gán role hoạt động.
- Người nhận tự thiết lập mật khẩu khi chấp nhận lời mời.
- Role `TENANT_ADMIN` chỉ được gán sau khi lời mời được chấp nhận thành công.
- Không được tạo lời mời mới nếu tenant đã có `TENANT_ADMIN` hoạt động hoặc lời mời Tenant Admin chưa hết hạn/chưa bị thu hồi.
- Việc thay thế Chủ chung cư phải thông qua luồng thu hồi, hết hạn hoặc chuyển quyền riêng; không tự động tạo Tenant Admin thứ hai.

### Quy tắc lời mời tài khoản qua email

#### Ma trận tác nhân được phép mời

| Người gửi lời mời | Scope | Đối tượng duy nhất được mời |
|---|---|---|
| Quản trị viên Platform | `platform` | `TENANT_ADMIN` của tenant được chọn |
| `TENANT_ADMIN` | `tenant` | `MANAGER` trong chính tenant đó |
| `MANAGER` | `tenant` | `STAFF` trong chính tenant đó |
| `STAFF` | `tenant` | `RESIDENT` trong chính tenant đó |
| `RESIDENT` | `tenant` | Không được mời tài khoản |

- Chỉ luồng `Platform -> TENANT_ADMIN` được đi từ scope Platform sang scope Tenant. Quản trị viên Platform không được mời trực tiếp `MANAGER`, `STAFF` hoặc `RESIDENT`.
- Các lời mời trong scope Tenant phải giữ nguyên `TenantId`; người gửi không được mời người dùng vào tenant khác.
- Mỗi tenant chỉ có một `TENANT_ADMIN` và tối đa một Quản lý hoạt động với role `MANAGER`. Các role `STAFF` và `RESIDENT` vẫn có thể có nhiều người.
- Role đích được backend suy ra từ loại endpoint/người gửi; không nhận và tin `RoleCode` do client tùy ý gửi.
- Ma trận trên là ràng buộc nghiệp vụ nhạy cảm, phải kiểm tra tại service cùng với permission và tenant context; không chỉ dựa vào việc ẩn nút trên UI hoặc permission mặc định trong seed.

#### Vòng đời lời mời và token

- Email đã gửi có thể tiếp tục nằm trong hộp thư và bản ghi invitation được giữ để audit, nhưng token thiết lập mật khẩu không được có hiệu lực vĩnh viễn.
- Token phải được tạo bằng bộ sinh số ngẫu nhiên mật mã, chỉ lưu hash trong database, chỉ dùng một lần và có thời hạn. Mốc khởi đầu thống nhất là 48 giờ; về sau có thể cấu hình thời hạn riêng theo loại tác nhân nếu có yêu cầu nghiệp vụ.
- Một invitation đang ở `PendingDelivery` hoặc `Sent` là invitation đang hoạt động. Không được tạo invitation hoạt động thứ hai cho cùng đối tượng và cùng mục đích.
- Cho phép người có thẩm quyền gửi lại cùng luồng sau thời gian chờ khi email thất lạc hoặc token hết hạn. Gửi lại phải sinh token mới, thay hash và thời hạn, đồng thời vô hiệu token cũ; không gửi lại token cũ và không tự động gửi dồn dập.
- Invitation phải thất bại khi đã `Accepted`, `Revoked`, `Expired`, bị xóa mềm, sai tenant, sai người nhận hoặc token/hash không khớp.
- `Sent` chỉ có nghĩa SMTP đã chấp nhận thông điệp để chuyển tiếp, không chứng minh email đã vào hộp thư. Trạng thái nghiệp vụ invitation phải được phân biệt với dữ liệu giao nhận email như `EmailSentAt`, `LastEmailAttemptAt`, số lần thử và mã lỗi.
- Khi chấp nhận, backend kiểm tra token và trạng thái, thiết lập mật khẩu qua ASP.NET Core Identity, xác nhận email, kích hoạt tài khoản, gán đúng role đích và đánh dấu `Accepted` trong một giao dịch nhất quán. Client không được quyết định role được gán.

- Email là trường bắt buộc đối với tài khoản User thuộc Tenant. Email được dùng làm định danh liên hệ khi tạo tài khoản, gửi lời mời và kích hoạt tài khoản; backend phải từ chối dữ liệu thiếu email thay vì coi email là tùy chọn.

#### Kênh nhận lời mời

- `TENANT_ADMIN` và `MANAGER` thiết lập mật khẩu trên web portal.
- `STAFF` và `RESIDENT` thiết lập mật khẩu trên ứng dụng mobile. Email của hai tác nhân này phải có liên kết tải ứng dụng chính thức, hướng dẫn cài/mở ứng dụng trước, sau đó mở liên kết thiết lập mật khẩu.
- Liên kết mobile định hướng dùng HTTPS Universal Links/App Links đã xác minh domain, có trang web fallback khi chưa cài ứng dụng; không chỉ dùng custom URL scheme.
- Cùng một hạ tầng gửi email nhưng template và đích liên kết được chọn theo loại người nhận. Không hard-code toàn bộ hệ thống vào phương thức chỉ dành cho Tenant Admin.

## 18. Backlog bắt buộc trước khi kết thúc Sprint 1

Sprint 1 tập trung vào các chức năng của Quản trị viên Platform. Chủ dự án xác nhận tạm hoãn các hạng mục dưới đây để tiếp tục xây dựng nhóm chức năng Platform Admin, nhưng phải chủ động nhắc lại và hoàn thiện hoặc chốt kế hoạch xử lý trước khi xác nhận Sprint 1 hoàn thành:

1. Xây dựng chức năng đổi mật khẩu an toàn bằng ASP.NET Core Identity (`UserManager.ChangePasswordAsync`); không cập nhật trực tiếp `password_hash` trong database.
2. Bổ sung endpoint logout cho Tenant dùng chung cơ chế `LogoutAllAsync`; hiện source mới có endpoint logout cho Platform.
3. Bổ sung chức năng thu hồi invitation.
4. Bổ sung chức năng gửi lại invitation bằng token mới, thay hash và thời hạn, đồng thời vô hiệu token cũ.
5. Bổ sung cơ chế chuyển invitation hết hạn sang `Expired`, gồm cả chiến lược xử lý theo request hoặc background job phù hợp.
6. Hoàn thiện permission-based authorization và thực thi permission `platform.tenant_invitations.create` thay vì chỉ kiểm tra Platform scope.
7. Xây dựng giao diện `/accept-invitation` để đọc token từ URL fragment, thiết lập mật khẩu và điều hướng sang Tenant Login.

Không mô tả luồng invitation, authentication/authorization hoặc Sprint 1 là hoàn tất đầy đủ khi các hạng mục liên quan ở trên chưa được xử lý hoặc chưa có quyết định hoãn tiếp theo được chủ dự án xác nhận.

## 19. Quyết định bổ sung sau khi rà soát Sprint 1

- Luồng gia hạn subscription cần bổ sung trường hợp Tenant Admin từ chối gia hạn. Từ chối thể hiện ý định rút khỏi hệ thống khi kỳ subscription hiện tại kết thúc; không được hiểu là hủy ngay kỳ đang còn hiệu lực. Luồng trạng thái, thời điểm hết quyền sử dụng và khả năng khôi phục/gia hạn lại cần được thiết kế riêng.
- Luồng đổi mật khẩu Tenant và endpoint logout Tenant được xác nhận chuyển sang Sprint 2. Không coi hai chức năng này là điều kiện đã hoàn tất trong Sprint 1; sau khi hoàn tất nhóm chức năng hiện tại phải nhắc lại để triển khai và retest.
- Thứ tự ưu tiên Sprint 1 được xác nhận: hoàn thiện luồng Tenant Admin từ chối gia hạn và xử lý hết hạn subscription trước, sau đó hoàn thiện luồng invitation Tenant Admin.
- Khi Tenant Admin bấm “Không gia hạn”, kỳ subscription hiện tại vẫn có hiệu lực đến thời điểm kết thúc; backend phải ghi nhận quyết định và lập lịch xử lý hết hạn, không hủy ngay kỳ đang dùng.
- Khi tenant hết hạn do từ chối gia hạn, các entity tenant đã hỗ trợ `ISoftDeletableEntity` được xóa mềm với cùng mốc `ExpiredAt`; luồng khôi phục chỉ bỏ xóa mềm các bản ghi có `DeletedAt` đúng mốc hết hạn đó để không phục hồi dữ liệu đã bị xóa trước đó. Các bảng thanh toán không có cờ xóa mềm vẫn được giữ để bảo toàn audit.

## 20. Quyết định bổ sung về căn hộ, hợp đồng và cư dân

- Import hợp đồng căn hộ chỉ được coi là thành công khi file đã lưu, bản ghi hợp đồng đã commit và trạng thái căn hộ được chuyển sang `Occupied` (đã được thuê/mua) trong cùng giao dịch nghiệp vụ.
- Phản hồi thành công của endpoint import phải trả rõ trạng thái mới của căn hộ và thông điệp để Nhân viên thực hiện biết rằng căn hộ đã chuyển sang đã được thuê/mua. Nếu cần thông báo bền vững cho toàn bộ Nhân viên, phải thiết kế riêng notification/outbox; không coi response HTTP là thông báo cho những người không thực hiện request.
- Lời mời tài khoản `RESIDENT` của Nhân viên chỉ được tạo khi căn hộ đã có hợp đồng import thành công và đang ở trạng thái `Occupied`; service tạo lời mời phải kiểm tra `ApartmentId`, `TenantId`, hợp đồng hiệu lực và cư dân đích tại server.
- Chức năng cập nhật trạng thái căn hộ chỉ được phép thao tác khi căn hộ chưa có cư dân mua/thuê. Trạng thái `Occupied` không được gán thủ công qua endpoint này; trạng thái đó chỉ do luồng import hợp đồng xác lập.
- Các trường gắn với cư dân/hợp đồng không được cập nhật vòng qua chức năng cập nhật thông tin vận hành căn hộ. `ApartmentRenter` không được dùng để bypass import hợp đồng; nếu vẫn giữ field trong DTO tương thích, service phải từ chối thay đổi field này và yêu cầu đi qua luồng hợp đồng.

## 21. Quyết định bổ sung về cấu trúc backend mobile

- `EzCondo.Mobile.Contracts` chỉ chứa DTO request/response, record dữ liệu và enum dùng chung khi cần; không chứa `DbContext`, entity, service, controller hoặc logic nghiệp vụ.
- Luồng xử lý backend của chức năng mobile vẫn nằm trong `EzCondo.BackEndServer`. Chức năng dùng chung cho tenant đặt trong các nhóm nghiệp vụ chung; chỉ chức năng thực sự riêng cho mobile mới đặt dưới nhóm `Mobile/<TênChứcNăng>`.
- UI mobile là project MAUI riêng và chỉ gọi API backend; không sao chép logic tenant isolation, permission hoặc nghiệp vụ vào MAUI.

## 22. Quyết định bổ sung về tích hợp UI mobile

- Khi lấy UI từ repo mobile, giữ nguyên layout, màu sắc và các component trình bày của mobile dev.
- Chỉ thay lớp gọi API, DTO và điều kiện hiển thị theo role để khớp backend chung hiện tại.
- Không sao chép `MobileApi`, `Mobile.Api`, database hoặc migration cũ vào source tích hợp.
- Mọi so sánh role ở client phải dùng so sánh không phân biệt hoa thường; client chỉ dùng điều này để điều khiển hiển thị, còn quyền thật vẫn do backend kiểm tra.

## 23. Đề xuất tạm thời về đăng nhập Tenant bằng email

- Tạm thời không yêu cầu người dùng nhập `TenantSlug` trên UI đăng nhập Tenant.
- Backend sẽ suy ra Tenant từ email đăng nhập; email Tenant được giả định duy nhất toàn hệ thống.
- Backend vẫn phải kiểm tra tài khoản có `TenantId`, tenant đang khả dụng, tài khoản có thể đăng nhập và có role Tenant đang hoạt động; không được tin TenantId từ client.
- Nếu dữ liệu thực tế cho phép một email thuộc nhiều tenant, thiết kế này phải được xem xét lại trước khi phát hành vì email không còn đủ để suy ra duy nhất tenant.
- `TenantSlug` vẫn có thể trả trong response sau đăng nhập để lưu phiên và hiển thị ngữ cảnh tenant.

## 24. Quyết định về thanh toán lương Tenant

- EzCondo không trực tiếp gọi PayOS payout và không trực tiếp điều khiển Internet Banking.
- EzCondo chỉ tổng hợp dữ liệu bảng lương và tạo file thanh toán theo format của một ngân hàng mục tiêu.
- Chủ chung cư là người đăng nhập Internet Banking, import file, kiểm tra, xác thực bằng OTP/chữ ký số và thực hiện chuyển tiền.
- EzCondo không lưu username, password, OTP, token hoặc private key/chữ ký số ngân hàng.
- Trạng thái thanh toán phải phân biệt ít nhất: `ReadyForBankExport`, `Exported`, `AwaitingBankConfirmation`, `Paid`, `PartiallyPaid`, `Failed`.
- EzCondo cần một bước đối soát sau giao dịch, bằng mã giao dịch, file kết quả hoặc chứng từ do Chủ chung cư cung cấp; không tự coi việc xuất file là đã thanh toán.
- Giai đoạn đầu chỉ hỗ trợ một format ngân hàng đã chọn; không giả định có một chuẩn file dùng chung cho mọi ngân hàng.
- Quyền phê duyệt tài chính vẫn thuộc Chủ chung cư theo quy trình Tenant; dữ liệu thanh toán phải giữ TenantId và audit đầy đủ.

## 25. Quyết định về luồng bảng lương Tenant

- Quản lý tạo kỳ lương tháng và các bảng lương nháp; bảng lương có trường ghi chú.
- Quản lý được cập nhật chi tiết bảng lương khi `PayrollDetail.Status` là `Draft` hoặc `EmployeeConfirmed`; các trạng thái khác không được cập nhật bằng luồng này.
- Quản lý gửi bảng lương nháp cho từng Nhân viên kiểm tra; tên nghiệp vụ nên thể hiện đây là bước xem xét, không phải phát hành cuối cùng.
- Nhân viên chỉ được xem bảng lương của chính mình trên mobile, có thể ghi chú sai lệch và chọn xác nhận.
- Ghi chú của Nhân viên không sửa trực tiếp số tiền hoặc dữ liệu gốc trong bảng lương. Nếu có ghi chú, bảng lương phải ở trạng thái cần Quản lý xử lý và Nhân viên xác nhận lại sau khi được cập nhật.
- Khi Nhân viên xác nhận thành công, backend cập nhật trạng thái bảng lương tương ứng và tạo thông báo trong hệ thống cho Nhân viên.
- Quản lý chỉ được trình kỳ lương cho Chủ chung cư khi các bảng lương đã được xác nhận hoặc các ghi chú đã được xử lý theo chính sách được chốt.
- Chủ chung cư được xem danh sách và số liệu tổng hợp của kỳ lương, xác nhận kỳ lương trước khi export file ngân hàng.
- File export dùng format của một ngân hàng mục tiêu; sau này bổ sung schema ngân hàng cụ thể mà không thay đổi dữ liệu bảng lương cốt lõi.

## 26. Quyết định bổ sung về vòng duyệt và phát hành bảng lương

- Sau khi Nhân viên xác nhận, nếu Quản lý chỉnh sửa bảng lương thì chi tiết đó quay về `Draft` và phải được Nhân viên xác nhận lại.
- Quản lý gửi kỳ lương sau khi đã xử lý xác nhận/ghi chú của Nhân viên cho Chủ chung cư.
- Khi Chủ chung cư duyệt, kỳ/chi tiết bảng lương chuyển sang trạng thái đã được Chủ chung cư duyệt.
- Chỉ sau khi được Chủ chung cư duyệt, Quản lý mới được phát hành bảng lương chính thức cho Nhân viên.
- Sau khi phát hành chính thức, kỳ lương chuyển sang `Published` và không còn được cập nhật bằng luồng nháp.

## 27. Quyết định bổ sung về số ngày trong tháng

- `StandardWorkingDay` của một bảng lương phải được đối chiếu với tổng số ngày thực tế của tháng lương, không cố định tối đa là 30 hoặc 31.
- Backend tính `TotalDaysInThisMonth` từ `PayrollMonth` bằng lịch Gregorian; chỉ chấp nhận `0 <= StandardWorkingDay <= TotalDaysInThisMonth`.
- Quy tắc này áp dụng cả khi tạo bảng lương từ dữ liệu chấm công và khi Quản lý cập nhật bảng lương nháp.
- `StandardDailySalary` vẫn giữ nguyên theo hồ sơ nhân viên; số ngày tháng chỉ quyết định số ngày công hợp lệ và các khoản cộng/trừ.

## 28. Quyết định về cấu trúc các chức năng phân rã

- Các chức năng phân rã cùng thuộc một chức năng cha được ưu tiên dùng chung một interface service, một class service xử lý và một controller khi route, policy và transaction boundary phù hợp.
- Contract request/response/failure của từng chức năng vẫn được tách riêng để giữ rõ ràng nghiệp vụ và tránh DTO dùng sai ngữ cảnh.
- Chỉ tách service hoặc controller khi có khác biệt thực sự về quyền, vòng đời giao dịch, trạng thái nghiệp vụ, dependency hoặc route khiến dùng chung làm giảm an toàn và khả năng bảo trì; khi tách phải ghi rõ lý do.
- Với chức năng cập nhật chi tiết bảng lương, Quản lý chỉ được cập nhật khi `PayrollDetail.Status` là `Draft` hoặc `EmployeeConfirmed`. Nếu sửa bản ghi `EmployeeConfirmed`, trạng thái phải quay về `Draft` để Nhân viên xác nhận lại.

## 29. Quyết định về trình duyệt bảng lương

- Quản lý chỉ được trình một kỳ lương khi `Payroll.Status` là `Draft` và tất cả `PayrollDetail.Status` đều là `EmployeeConfirmed`.
- Khi trình thành công, kỳ lương chuyển sang `Pending_approval` và các chi tiết chuyển sang `SubmittedForOwnerApproval`.
- Một kỳ lương chỉ được trình Chủ chung cư đúng một lần; các lần gọi lại sau khi đã rời trạng thái `Draft` phải bị từ chối.
- Quản lý và controller của luồng trình dùng chung với nhóm chức năng Quản lý bảng lương; request/response/result/failure vẫn tách riêng.

## 30. Quyết định bổ sung về báo cáo và thống kê của Quản lý

- Giai đoạn đầu chỉ hỗ trợ báo cáo theo quý; báo cáo năm có thể để sau nếu khối lượng dữ liệu quá lớn.
- Quản lý bao gồm cả nhân sự có role `MANAGER` và `STAFF` khi thống kê tình hình nhân sự.
- `User.FirstPasswordSetAt` được dùng làm mốc tạm thời để xác định thời điểm tài khoản nhân sự được kích hoạt lần đầu; đây là proxy cho thời điểm bắt đầu làm việc, không phải lịch sử tuyển dụng đầy đủ.
- Báo cáo được tạo theo yêu cầu. Quy trình gồm tạo bản nháp, cho phép Quản lý bổ sung dữ liệu thủ công còn thiếu, sau đó gửi bản chốt cho Chủ chung cư. Khi gửi, hệ thống phải lưu snapshot và thời điểm `AsOf`; không để Chủ chung cư đọc lại bằng truy vấn động làm thay đổi kết quả đã gửi.
- Số liệu hệ thống tính được và số liệu Quản lý nhập thủ công phải được phân biệt rõ nguồn, ghi nhận người nhập, thời điểm và ghi chú. Không cho sửa trực tiếp các số liệu có nguồn chắc chắn như giao dịch đã xác minh hoặc số tiền hóa đơn.
- Báo cáo tài chính chỉ khẳng định các khoản thu/chi đã ghi nhận trong hệ thống. Nếu thiếu chi phí vận hành, kết quả lỗ/lãi phải là `null` hoặc được đánh dấu `Partial`, không coi dữ liệu thiếu là số 0.
- `tenant.reports.profit` được cấp cho role `MANAGER` để Quản lý có thể lập báo cáo thu-chi/lỗ-lãi theo phạm vi đã chốt.
- Hồ sơ Cư dân cần có trường số lượng thành viên trong căn hộ do Nhân viên nhập khi tạo hồ sơ; Cư dân chỉ được xem, không được sửa hoặc xóa. Trường này dùng để tính số người thực tế trong các căn hộ có cư dân đại diện.
- Báo cáo biến động nhân khẩu phải tách ít nhất: số tài khoản Cư dân, số hợp đồng cư trú còn hiệu lực và số người thực tế theo số thành viên trong căn hộ. Lịch sử thay đổi nhân khẩu cần bổ sung hạ tầng hoặc dữ liệu lịch sử nếu muốn tính chính xác biến động theo quý.
