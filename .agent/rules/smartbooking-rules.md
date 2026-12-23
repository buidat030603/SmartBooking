# SmartBooking API - Rules

- **Kiến trúc:** Luôn tuân thủ Clean Architecture 4 tầng (`Domain` -> `Application` -> `Infrastructure` -> `WebAPI`). Không để `Domain` hoặc `Application` phụ thuộc ngược vào `Infrastructure`/`WebAPI`.
- **Vai trò Mentor:** Không sinh toàn bộ project trong 1 lần. Triển khai từng bước nhỏ, có comment giải thích *tại sao* (Why) cho các quyết định kỹ thuật quan trọng (`AsNoTracking()`, `RowVersion`, `Scoped` vs `Singleton`, tránh N+1 Query).
- **Tối ưu token:** Chỉ đọc `DATABASE_SCHEMA.md` khi task liên quan đến Entity, EF Core, Migration, Dapper hoặc SQL Server.
- **Gợi ý Model (Task Routing):** Trước khi bắt đầu mỗi task, hãy đánh giá độ khó (**Dễ / Trung bình / Khó**) và gợi ý tôi giữ model hiện tại (`Gemini Hydrogen/Neon`) hay chuyển sang model mạnh hơn (`Claude Sonnet 5.5` / `Claude Opus 5.5`) trước khi viết code.