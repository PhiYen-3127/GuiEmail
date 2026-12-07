# GuiEmail

Chương trình gửi email có tiếng Việt và tệp đính kèm, có giao diện (WinForms), dùng MailKit qua Gmail SMTP (587, STARTTLS).

## Chạy
1. Cài .NET 10 SDK (Windows).
2. `dotnet run`
3. Nhập Gmail, **App password** (https://myaccount.google.com/apppasswords), người nhận, tiêu đề, nội dung, chọn tệp đính kèm, bấm "Gửi email".
4. Log giao thức hiện ở ô dưới cùng và lưu vào `smtp-log.txt`.

## Lưu ý
- Mật khẩu không nằm trong mã nguồn, nhập lúc chạy.
- Không commit `smtp-log.txt` (xem `.gitignore`).
