---
description: Tổng kết cuối ngày, cập nhật nhật ký và dọn gọn context
---
1. Chạy `git status` hoặc `git diff --name-only` (nếu đã dùng Git) để lấy danh sách file đã sửa trong ngày.
2. Ghi nối (append) vào cuối file `TINH_TRANG.md` mục mới cho ngày hôm nay gồm:
   - Ngày/tháng
   - Task đã xong & file đã sửa
   - Lỗi đã gặp & cách fix
   - 2 câu hỏi phỏng vấn rút ra từ code hôm nay
3. Mở `PROJECT_CONTEXT.md`: đánh dấu `[x]` task đã xong và dọn gọn mục "Trạng thái hiện tại" chỉ còn 1–2 dòng cho ngày mai.
4. Đề xuất 1 câu Git commit message chuẩn (VD: `feat(db): create initial 8-table schema`).