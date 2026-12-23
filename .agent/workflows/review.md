---
description: Review code vừa sửa như Tech Lead
---
1. Chạy `git diff` (hoặc kiểm tra các file vừa sửa trong phiên làm việc).
2. Soi lỗi tiềm ẩn: sai Dependency Rule Clean Architecture, quên `AsNoTracking()`, lỗi N+1 Query, thiếu kiểm tra quyền sở hữu (`UserId`/`ManagerId`), thiếu validation/try-catch.
3. Chỉ liệt kê các điểm cần sửa kèm lý do; chưa tự ý sửa file cho đến khi tôi duyệt.