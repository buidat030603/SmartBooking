# SmartBookingDb - Database Schema (SQL Server)
> Lưu ý cho AI: Chỉ đọc file này khi triển khai Entity (`Domain`), `AppDbContext` (`Infrastructure`), EF Core Migration, Dapper hoặc viết SQL/Stored Procedure.
> **Trạng thái:** Đã đồng bộ 100% với database thực tế `SmartBookingDb` trên `BUITIENDAT\SQLEXPRESS01` (cập nhật ngày 23/12/2026) và đã siết chặt các ràng buộc quan trọng (`ManagerId`, `CHECK > 0`, `UQ_Courts_BranchId_Name`, `UQ_Payments_BookingId`).

---

## 1. Danh sách 8 bảng chính

### 1.1. `Roles` (Phân quyền)
- `Id`: `INT IDENTITY(1,1) PRIMARY KEY`
- `Name`: `NVARCHAR(50) NOT NULL UNIQUE`
- `Description`: `NVARCHAR(255) NULL`
- Seed mặc định: `Admin`, `Manager`, `Customer`

### 1.2. `Users` (Người dùng)
- `Id`: `UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID()`
- `FullName`: `NVARCHAR(100) NOT NULL`
- `Email`: `NVARCHAR(150) NOT NULL UNIQUE`
- `PasswordHash`: `NVARCHAR(255) NOT NULL`
- `PhoneNumber`: `NVARCHAR(20) NULL`
- `RoleId`: `INT NOT NULL` — FK -> `Roles(Id)` (`RESTRICT`)
- `IsActive`: `BIT NOT NULL DEFAULT 1`
- `CreatedAt`: `DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()`
- `UpdatedAt`: `DATETIME2 NULL`

### 1.3. `RefreshTokens` (Quản lý phiên JWT)
- `Id`: `UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID()`
- `UserId`: `UNIQUEIDENTIFIER NOT NULL` — FK -> `Users(Id)` (`ON DELETE CASCADE`)
- `Token`: `NVARCHAR(500) NOT NULL UNIQUE`
- `ExpiresAt`: `DATETIME2 NOT NULL`
- `IsRevoked`: `BIT NOT NULL DEFAULT 0`
- `CreatedAt`: `DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()`
- `RevokedAt`: `DATETIME2 NULL`

### 1.4. `Branches` (Chi nhánh sân)
- `Id`: `INT IDENTITY(1,1) PRIMARY KEY`
- `Name`: `NVARCHAR(150) NOT NULL`
- `Address`: `NVARCHAR(255) NOT NULL`
- `District`: `NVARCHAR(100) NOT NULL` (Quận/huyện Hà Nội phục vụ tìm kiếm/lọc)
- `Phone`: `NVARCHAR(20) NULL`
- `OpenTime`: `TIME NOT NULL DEFAULT '06:00:00'`
- `CloseTime`: `TIME NOT NULL DEFAULT '23:00:00'`
- `ManagerId`: `UNIQUEIDENTIFIER NULL` — FK -> `Users(Id)` (`RESTRICT`, phục vụ phân quyền `BranchManager` theo đúng chi nhánh, chống IDOR)
- `IsActive`: `BIT NOT NULL DEFAULT 1`
- `CreatedAt`: `DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()`
- Constraint: `CK_Branches_Hours`: `CHECK (CloseTime > OpenTime)`

### 1.5. `Courts` (Sân thể thao)
- `Id`: `INT IDENTITY(1,1) PRIMARY KEY`
- `BranchId`: `INT NOT NULL` — FK -> `Branches(Id)` (`RESTRICT`)
- `Name`: `NVARCHAR(100) NOT NULL`
- `SportType`: `NVARCHAR(50) NOT NULL` (`Badminton`, `Football`, `Pickleball`)
- `BasePricePerHour`: `DECIMAL(18,2) NOT NULL` (Giá mặc định khi không khớp `PricingRules`)
- `Status`: `NVARCHAR(20) NOT NULL DEFAULT 'Active'` (`Active`, `Maintenance`, `Inactive`)
- `RowVersion`: `ROWVERSION NOT NULL` (Optimistic Concurrency)
- `CreatedAt`: `DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()`
- Constraints:
  - `CK_Courts_Price`: `CHECK (BasePricePerHour > 0)`
  - `CK_Courts_Status`: `CHECK (Status IN ('Active', 'Maintenance', 'Inactive'))`
  - `UQ_Courts_BranchId_Name`: `UNIQUE (BranchId, Name)`

### 1.6. `PricingRules` (Bảng giá động theo khung giờ)
- `Id`: `INT IDENTITY(1,1) PRIMARY KEY`
- `CourtId`: `INT NOT NULL` — FK -> `Courts(Id)` (`ON DELETE CASCADE`)
- `DayOfWeek`: `INT NULL` (`0` = Chủ nhật .. `6` = Thứ bảy; `NULL` = áp dụng tất cả các ngày)
- `StartTime`: `TIME NOT NULL`
- `EndTime`: `TIME NOT NULL`
- `PricePerHour`: `DECIMAL(18,2) NOT NULL`
- `Label`: `NVARCHAR(100) NULL` (VD: `Giờ sáng ưu đãi`, `Giờ vàng 17h-21h`)
- `IsActive`: `BIT NOT NULL DEFAULT 1`
- Constraints:
  - `CK_PricingRules_Time`: `CHECK (EndTime > StartTime)`
  - `CK_PricingRules_Price`: `CHECK (PricePerHour > 0)`
  - `CK_PricingRules_DayOfWeek`: `CHECK (DayOfWeek IS NULL OR (DayOfWeek BETWEEN 0 AND 6))`

### 1.7. `Bookings` (Đơn đặt sân - Nghiệp vụ lõi)
- `Id`: `UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID()`
- `UserId`: `UNIQUEIDENTIFIER NOT NULL` — FK -> `Users(Id)` (`RESTRICT`)
- `CourtId`: `INT NOT NULL` — FK -> `Courts(Id)` (`RESTRICT`)
- `BookingDate`: `DATE NOT NULL`
- `StartTime`: `TIME NOT NULL`
- `EndTime`: `TIME NOT NULL`
- `TotalPrice`: `DECIMAL(18,2) NOT NULL`
- `Status`: `NVARCHAR(20) NOT NULL DEFAULT 'Pending'` (`Pending`, `Confirmed`, `Cancelled`, `Completed`)
- `Notes`: `NVARCHAR(500) NULL`
- `CancelledReason`: `NVARCHAR(255) NULL` (Lưu lý do khách hủy / Manager hủy / Hangfire tự hủy quá hạn 15p)
- `CancelledAt`: `DATETIME2 NULL`
- `RowVersion`: `ROWVERSION NOT NULL` (Optimistic Concurrency)
- `CreatedAt`: `DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()`
- `UpdatedAt`: `DATETIME2 NULL`
- Constraints:
  - `CK_Bookings_Time`: `CHECK (EndTime > StartTime)`
  - `CK_Bookings_TotalPrice`: `CHECK (TotalPrice >= 0)`
  - `CK_Bookings_Status`: `CHECK (Status IN ('Pending', 'Confirmed', 'Cancelled', 'Completed'))`

### 1.8. `Payments` (Thanh toán — Quan hệ 1-1 với `Bookings`)
- `Id`: `UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID()`
- `BookingId`: `UNIQUEIDENTIFIER NOT NULL` — FK -> `Bookings(Id)` (`RESTRICT`), `UQ_Payments_BookingId` (`UNIQUE`)
- `Amount`: `DECIMAL(18,2) NOT NULL`
- `PaymentMethod`: `NVARCHAR(30) NOT NULL` (`Cash`, `VNPay`, `MoMo`, `BankTransfer`)
- `Status`: `NVARCHAR(20) NOT NULL DEFAULT 'Pending'` (`Pending`, `Paid`, `Failed`, `Refunded`)
- `TransactionId`: `NVARCHAR(100) NULL`
- `PaidAt`: `DATETIME2 NULL`
- `RefundedAt`: `DATETIME2 NULL`
- `CreatedAt`: `DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()`
- Constraints:
  - `CK_Payments_Amount`: `CHECK (Amount >= 0)`
  - `CK_Payments_Method`: `CHECK (PaymentMethod IN ('Cash', 'VNPay', 'MoMo', 'BankTransfer'))`
  - `CK_Payments_Status`: `CHECK (Status IN ('Pending', 'Paid', 'Failed', 'Refunded'))`

---

## 2. Indexes & Tối ưu truy vấn (Covering Indexes thực tế)

1. **`IX_Bookings_Court_Date_Status`** (Kiểm tra trùng lịch / Slot Grid):
   - Keys: `(CourtId, BookingDate, Status)`
   - `INCLUDE (StartTime, EndTime, TotalPrice, UserId)`
   - Mục đích: Index Seek đúng thứ tự và tránh Key Lookup vào bảng `Bookings`.

2. **`IX_Bookings_Pending_CreatedAt`** (Hangfire tự hủy đơn quá hạn 15 phút):
   - Keys: `(Status, CreatedAt)`
   - `INCLUDE (Id, CourtId, BookingDate, StartTime, EndTime)`

3. **`IX_Bookings_User_CreatedAt`** (Lịch sử đặt sân của người dùng):
   - Keys: `(UserId, CreatedAt)`
   - `INCLUDE (CourtId, BookingDate, StartTime, EndTime, TotalPrice, Status)`

4. **`IX_PricingRules_Court_Active`** (Tra bảng giá động):
   - Keys: `(CourtId, IsActive, DayOfWeek)`
   - `INCLUDE (StartTime, EndTime, PricePerHour, Label)`

---

## 3. Stored Procedures dự kiến (Tuần 3 - Dapper)
- `sp_GetMonthlyRevenueByBranch`: Thống kê doanh thu theo tháng và chi nhánh (CTE, `GROUP BY`, `CASE WHEN`).
- `sp_GetCourtUtilizationRate`: Thống kê tỷ lệ lấp đầy sân và khung giờ đặt nhiều nhất.
