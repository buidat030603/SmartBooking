SmartBooking API - Project Context & AI Collaboration Guide
## 1. Bối cảnh & Mục tiêu
• Người thực hiện: Bùi Tiến Đạt (mới hoàn thành học kỳ cuối đại học, định hướng Backend .NET C# & SQL Server).

• Mục tiêu: Xây dựng dự án Portfolio hoàn chỉnh để ứng tuyển Intern / Fresher .NET C# tại Hà Nội (MISA, Jetpay, iCOMM, HTC, FPT IS...).

• Thời gian: 22/12/2026 – 15/01/2027 (~24 ngày).

• Định hướng chất lượng: Không làm đồ án CRUD cơ bản. Dự án giải quyết bài toán thực tế (tranh chấp đặt lịch đồng thời / Race Condition), tối ưu SQL Server và tuân thủ kiến trúc chuẩn doanh nghiệp.

• Tài liệu tham chiếu (chỉ đọc khi cần để tiết kiệm token):

  • Chi tiết bảng SQL, Index, Stored Procedure: xem `DATABASE_SCHEMA.md`.

  • Lịch sử tiến độ & câu hỏi phỏng vấn từng ngày: xem `TINH_TRANG.md`.

## 2. Tech Stack & Kiến trúc
• Framework: ASP.NET Core Web API (.NET 8+)

• Kiến trúc: Clean Architecture (4 tầng độc lập theo Dependency Rule):

  • `SmartBooking.Domain`: Entities, Enums, Domain Exceptions (không phụ thuộc thư viện ngoài).

  • `SmartBooking.Application`: Interfaces, DTOs, Services/Use Cases, Validators (chỉ phụ thuộc `Domain`).

  • `SmartBooking.Infrastructure`: `AppDbContext`, EF Core Migrations, Repositories, Dapper, Redis, Hangfire (phụ thuộc `Application`).

  • `SmartBooking.WebAPI`: Controllers, Middlewares, cấu hình DI ở `Program.cs` (phụ thuộc `Application` và `Infrastructure`).

• Database & Data Access: SQL Server + EF Core (CRUD chuẩn hóa) + Dapper (Stored Procedure báo cáo).

• Công cụ bổ trợ: Redis (Cache + Invalidation), Hangfire (Background Job hủy đơn quá hạn 15 phút), Serilog (Structured Logging), FluentValidation, xUnit + Moq (Unit Test), Docker (`docker-compose.yml`).

## 3. Quy tắc làm việc bắt buộc dành cho AI
1. Đóng vai "Mentor / Tech Lead", không làm "thợ code hộ": Triển khai từng tính năng nhỏ; chạy ổn định, test Swagger/Postman xong mới sang tính năng tiếp theo. Không sinh toàn bộ project trong 1 lần.

2. Giải thích lý do kỹ thuật (Why, not just What): Comment ngắn gọn ở các đoạn code quan trọng giải thích tại sao chọn cách này (ví dụ: `Scoped` vs `Transient`/`Singleton`, `AsNoTracking()`, `IQueryable` vs `IEnumerable`, tránh N+1 Query, `RowVersion`).

3. Debug từ gốc rễ: Khi có lỗi build/runtime/SQL, giải thích nguyên nhân gốc rễ và hướng xử lý trước khi đưa code sửa.

4. Liên hệ phỏng vấn: Sau mỗi tính năng lớn, liệt kê 2–3 câu hỏi Tech Lead có thể hỏi xoáy vào chính đoạn code vừa viết.

5. Tối ưu token: Chỉ đọc `DATABASE_SCHEMA.md` khi làm các tác vụ liên quan đến Entity, EF Core, Migration, Dapper hoặc SQL Server.

## 4. Trạng thái hiện tại (Luôn giữ ngắn gọn)
• Giai đoạn: Đã xong Task 1–12 (Nền tảng Clean Architecture, DB 8 bảng, Auth JWT + Refresh Token Rotation, User Profile/ChangePassword, Branches CRUD, Courts tìm kiếm/lọc/phân trang/CRUD với `RowVersion`, PricingRules chống chồng chéo có khóa dòng `UPDLOCK, HOLDLOCK`; đã review & sửa sạch 15/15 lỗi).

• Việc ưu tiên ngày mai: Làm **Task 13** – Tích hợp Redis Cache cho danh sách sân & bảng giá (+ Cache Invalidation khi sửa), sau đó sang **Task 14–15** (Slot Grid & tính tiền tự động).

## 5. Quy trình "Chốt ngày" (Trigger: `/chotngay` hoặc "Tổng kết ngày")
Khi người dùng gõ `/chotngay` hoặc "Tổng kết ngày", AI BẮT BUỘC thực hiện 3 việc sau mà không cần hỏi lại:

1. Kiểm tra các file đã tạo/sửa trong phiên làm việc (có thể chạy `git status` hoặc `git diff --name-only` nếu đã khởi tạo Git).

2. Mở `TINH_TRANG.md` và ghi nối thêm (append) một mục mới theo đúng template ngày gồm: ngày/tháng, việc đã xong, lỗi đã gặp & cách fix, và 2 câu hỏi phỏng vấn rút ra.

3. Mở `PROJECT_CONTEXT.md`, dọn gọn mục `4. Trạng thái hiện tại`: xóa chi tiết cũ đã xong, chỉ giữ lại 1–2 dòng trạng thái mới nhất và việc ưu tiên cho ngày hôm sau.



## 6. Lộ trình 23 Task (AI cập nhật dấu [x] khi /chotngay)

### Tuần 1 (22/12 – 28/12): Nền tảng, DB & Auth
- [x] **Task 1:** Khởi tạo Solution Clean Architecture 4 tầng & cài NuGet (EF Core SQL Server, Tools, Design)
- [x] **Task 2:** Chạy script `init_database.sql` tạo 8 bảng trên SSMS (Check Constraints, Covering Index, seed 3 Roles)
- [x] **Task 3:** Tạo Entities (Domain) và cấu hình `AppDbContext` bằng Fluent API (`IsRowVersion()` cho `Courts` & `Bookings`)
- [x] **Task 4:** Tạo Seed Data mẫu (`DbInitializer.cs`) cho 3–4 chi nhánh Hà Nội, sân & `PricingRules` mẫu
- [x] **Task 5:** Thiết lập Global Exception Handling Middleware (400/401/403/404/409) & Serilog
- [x] **Task 6:** API Đăng ký (`Register`) + FluentValidation + BCrypt + gán role `Customer`
- [x] **Task 7:** API Đăng nhập (`Login`) trả JWT Access + Refresh Token (lưu DB, cấu hình Swagger Auth)
- [x] **Task 8:** API Làm mới Token (Refresh Token Rotation) & Đăng xuất (`IsRevoked = 1`)
- [x] **Task 9:** API Xem/Cập nhật thông tin cá nhân & Đổi mật khẩu

### Tuần 2 (29/12 – 04/01): Chi nhánh, Sân, Giá động & Đặt sân lõi
- [x] **Task 10:** API Quản lý Chi nhánh (`Branches`) CRUD
- [x] **Task 11:** API Xem, tìm kiếm, lọc & phân trang Sân (`Courts`, dùng `AsNoTracking()`)
- [x] **Task 12:** API Quản lý Sân & Bảng giá động (`PricingRules` – tránh chồng chéo khung giờ)
- [ ] **Task 13:** Tích hợp Redis Cache cho danh sách sân & bảng giá (+ Cache Invalidation khi sửa)
- [ ] **Task 14:** API Kiểm tra khung giờ trống theo sân & ngày (Slot Grid `Available`/`Pending`/`Confirmed` + giá từng ô)
- [ ] **Task 15:** Logic tính tiền tự động dựa trên `PricingRules` (qua nhiều khung giá, fallback `BasePricePerHour`)
- [ ] **Task 16:** API Tạo đơn đặt sân chống Race Condition (Transaction + `RowVersion`)
- [ ] **Task 17:** API Xem lịch sử đặt sân, Hủy đơn (`CancelledReason`, `CancelledAt`) & Xác nhận hoàn thành

### Tuần 3 (05/01 – 11/01): Thanh toán, Dapper & Hangfire
- [ ] **Task 18:** API Khởi tạo & Xác nhận thanh toán (`Payments`=`Paid` & `Bookings`=`Confirmed` trong 1 Transaction)
- [ ] **Task 19:** API Hoàn tiền (`Refunded`) khi hủy đơn đã thanh toán hợp lệ
- [ ] **Task 20:** Stored Procedure & Dapper báo cáo (`sp_GetMonthlyRevenueByBranch`, `sp_GetCourtUtilizationRate`)
- [ ] **Task 21:** Tích hợp Hangfire tự động hủy đơn `Pending` quá hạn 15 phút (`CancelledReason='Quá hạn thanh toán'`)

### 4 ngày cuối (12/01 – 15/01): Kiểm thử & Đóng gói
- [ ] **Task 22:** Viết 5–10 Unit Test (xUnit + Moq) cho logic tính tiền động & kiểm tra trùng lịch
- [ ] **Task 23:** Dockerize (`Dockerfile`, `docker-compose.yml` cho API + SQL Server + Redis) & viết `README.md`