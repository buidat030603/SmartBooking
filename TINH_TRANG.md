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