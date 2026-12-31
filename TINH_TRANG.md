Nhật ký phát triển - SmartBooking API
Hướng dẫn: File này dùng để lưu lịch sử làm việc theo ngày thông qua lệnh `/chotngay`. Không cần AI đọc lại toàn bộ file này khi bắt đầu phiên chat mới, trừ khi cần tra cứu lỗi cũ hoặc ôn tập phỏng vấn.

Template ghi nối mỗi ngày
[DD/MM/YYYY] - Chủ đề chính

• Đã hoàn thành: [Tên tính năng / File đã tạo hoặc sửa]

• Lỗi đã gặp & Cách xử lý: [Mô tả lỗi -> Nguyên nhân gốc rễ -> Cách fix]

• Kiến thức phỏng vấn cần nhớ:

  1. [Câu hỏi 1 + ý chính trả lời]

  2. [Câu hỏi 2 + ý chính trả lời]

Lịch sử tiến độ
[22/12/2026] - Khởi tạo tài liệu dự án

• Đã hoàn thành:

  • Tạo bộ 3 file quản lý ngữ cảnh: `PROJECT_CONTEXT.md`, `DATABASE_SCHEMA.md`, `TINH_TRANG.md`.

  • Thống nhất kiến trúc Clean Architecture 4 tầng, tech stack (.NET 8+, EF Core, Dapper, SQL Server, Redis, Hangfire, xUnit, Docker) và quy trình chốt ngày `/chotngay`.

• Lỗi đã gặp & Cách xử lý: Chưa bắt đầu code.

• Kiến thức phỏng vấn cần nhớ:

  1. Tại sao dùng UNIQUEIDENTIFIER (GUID) cho Users và Bookings? -> Tránh lộ/đoán ID tuần tự trên URL và dễ mở rộng khi đồng bộ dữ liệu nhiều server.

  2. Covering Index (INCLUDE) trong SQL Server giải quyết vấn đề gì? -> Giúp truy vấn lấy đủ cột cần thiết ngay tại tầng Index, tránh Key Lookup vào bảng chính.

[23/12/2026] - Khởi tạo Solution Clean Architecture & Database

• Đã hoàn thành:

  • **Task 1:** Khởi tạo `SmartBooking.sln` (.NET 9.0) gồm 4 tầng độc lập theo Dependency Rule: `SmartBooking.Domain`, `SmartBooking.Application` (-> `Domain`), `SmartBooking.Infrastructure` (-> `Application`), `SmartBooking.WebAPI` (`--use-controllers`, -> `Application`, `Infrastructure`).

  • Tạo `.gitignore` chuẩn .NET (bỏ qua `bin/`, `obj/`, file secrets local, `.vs/`, `TestResults/`, ...).

  • Cài đặt NuGet EF Core 9.x: `Microsoft.EntityFrameworkCore.SqlServer` & `Microsoft.EntityFrameworkCore.Tools` (vào `Infrastructure`), `Microsoft.EntityFrameworkCore.Design` (vào `WebAPI`).

  • Cấu hình `ConnectionStrings:DefaultConnection` trong `SmartBooking.WebAPI/appsettings.json` trỏ tới `BUITIENDAT\SQLEXPRESS01`, database `SmartBookingDb`, kèm `TrustServerCertificate=True;` (để placeholder mật khẩu `sa` để tránh lộ secret trên Git).

  • **Task 2:** Database `SmartBookingDb` đã được chạy `init_database.sql` trên SQL Server 2022 Express (`BUITIENDAT\SQLEXPRESS01`) tạo đủ 8 bảng, Check Constraints, `RowVersion`, Covering Index và seed 3 Roles (`Admin`, `BranchManager`, `Customer`).

  • **Task 3:** Tạo 3 Enums (`BookingStatus`, `PaymentMethod`, `PaymentStatus`), 8 Entities trong `SmartBooking.Domain`, `AppDbContext` + 8 file Fluent API (`IEntityTypeConfiguration<T>`) trong `SmartBooking.Infrastructure/Persistence/Configurations/` (`IsRowVersion()` cho `Courts` & `Bookings`, `HasPrecision(18,2)`, `HasConversion<string>()`, Covering Index `IX_Bookings_Court_Date_Status` & `IX_PricingRules_Court_Active`, `CheckConstraint`, `DeleteBehavior.Restrict`), đăng ký `AddInfrastructure()` (DI `Scoped` cho `AppDbContext`) trong `Program.cs`, xóa 2 file mẫu `Class1.cs`.

  • **Task 4 & Đồng bộ Schema/Review:**

    • Tạo `DbInitializer.cs` (idempotent) seed 3 chi nhánh Hà Nội (`Cầu Giấy`, `Đống Đa`, `Thanh Xuân`), 9 sân (`Badminton`, `Pickleball`, `Football`) và 36 `PricingRules`, gọi trong `Program.cs` (`CreateScope()` trong môi trường `Development`).

    • Siết chặt SQL Server `SmartBookingDb`: thêm `Branches.ManagerId` + `FK_Branches_Users_ManagerId`, đổi `CK_Courts_Price` & `CK_PricingRules_Price` sang `> 0`, thêm `UQ_Courts_BranchId_Name` và `UQ_Payments_BookingId`.

    • Đồng bộ 100% giữa SQL Server, `DATABASE_SCHEMA.md`, Entities (`CourtStatus`, `ManagerId`, `District`, `Label`, `TransactionId`, ...) và Fluent API (đủ 4 Covering Indexes + `.HasDatabaseName()` cho 2 Unique Constraints).

    • Review fixes: sửa tên role `BranchManager` -> `Manager` (khớp DB thực tế: `Admin`, `Manager`, `Customer`), ghim cứng EF Core `9.0.23`, xóa `WeatherForecast.cs` & `WeatherForecastController.cs`.

• Lỗi đã gặp & Cách xử lý:

  • `Invalid column name 'ManagerId'` khi chạy `DbInitializer.SeedAsync()` -> Schema thực tế trên SQL Server khác `DATABASE_SCHEMA.md` ban đầu -> Truy vấn `INFORMATION_SCHEMA.COLUMNS`/`sys.check_constraints`/`sys.indexes`, siết chặt các ràng buộc còn thiếu trên SQL Server và đồng bộ lại toàn bộ `DATABASE_SCHEMA.md`, Entities, Fluent API và `DbInitializer.cs`.

  • `MSB3027`/`address already in use` cổng `5224` -> Do tiến trình `SmartBooking.WebAPI` cũ đang chạy khóa file `.dll` -> Tắt tiến trình cũ (`Ctrl+C`) trước khi build/run lại.

• Kiến thức phỏng vấn cần nhớ:

  1. `IsRowVersion()` hoạt động ra sao khi 2 request cùng sửa 1 bản ghi? -> SQL Server tự tăng cột `ROWVERSION`; EF Core thêm điều kiện `WHERE RowVersion = @oldVersion` vào câu `UPDATE`, request đến sau cập nhật 0 dòng và ném `DbUpdateConcurrencyException`.

  2. Tại sao phải dùng `using var scope = app.Services.CreateScope()` khi seed DB trong `Program.cs`? -> Vì `AppDbContext` có lifetime `Scoped` (không thread-safe), không thể resolve trực tiếp từ root `app.Services` (`Singleton`).

  3. Tại sao `Branches.ManagerId` và `UQ_Payments_BookingId` quan trọng? -> `ManagerId` giúp kiểm tra quyền sở hữu ở tầng API (chống IDOR giữa các chi nhánh), còn `UQ_Payments_BookingId` đảm bảo quan hệ 1-1 chặt chẽ ở tầng DB ngay cả khi có request thanh toán đồng thời.


[24/12/2026] - Global Exception Handling, Serilog & Hệ thống Auth (Register, Login JWT, Refresh Token Rotation, Logout)

• Đã hoàn thành:

  • **Task 5 (Global Exception Handling & Serilog):**
    • Tạo bộ Domain Exceptions độc lập HTTP trong `SmartBooking.Domain/Exceptions/` (`AppException`, `BadRequestException`, `UnauthorizedException`, `ForbiddenException`, `NotFoundException`, `ConflictException`).
    • Tạo `ExceptionHandlingMiddleware.cs` & `ApiErrorResponse.cs` trong `SmartBooking.WebAPI/Middlewares/` trả JSON lỗi chuẩn camelCase (`400`/`401`/`403`/`404`/`409`/`500`), bắt cả `DbUpdateConcurrencyException` (`409`) và `DbUpdateException` lỗi Unique `2601`/`2627` (`409`).
    • Tích hợp `Serilog.AspNetCore` `9.0.0` (Console + rolling File `logs/smartbooking-.log` giữ 14 ngày, `CreateBootstrapLogger()`, `UseSerilogRequestLogging()` đặt ngoài `ExceptionHandlingMiddleware`).

  • **Task 6 (API Đăng ký `POST /api/auth/register`):**
    • Cài `FluentValidation` & `FluentValidation.DependencyInjectionExtensions` `12.2.0` (`Application`), `BCrypt.Net-Next` `4.2.0` (`Infrastructure`).
    • Tạo `RegisterRequest`, `RegisterResponse`, `RegisterRequestValidator`, `IPasswordHasher`, `IUserRepository`, `IAuthService`, `AuthService`, `Application/DependencyInjection.cs`, `PasswordHasher` (BCrypt `WorkFactor = 11`), `UserRepository`, `AuthController`.
    • Chuẩn hóa email (`Trim().ToLowerInvariant()`), gán cứng role `Customer` chống Privilege Escalation, không trả `PasswordHash`.

  • **Task 7 (API Đăng nhập `POST /api/auth/login` + JWT + Swagger Auth):**
    • Cài `System.IdentityModel.Tokens.Jwt` `8.6.0` (`Infrastructure`), `Microsoft.AspNetCore.Authentication.JwtBearer` `9.0.12` & `Swashbuckle.AspNetCore` `7.2.0` (`WebAPI`).
    • Tạo `LoginRequest`, `AuthResponse`, `LoginRequestValidator`, `IJwtTokenGenerator`, `JwtOptions`, `JwtTokenGenerator` (HS256 + Refresh Token CSPRNG `RandomNumberGenerator.GetBytes(64)`).
    • Cấu hình JWT Bearer (`ClockSkew = TimeSpan.Zero`, `JwtBearerEvents` đồng bộ JSON `401`/`403`), validate đủ `JwtOptions` khi khởi động và bật Swagger UI có nút Authorize (Bearer).

  • **Task 8 (Refresh Token Rotation `POST /api/auth/refresh` & Đăng xuất `POST /api/auth/logout`) + Review fixes:**
    • Tạo `RefreshTokenRequest`, `LogoutRequest` kèm validators và 2 endpoint `/api/auth/refresh`, `/api/auth/logout`.
    • Chống Race Condition khi refresh đồng thời bằng atomic conditional `ExecuteUpdateAsync` (`WHERE Id = @id AND IsRevoked = 0`) + Reuse Detection (thu hồi toàn bộ token đang hoạt động của user khi phát hiện tái sử dụng token cũ).
    • Tối ưu `LogoutAsync` bằng `RevokeRefreshTokenAsync` (`ExecuteUpdateAsync` 1 câu `UPDATE`, không JOIN thừa `Users`/`Roles`); gỡ package thừa `Microsoft.AspNetCore.OpenApi` và xóa `SmartBooking.Application/Class1.cs`.

• Lỗi đã gặp & Cách xử lý:

  • `Serilog.AspNetCore` bản mới nhất (`11.0.1`) kéo theo `Microsoft.Extensions.* 11.0.0` gây cảnh báo không hỗ trợ `net9.0` -> Ghim phiên bản `Serilog.AspNetCore` `9.0.0` cho khớp `.NET 9.0` (0 warning).
  • `CS1503` khi gọi `services.Configure<JwtOptions>(configuration.GetSection(...))` trong `Infrastructure` do không cài `Microsoft.Extensions.Options.ConfigurationExtensions` -> Bind trực tiếp bằng `Action<JwtOptions>` từ `IConfiguration` trong `Infrastructure/DependencyInjection.cs`.
  • `SocketException 10048 (address already in use)` cổng `5224` khi chạy thử API -> Dừng tiến trình `SmartBooking.WebAPI` cũ chiếm cổng trước khi chạy lại.

• Kiến thức phỏng vấn cần nhớ:

  1. Tại sao cần Refresh Token Rotation kết hợp atomic `UPDATE ... WHERE IsRevoked = 0` và Reuse Detection? -> Đảm bảo mỗi Refresh Token chỉ dùng được đúng 1 lần ngay cả khi có 2 request song song (chống Race Condition); nếu token đã bị thu hồi vẫn bị gửi lại, hệ thống phát hiện nguy cơ rò rỉ và thu hồi toàn bộ phiên đăng nhập của user đó.
  2. Tại sao phải cấu hình `JwtBearerEvents` (`OnChallenge`, `OnForbidden`) dù đã có `ExceptionHandlingMiddleware`? -> Vì `JwtBearerMiddleware` và `AuthorizationMiddleware` trả trực tiếp HTTP `401`/`403` rỗng mà không ném exception nên không đi qua `ExceptionHandlingMiddleware`; cấu hình events giúp toàn bộ API trả chung 1 format `ApiErrorResponse`.


[31/12/2026] - User Profile, Chi nhánh, Tìm kiếm/Phân trang Sân, Bảng giá động & Review Fix 15 lỗi (Task 9–12)

• Đã hoàn thành:

  • **Task 9 (User Profile & Đổi mật khẩu):**
    • Tạo `UsersController` (`GET /api/users/me`, `PUT /api/users/me`, `PUT /api/users/me/password`), `UserService`/`IUserService`, DTOs (`UserProfileResponse`, `UpdateProfileRequest`, `ChangePasswordRequest`), Validators, `ClaimsPrincipalExtensions` (lấy `UserId`/`Role`/`ReadAccessContext` từ JWT Claims, chống IDOR), mở rộng `UserRepository` (`GetByIdWithRoleAsNoTrackingAsync`, `GetByIdWithRoleForUpdateAsync`, `GetByIdForUpdateAsync`, `SaveChangesAndRevokeAllRefreshTokensAsync`).
  • **Task 10 (Quản lý Chi nhánh `Branches` CRUD):**
    • Tạo `BranchesController` (`GET/POST/PUT/DELETE /api/branches`), `BranchService`/`IBranchService`, `BranchRepository`/`IBranchRepository`, DTOs (`BranchResponse`, `CreateBranchRequest`, `UpdateBranchRequest`), Validators; hỗ trợ lọc theo quận, phân quyền Admin/Manager chống IDOR, Soft Delete (`IsActive = false`).
  • **Task 11 (Xem, tìm kiếm, lọc & phân trang Sân `Courts`):**
    • Tạo `PagedResult<T>`, `ReadAccessContext`, `CourtQueryParameters`, `CourtSummaryResponse`, `CourtDetailResponse`, `PricingRuleResponse`, `CourtQueryParametersValidator`, `CourtRepository.GetPagedAsync`/`GetDetailByIdAsync` (`IQueryable` + `AsNoTracking()` + `.Select()` projection tránh N+1, `ThenBy(Id)` ổn định phân trang).
  • **Task 12 (Quản lý Sân & Bảng giá động `PricingRules`):**
    • Tạo `CourtsController`, `PricingRulesController` (`/api/courts/{courtId}/pricing-rules`), `CourtService`/`ICourtService`, `PricingRuleService`/`IPricingRuleService`, `SportTypes`, `ValidationHelper`, DTOs & Validators cho tạo/cập nhật Sân và Bảng giá; kiểm tra giờ mở cửa chi nhánh và chống chồng chéo khung giờ `[Start, End)`.
  • **Cấu hình & DI:** Cập nhật `Application/DependencyInjection.cs`, `Infrastructure/DependencyInjection.cs`, `WebAPI/Program.cs` (`JsonStringEnumConverter` + đồng bộ `InvalidModelStateResponseFactory` về `ApiErrorResponse`).

• Lỗi đã gặp & Các lỗi phát hiện ở bước `/review` (15/15 `[Đã sửa]`, không còn tồn đọng; build 0 Warning, 0 Error):

  • **Task 9:**
    1. Thiếu kiểm tra `user.IsActive` trong `UserService` (`GetMyProfile`, `UpdateMyProfile`, `ChangePassword`) -> Thêm `EnsureUserActive` ném `403 ACCOUNT_DISABLED` `[Đã sửa]`.
    2. Đổi mật khẩu và thu hồi Refresh Token chạy trên 2 transaction tách biệt -> Gộp vào `SaveChangesAndRevokeAllRefreshTokensAsync` bọc `BeginTransactionAsync()` `[Đã sửa]`.
  • **Task 10:**
    3. `GET /api/branches/{id}` để lộ chi nhánh `IsActive = false` cho khách vãng lai -> Lọc theo `ReadAccessContext` (khách nhận `404`) `[Đã sửa]`.
    4. `GET /api/branches?includeInactive=true` rò rỉ chi nhánh tắt của Manager khác (IDOR đọc) -> Giới hạn Manager chỉ thấy thêm chi nhánh có `ManagerId == currentUserId` `[Đã sửa]`.
    5. `BranchService.UpdateAsync` cho thu hẹp `OpenTime`/`CloseTime` làm vi phạm `PricingRules` hiện có -> Thêm `HasActivePricingRulesOutsideHoursAsync` chặn `409 BRANCH_HOURS_CONFLICT_PRICING_RULES` `[Đã sửa]`.
    6. Manager gọi `PUT /api/branches/{id}` bỏ trống `managerId` (`null`) bị `403` & chưa chặn sửa chi nhánh đã tắt -> Kiểm tra `request.ManagerId.HasValue` và chặn `!branch.IsActive` `[Đã sửa]`.
    7. `CourtCount` đếm cả sân `Inactive` -> Đếm `CourtStatus.Active` cho khách/public và đếm đủ cho Admin/Manager phụ trách `[Đã sửa]`.
  • **Task 11:**
    8. Rò rỉ sân/bảng giá non-active liên chi nhánh cho Manager (IDOR đọc) & âm thầm bỏ qua `query.Status` với Customer -> Áp dụng `ReadAccessContext` tách rõ quyền xem và luôn áp dụng bộ lọc `query.Status` `[Đã sửa]`.
    9. `CourtQueryParametersValidator` thiếu `.IsInEnum()` cho `Status` và `MaximumLength` cho `Search`/`District`/`SportType` -> Bổ sung đủ rule validation `[Đã sửa]`.
    10. `GetPagedAsync` vẫn chạy query thứ 2 dù `totalCount == 0` -> Early return `PagedResult` rỗng ngay sau `CountAsync` `[Đã sửa]`.
  • **Task 12:**
    11. Race Condition ở Check-Then-Act kiểm tra chồng chéo `PricingRules` -> Thêm `ExecuteWithCourtLockAsync` mở Transaction + khóa dòng sân cha `SELECT 1 FROM Courts WITH (UPDLOCK, HOLDLOCK) WHERE Id = @courtId` `[Đã sửa]`.
    12. Thiếu `JsonStringEnumConverter` khiến `PUT /api/courts/{id}` từ chối `"status": "Maintenance"` và trả lỗi model binding lệch chuẩn -> Cấu hình `JsonStringEnumConverter` + `InvalidModelStateResponseFactory` trả `ApiErrorResponse` trong `Program.cs` `[Đã sửa]`.
    13. `Court.RowVersion` chưa được dùng khi cập nhật sân (nguy cơ Lost Update) -> Trả/nhận `RowVersion` Base64 (8 byte) và gán `OriginalValue` qua `SetOriginalRowVersion` trước `SaveChangesAsync()` `[Đã sửa]`.
    14. Thiếu check trạng thái Active của Branch/Court khi cập nhật sân/tạo-sửa bảng giá & rò rỉ rule ẩn cho Manager khác ở `GET pricing-rules` -> Thêm `EnsureBranchAndCourtActive` và lọc theo `ReadAccessContext.CanManageBranch` `[Đã sửa]`.
    15. `SportType` chưa validate whitelist -> Tạo `SportTypes` (`Badminton`, `Football`, `Pickleball`), validate ở validator và chuẩn hóa casing khi lưu `[Đã sửa]`.

• Kiến thức phỏng vấn cần nhớ:

  1. Tại sao dùng `SELECT 1 FROM Courts WITH (UPDLOCK, HOLDLOCK) WHERE Id = @courtId` trong Transaction thay vì `IsolationLevel.Serializable` để chống Race Condition khi thêm/sửa `PricingRules`? -> Vì `Serializable` đặt range-lock trên bảng `PricingRules` dễ gây deadlock khi 2 transaction cùng đọc rồi chèn vào cùng khoảng; khóa độc quyền mức dòng (`UPDLOCK, HOLDLOCK`) trên bản ghi cha `Courts` chỉ tuần tự hóa thao tác trên đúng 1 sân đó, các sân khác vẫn chạy song song bình thường và không bị deadlock.
  2. Tại sao EF Core có sẵn `.IsRowVersion()` nhưng vẫn có thể bị Lost Update nếu không gán lại `OriginalValue`? -> Vì nếu Service vừa `SELECT` entity mới nhất từ DB rồi gán field mới và `SaveChangesAsync()`, EF Core sẽ so sánh với `RowVersion` vừa mới đọc thay vì `RowVersion` mà client thấy lúc mở form; cần trả `RowVersion` (Base64) cho client, nhận lại khi `PUT` và gán `_context.Entry(entity).Property(e => e.RowVersion).OriginalValue = clientRowVersion` để EF Core sinh `WHERE RowVersion = @clientVersion` và ném `DbUpdateConcurrencyException (409)` khi có người khác sửa trước.
