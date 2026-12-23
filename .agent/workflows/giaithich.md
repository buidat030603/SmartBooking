---
description: Giải thích cặn kẽ từng đoạn code, luồng dữ liệu từ đầu đến cuối và mối liên hệ giữa các file như Senior Mentor
---
1. Kiểm tra toàn bộ các file vừa được tạo hoặc sửa trong task gần nhất (dựa vào `git diff` hoặc ngữ cảnh phiên làm việc). Không tự ý sửa code.
2. Trình bày giải thích **chi tiết, dễ hiểu, không tóm tắt sơ sài** theo đúng 5 phần bắt buộc sau:
   - **1. Bức tranh tổng thể & Bản đồ liên kết (Flow):** Vẽ sơ đồ mũi tên chi tiết cho thấy request/dữ liệu đi qua những file nào, class nào, method nào theo thứ tự (từ `WebAPI` -> `Application` -> `Infrastructure` -> `Domain` -> `SQL Server` và chiều trả về). Nêu rõ từng file chịu trách nhiệm gì và phụ thuộc vào file nào.
   - **2. Mổ xẻ từng đoạn code quan trọng (Line-by-line / Block-by-block):** Với mỗi class hoặc hàm vừa viết:
     - *Nó làm gì?* (Giải thích từng bước logic, rẽ nhánh `if/else`, vòng lặp, LINQ query, Transaction...).
     - *Tại sao lại viết thế này (Why)?* (So sánh ngắn gọn với cách viết dở hơn hoặc lỗi thường gặp nếu bỏ qua đoạn code đó — VD: tại sao dùng `AsNoTracking()`, `IsRowVersion()`, `CancellationToken`, `Fluent API` thay vì Data Annotations...).
   - **3. Dữ liệu thay đổi như thế nào (Trace 1 ví dụ thật):** Lấy **1 ví dụ cụ thể** (VD: 1 JSON input hoặc 1 bản ghi DB) rồi lần theo từng bước xem dữ liệu biến đổi ra sao qua từng tầng cho đến khi ra kết quả cuối cùng.
   - **4. Cảnh báo lỗi & Edge Cases (Những chỗ dễ chết khi đi làm):** Chỉ ra 2–3 tình huống có thể làm đoạn code này chạy sai, chậm (N+1 query, memory leak) hoặc hổng bảo mật (quên check `UserId`/`ManagerId`).
   - **5. Luyện phỏng vấn (Kaopiz / Savyint):** Đưa ra **2–3 câu hỏi xoáy** sát với đúng đoạn code vừa học, kèm câu trả lời mẫu ngắn gọn, đúng trọng tâm kỹ thuật.
3. Giải thích bằng tiếng Việt tự nhiên, giữ nguyên tên thuật ngữ tiếng Anh (Entity, DTO, Middleware, Transaction, Race Condition...).