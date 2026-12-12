# TV2 — Quản lý người dùng, sản phẩm và danh mục

Mở `CloneEbay.Admin.sln`, chọn `CloneEbay.Admin.Web` làm startup project, chọn profile `http` và nhấn **Ctrl + F5**. Mở [trang đăng nhập](http://localhost:5186/Account/Login). Dùng tài khoản mẫu trong môi trường Development. Nếu được yêu cầu xác minh, nhập mã hiện tại của tài khoản trên ứng dụng xác thực hoặc mã thử hiển thị ở trang Development.

| Tài khoản trong dữ liệu mẫu | Người dùng | Sản phẩm | Danh mục |
| --- | --- | --- | --- |
| superadmin@ebayclone.vn | Có | Có | Có |
| support1@ebayclone.vn | Có | Không | Không |
| monitor@ebayclone.vn | Không | Có | Có |

## Kịch bản demo

Thao tác trên web lưu vào database đang cấu hình. Dùng bài kiểm thử bên dưới nếu muốn giữ nguyên dữ liệu hiện tại. Các ID sau lấy từ script seed ban đầu.

1. Mở [Người dùng](http://localhost:5186/Users). Chọn **Chờ duyệt**, tìm `buyer_pending` (#14), mở **Chi tiết** rồi **Duyệt tài khoản**. Nhập lý do để khóa, kiểm tra bộ lọc **Đã khóa** rồi mở khóa. Xem người bán #5 để kiểm tra cửa hàng và tỷ lệ phản hồi tích cực. Trạng thái khóa độc lập với trạng thái duyệt. Tài khoản đang khóa phải mở khóa trước khi duyệt. Tài khoản Admin được quản lý riêng ở module TV1.
2. Mở [Sản phẩm](http://localhost:5186/Products). Tìm `MacBook` (#1), mở **Chi tiết**, nhập lý do và chọn **Ẩn sản phẩm**. Lọc **Đã ẩn**, mở lại sản phẩm và chọn **Xóa sản phẩm**. Lọc **Đã xóa** rồi chọn **Khôi phục hiển thị**. Bản ghi sản phẩm và liên kết đơn hàng được giữ nguyên. Dữ liệu mẫu cũng có #14 đã ẩn và #15 đã xóa.
3. Mở [Danh mục](http://localhost:5186/Categories). Thêm một tên mới, thử nhập tên trùng, đổi tên rồi xóa danh mục trống. Nhấn vào số sản phẩm để xem danh sách thuộc một danh mục. Danh mục còn sản phẩm không thể xóa, kể cả khi tất cả đã xóa mềm.

## Cách xử lý

- Razor Pages trong `src/CloneEbay.Admin.Web/Pages/{Users,Products,Categories}` áp dụng policy của TV1 trên cả GET và POST. Mỗi trang lấy ID quản trị viên từ phiên đăng nhập. Các form POST dùng antiforgery của Razor Pages.
- `UserModerationService` kiểm tra quyền thao tác trên đối tượng người mua hoặc người bán. Người dùng chưa có bản ghi kiểm duyệt được xem là chờ duyệt. Lý do khóa bắt buộc, tối đa 500 ký tự.
- `ProductModerationService` xử lý chuyển trạng thái Active → Hidden, Active/Hidden → Removed và Hidden/Removed → Active. Ẩn và xóa cần lý do tối đa 500 ký tự. Tên danh mục dài 1–100 ký tự, bỏ khoảng trắng ở hai đầu và kiểm tra trùng không phân biệt hoa thường.
- `UserRepository` và `ProductRepository` truy vấn bằng EF Core, phân trang 10 bản ghi cho danh sách người dùng và sản phẩm. Các thay đổi lưu vào UserModeration, ProductModeration hoặc Category cùng nhật ký SensitiveAuditLog trong một giao dịch.
- Phạm vi là Admin Portal. Ứng dụng mua bán riêng cần đọc các trạng thái này khi cho phép đăng nhập và hiển thị sản phẩm.

## Chạy kiểm thử tích hợp

Chạy trong Windows PowerShell tại thư mục solution với .NET 8, SQL Express, sqlcmd và quyền tạo database cục bộ. Cổng 51287 cần trống.

```powershell
dotnet build -c Release
powershell.exe -NoProfile -File .\tests\TV2.Integration.ps1
```

Script tạo database riêng tên `TV2_Test_<GUID>` trên `.\SQLEXPRESS`, nạp schema và dữ liệu mẫu, chạy web trên loopback rồi dừng tiến trình và xóa database tạm trong khối finally. Script chỉ đọc phần tạo bảng và dữ liệu trong file SQL. Tránh chạy lại toàn bộ file SQL trên database có dữ liệu cần giữ vì đầu file có lệnh xóa CloneEbayDB.

30 kiểm tra bao gồm đăng nhập ba vai trò, lọc và phân trang, thay đổi trạng thái, dữ liệu không hợp lệ, quyền truy cập, nhật ký và hoàn tác khi ghi nhật ký thất bại.
