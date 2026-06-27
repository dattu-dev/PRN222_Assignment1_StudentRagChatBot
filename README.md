# DocXM

DocXM là ứng dụng web ASP.NET Core (MVC) cho phép xây dựng không gian tri thức theo từng môn học và chương. Hệ thống tự động xử lý tài liệu (trích xuất văn bản, chia đoạn, tạo embedding), lưu trữ metadata và cung cấp chức năng **Chatbot AI (LLM)** để Giảng viên và Sinh viên hỏi đáp trực tiếp dựa trên nội dung tài liệu của từng môn học.

## Công nghệ sử dụng

- **Framework**: .NET 8, ASP.NET Core MVC
- **ORM**: Entity Framework Core 8
- **Database**: SQL Server / LocalDB (Database-first)
- **Trích xuất nội dung**: PdfPig (cho PDF), OpenXML (cho DOCX/PPTX)
- **Xử lý AI**: Tích hợp Google Gemini (LLM) để sinh embedding và trả lời câu hỏi chatbot.
- **Frontend**: Bootstrap 5, jQuery

## Cấu trúc Solution

Hệ thống được chia thành kiến trúc N-Tier để dễ dàng bảo trì và mở rộng:

```text
DocXM
|-- Presentation        # Giao diện web, Controllers, View Models (ASP.NET MVC)
|-- BusinessLogic       # Chứa logic nghiệp vụ, xử lý file, điều phối workflow (Services, DTOs)
|-- DataAcessLayer      # Tương tác Database, AppDbContext, Repositories
|-- BusinessObjects     # Các Entity class (Database-first), Enums
|-- AIService           # Xử lý nội dung (Chunking), gọi AI API (Embedding, Chatbot)
|-- database            # Các file script khởi tạo SQL Server
`-- DocxM.sln
```

## Phân quyền & Tác nhân (Roles)

Hệ thống chia làm 3 vai trò (Role) chính với các quyền hạn chuyên biệt:

### 1. Admin (Quản trị viên)
- Quản trị tài khoản người dùng (Thêm, Sửa, Xóa, Cấp quyền).
- Quản lý danh mục Môn học (Thêm, Sửa, Xóa).
- Xem và tải xuống tài liệu của **tất cả** môn học.
- *Lưu ý*: Admin không được phép quản lý chương, tải lên tài liệu hay sử dụng Chatbot.

### 2. Lecturer (Giảng viên)
- Truy cập tính năng **Chatbot AI** để hỏi đáp kiến thức.
- Xem và tải xuống tài liệu của **các môn học mà mình được phân công**.
- **Đặc quyền Trưởng bộ môn (CourseHead)**:
  - Nếu Giảng viên được phân công làm *CourseHead* của một môn học, họ có quyền **Tạo chương mới**, **Xóa chương** của môn học đó.
  - Được phép **Tải tài liệu lên** cho các môn học mình làm Trưởng bộ môn (chỉ được chọn các chương đã được tạo sẵn).
  - Có quyền **Xóa** hoặc **Xử lý lại (Re-index)** tài liệu.

### 3. Student (Sinh viên)
- Xem và tải xuống tài liệu của **tất cả** các môn học trên hệ thống.
- Truy cập tính năng **Chatbot AI** để ôn tập và hỏi đáp kiến thức bài học.

## Quy trình Xử lý Tài liệu (Workflow)

Khi một Trưởng bộ môn (CourseHead) tải tài liệu lên, hệ thống sẽ thực hiện workflow ngầm (Background Worker & SignalR):

1. **Validation**: Kiểm tra tính hợp lệ của file (định dạng PDF, DOCX, PPTX, TXT), dung lượng, và kiểm tra trùng lặp mã hash SHA-256 để tránh upload file trùng.
2. **Lưu trữ**: File gốc được lưu vào thư mục hệ thống an toàn.
3. **Text Extraction**: Bóc tách toàn bộ văn bản (text) từ file tải lên.
4. **Chunking**: Cắt văn bản dài thành nhiều đoạn nhỏ (chunks) giữ nguyên ngữ cảnh.
5. **Embedding**: Gọi API AI (Gemini) để biến các đoạn văn bản thành Vector số (Embedding).
6. **Lưu Database**: Lưu metadata, các chunks và Vectors vào SQL Server.
7. **Thông báo**: Cập nhật trạng thái "Hoàn thành" lên giao diện người dùng.

## Tính năng Chatbot (RAG - Retrieval-Augmented Generation)

- Người dùng chọn Môn học cần hỏi.
- Hệ thống nhúng câu hỏi thành Vector, tìm kiếm các chunk (đoạn tài liệu) liên quan nhất trong SQL Server nhờ cơ chế so sánh Cosine Similarity.
- Chèn các đoạn tài liệu này vào Prompt và gửi cho LLM (Gemini) để tổng hợp ra câu trả lời tự nhiên.
- Trả về câu trả lời kèm theo **Nguồn trích dẫn** (Từ file nào, đoạn nào).
- Hội thoại được lưu lại thành các Session để người dùng có thể tra cứu lịch sử chat.

## Database-first

Dự án dùng phương pháp database-first. Script tạo DB nằm trong thư mục `database/DocxM_CreateDatabase.sql`.
Khi cần cập nhật Entities từ Database mới, chạy lệnh EF Core Scaffold:

```powershell
dotnet ef dbcontext scaffold "Server=(localdb)\MSSQLLocalDB;Database=DocXM;User Id=sa;Password=123456;TrustServerCertificate=True;MultipleActiveResultSets=True" Microsoft.EntityFrameworkCore.SqlServer --project DataAcessLayer\DataAcessLayer.csproj --startup-project Presentation\Presentation.csproj --context AppDbContext --context-dir . --output-dir ..\BusinessObjects\Entities --namespace BusinessObjects.Entities --context-namespace DataAcessLayer --no-onconfiguring --force
```

*Lưu ý sau khi scaffold, hãy kiểm tra lại các partial class đang bổ sung logic (như `Document.Auth.cs`, `Subject.Auth.cs` và `DocumentChunk.Vector.cs`).*

## Chạy Ứng dụng

1. Tạo database và chạy script `database/DocxM_CreateDatabase.sql`.
2. Kiểm tra chuỗi kết nối (Connection String) trong `Presentation/appsettings.json`.
3. Bổ sung `Gemini__ApiKey` trong cấu hình hoặc Secret Manager nếu muốn dùng Chatbot thực tế.
4. Chạy ứng dụng từ thư mục `Presentation`:
   ```powershell
   dotnet run
   ```
5. Mặc định sẽ có tài khoản Admin được tạo ra nếu chưa có (Tùy thuộc vào script seeding).
