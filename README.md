# MailBox

MailBox theo dõi Gmail Inbox, lưu email vào PostgreSQL và chuyển nội dung đến webhook theo địa chỉ người gửi. Dashboard cho phép xem nội dung thư, quản lý quy tắc gửi và theo dõi lỗi ở từng lượt xử lý.

Luồng xử lý đi từ Gmail qua Google Cloud Pub/Sub đến MailBox. Khi nhận thông báo, MailBox gọi Gmail API để lấy thư, lưu nội dung và tạo lượt gửi cho các quy tắc khớp. Thư đã lưu được nhận diện bằng Gmail message ID để tránh xử lý trùng.

## Cài đặt

Yêu cầu .NET 10 và một database PostgreSQL có sẵn. Bạn có thể chạy trực tiếp bằng .NET hoặc dùng Docker Compose.

```powershell
git clone https://github.com/tandattt/MailBox.git
cd MailBox
Copy-Item appsettings.example.json appsettings.json
```

### PostgreSQL và tài khoản admin

1. Trong `appsettings.json`, thay `Host`, `Port`, `Database`, `Username` và `Password` trong `ConnectionStrings.Mailbox` theo PostgreSQL của bạn.
2. Giữ `AdminBootstrap.Username` là `admin`. Nếu database chưa có admin, ứng dụng cần `PasswordSalt` và `PasswordHash` để tạo tài khoản lần đầu. Tạo chúng bằng PowerShell 7 với đoạn lệnh dưới đây, rồi chép hai giá trị vào `AdminBootstrap`. Mật khẩu bạn nhập sẽ dùng để đăng nhập.

```powershell
$mailboxPassword = Read-Host 'Mật khẩu admin' -MaskInput
$mailboxSalt = [System.Security.Cryptography.RandomNumberGenerator]::GetBytes(16)
$mailboxHash = [System.Security.Cryptography.Rfc2898DeriveBytes]::Pbkdf2(
    $mailboxPassword, $mailboxSalt, 210000,
    [System.Security.Cryptography.HashAlgorithmName]::SHA256, 32)
[pscustomobject]@{
    PasswordSalt = [Convert]::ToBase64String($mailboxSalt)
    PasswordHash = [Convert]::ToBase64String($mailboxHash)
}
```

Ứng dụng tự chạy EF migrations khi khởi động. Nếu cần cấu hình riêng cho từng môi trường, tạo `appsettings.Development.json` hoặc `appsettings.Production.json` và thêm các trường muốn ghi đè.

### Gmail và Pub/Sub

Trong phần `Gmail` của `appsettings.json`, thay các giá trị mẫu sau.

| Trường | Giá trị cần điền |
| --- | --- |
| `MailboxAddress` | Địa chỉ Gmail cần theo dõi. |
| `ClientId`, `ClientSecret` | Thông tin OAuth client trong Google Cloud project đã bật Gmail API. |
| `RefreshToken` | Refresh token được cấp khi Gmail trên đồng ý cho OAuth client đọc thư, ví dụ với scope `gmail.readonly`. |
| `TopicName` | Tên đầy đủ của topic, dạng `projects/PROJECT_ID/topics/TOPIC_ID`. |
| `AllowedSubscription` | Tên đầy đủ của subscription, dạng `projects/PROJECT_ID/subscriptions/SUBSCRIPTION_ID`. |
| `VerificationToken` | Chuỗi ngẫu nhiên do bạn tạo, dùng chung trong cấu hình MailBox và URL push. |
| `Enabled` | Đặt `true` khi đã điền các trường trên và muốn bật đồng bộ thư. |

Trong Google Cloud, cấp quyền Pub/Sub Publisher trên topic cho `gmail-api-push@system.gserviceaccount.com`. Tạo một **Push subscription** với payload dạng wrapped, trỏ đến `https://YOUR_DOMAIN/gmail/push?token=VERIFICATION_TOKEN`. Thay tên miền và token bằng giá trị của bạn. Nếu topic đang phục vụ app khác, tạo subscription riêng cho MailBox. [Hướng dẫn thiết lập Gmail push của Google](https://developers.google.com/workspace/gmail/api/guides/push).

Giữ `.env`, các file `appsettings` thật, key và refresh token trên máy chạy ứng dụng. `.env.example` và `appsettings.example.json` là hai file mẫu có thể đưa lên Git.

## Chạy ứng dụng

### .NET

```powershell
dotnet run --project Mailbox.csproj --launch-profile http
```

Mở [trang đăng nhập](http://localhost:5010/login). Để Pub/Sub gọi được ứng dụng, trỏ tên miền HTTPS công khai về cổng 5010 qua reverse proxy hoặc tunnel.

### Docker Compose

```powershell
Copy-Item .env.example .env
```

Điền `MAILBOX_DB_PASSWORD` và các biến `MAILBOX_DB_*` trong `.env`. Compose lấy kết nối PostgreSQL từ các biến này. Nếu PostgreSQL chạy trên máy host, có thể dùng `host.docker.internal`.

Compose gắn cả ba file `appsettings`. Nếu bạn chỉ dùng cấu hình trong file chính, tạo hai file ghi đè rỗng bằng lệnh sau.

```powershell
foreach ($configFile in @('appsettings.Development.json', 'appsettings.Production.json')) {
    if (!(Test-Path -LiteralPath $configFile)) {
        '{}' | Set-Content -LiteralPath $configFile -Encoding utf8
    }
}
docker compose up -d --build
docker compose logs -f mailbox
```

Mở [trang đăng nhập](http://localhost:5010/login) qua reverse proxy HTTPS khi chạy production. Mỗi Gmail Inbox nên có một worker đang hoạt động.

## Sử dụng

1. Đăng nhập bằng tài khoản `admin`. Trên Dashboard, kiểm tra Gmail watch và tạo quy tắc **From email → webhook URL**.
2. Dùng nút gửi thử để kiểm tra webhook, sau đó gửi một email mới từ địa chỉ khớp quy tắc vào Gmail đã cấu hình.
3. Mở `/logs` để xem nội dung text/HTML, thông báo Gmail và từng lượt gửi webhook. Nội dung tệp đính kèm chưa được tải.

Webhook nhận JSON gồm `eventId`, `messageId`, `mailbox`, `from`, `to`, `subject`, `bodyText`, `bodyHtml`, `receivedAtUtc` và `isTest`. Endpoint nhận nên xác minh `X-Mailbox-Signature` bằng secret của quy tắc, dùng `X-Mailbox-Event-Id` để bỏ qua lượt trùng và trả `2xx` khi xử lý thành công. Xem `/integration` để lấy ví dụ xác minh chữ ký.
