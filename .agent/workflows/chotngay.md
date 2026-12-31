---
description: Tổng kết cuối ngày, cập nhật nhật ký và dọn gọn context
---
1. Chạy `git status` hoặc `git diff --name-only` (nếu đã dùng Git) để lấy danh sách file đã sửa trong ngày.
2. Đọc các mục `[Review - ...]` tạm đã ghi trong `TINH_TRANG.md` (nếu có) và ghi nối (append) mục tổng kết cho ngày hôm nay gồm:
   - Ngày/tháng
   - Các task đã xong & file đã sửa
   - Lỗi đã gặp & **các lỗi phát hiện ở bước `/review`** (ghi rõ đã sửa hay còn tồn đọng)
   - 2 câu hỏi phỏng vấn rút ra từ code hôm nay
3. Mở `PROJECT_CONTEXT.md`: đánh dấu `[x]` các task đã xong và dọn gọn mục "Trạng thái hiện tại" chỉ còn 1–2 dòng cho ngày mai.
4. Đề xuất 1 câu Git commit message chuẩn (VD: `feat(db): create initial 8-table schema`).