---
description: Review code vừa sửa như Tech Lead
---
1. Chạy `git diff` (hoặc kiểm tra các file vừa sửa trong phiên làm việc).
2. Soi lỗi tiềm ẩn: sai Dependency Rule Clean Architecture, quên `AsNoTracking()`, lỗi N+1 Query, thiếu kiểm tra quyền sở hữu (`UserId`/`ManagerId`), thiếu validation/try-catch.
3. Chỉ liệt kê các điểm cần sửa kèm lý do (nêu rõ file/dòng); chưa tự ý sửa file code cho đến khi tôi duyệt.
4. Nếu có phát hiện lỗi/điểm cần sửa, ghi nối (append) ngắn gọn vào cuối `TINH_TRANG.md` dưới mục `### [Review - Task X]` gồm: tên lỗi, file bị ảnh hưởng, lý do/hướng sửa và trạng thái `[Chưa sửa]` hoặc `[Đã sửa]`.