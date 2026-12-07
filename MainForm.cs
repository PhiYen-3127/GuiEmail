using System.Text;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace GuiEmail;

public class MainForm : Form
{
    private readonly TextBox txtName = new() { Text = "Nguyễn Văn An" };
    private readonly TextBox txtEmail = new();
    private readonly TextBox txtAppPassword = new() { UseSystemPasswordChar = true };
    private readonly TextBox txtTo = new();
    private readonly TextBox txtSubject = new() { Text = "Thông báo học phí học kỳ 1" };
    private readonly TextBox txtBody = new()
    {
        Multiline = true,
        ScrollBars = ScrollBars.Vertical,
        Text = "Chào em,\r\n\r\nThầy gửi em bảng điểm đính kèm. Chúc em học tốt!\r\n\r\n.\r\nDòng trên chỉ có một dấu chấm (kiểm tra dot-stuffing)."
    };
    private readonly ListBox lstFiles = new() { Height = 60 };
    private readonly Button btnAttach = new() { Text = "Đính kèm...", AutoSize = true };
    private readonly Button btnRemove = new() { Text = "Bỏ file chọn", AutoSize = true };
    private readonly Button btnSend = new() { Text = "Gửi email", AutoSize = true };
    private readonly TextBox txtLog = new()
    {
        Multiline = true,
        ScrollBars = ScrollBars.Both,
        ReadOnly = true,
        WordWrap = false,
        Font = new Font("Consolas", 9F)
    };
    private readonly Label lblStatus = new() { AutoSize = true, Text = "Sẵn sàng." };

    public MainForm()
    {
        Text = "Gửi email (MailKit + Gmail SMTP)";
        Width = 900;
        Height = 780;
        StartPosition = FormStartPosition.CenterScreen;

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            Padding = new Padding(10)
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        void Row(string label, Control c, bool fill = false, float percent = 0)
        {
            grid.RowCount++;
            grid.RowStyles.Add(fill
                ? new RowStyle(SizeType.Percent, percent)
                : new RowStyle(SizeType.AutoSize));
            grid.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left | AnchorStyles.Top, Margin = new Padding(3, 7, 10, 3) },
                0, grid.RowCount - 1);
            c.Dock = DockStyle.Fill;
            grid.Controls.Add(c, 1, grid.RowCount - 1);
        }

        Row("Tên hiển thị:", txtName);
        Row("Gmail của bạn:", txtEmail);
        Row("App password:", txtAppPassword);
        Row("Người nhận:", txtTo);
        Row("Tiêu đề:", txtSubject);
        Row("Nội dung:", txtBody, true, 30);

        var filePanel = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight };
        filePanel.Controls.AddRange(new Control[] { btnAttach, btnRemove });
        var fileBox = new Panel { Height = 100 };
        lstFiles.Dock = DockStyle.Fill;
        filePanel.Dock = DockStyle.Top;
        fileBox.Controls.Add(lstFiles);
        fileBox.Controls.Add(filePanel);
        Row("Tệp đính kèm:", fileBox);

        var sendPanel = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight };
        sendPanel.Controls.AddRange(new Control[] { btnSend, lblStatus });
        lblStatus.Margin = new Padding(15, 8, 0, 0);
        Row("", sendPanel);

        Row("Log SMTP:", txtLog, true, 40);

        Controls.Add(grid);

        btnAttach.Click += BtnAttach_Click;
        btnRemove.Click += (_, _) =>
        {
            if (lstFiles.SelectedIndex >= 0) lstFiles.Items.RemoveAt(lstFiles.SelectedIndex);
        };
        btnSend.Click += BtnSend_Click;
    }

    private void BtnAttach_Click(object? sender, EventArgs e)
    {
        using var dlg = new OpenFileDialog { Multiselect = true, Title = "Chọn tệp đính kèm" };
        if (dlg.ShowDialog(this) == DialogResult.OK)
            foreach (var f in dlg.FileNames) lstFiles.Items.Add(f);
    }

    private async void BtnSend_Click(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(txtEmail.Text) || string.IsNullOrWhiteSpace(txtAppPassword.Text) ||
            string.IsNullOrWhiteSpace(txtTo.Text))
        {
            MessageBox.Show("Cần nhập Gmail, App password và người nhận.");
            return;
        }

        btnSend.Enabled = false;
        lblStatus.Text = "Đang gửi...";
        txtLog.Clear();
        using var logStream = new MemoryStream();

        try
        {
            // 1. Dựng lá thư. MimeKit tự mã hoá tiêu đề tiếng Việt (RFC 2047),
            //    nội dung (quoted-printable/base64) và tệp đính kèm (base64).
            var thu = new MimeMessage();
            thu.From.Add(new MailboxAddress(txtName.Text, txtEmail.Text.Trim()));
            foreach (var addr in txtTo.Text.Split(new[] { ',', ';' },
                         StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                thu.To.Add(MailboxAddress.Parse(addr));
            thu.Subject = txtSubject.Text;

            var than = new BodyBuilder { TextBody = txtBody.Text };
            foreach (string path in lstFiles.Items) than.Attachments.Add(path);
            thu.Body = than.ToMessageBody();

            // 2. Gửi qua Gmail, cổng 587 + STARTTLS.
            //    RedactSecrets = false để log hiện đủ AUTH (phục vụ bài nộp) -> nhớ che mật khẩu khi chụp ảnh.
            var logger = new ProtocolLogger(logStream, true) { RedactSecrets = false };
            using (var may = new SmtpClient(logger))
            {
                await may.ConnectAsync("smtp.gmail.com", 587, SecureSocketOptions.StartTls);
                await may.AuthenticateAsync(txtEmail.Text.Trim(), txtAppPassword.Text.Replace(" ", ""));
                await may.SendAsync(thu);
                await may.DisconnectAsync(true);
            }

            lblStatus.Text = "Gửi thành công.";
        }
        catch (Exception ex)
        {
            lblStatus.Text = "Lỗi: " + ex.Message;
            MessageBox.Show(ex.Message, "Gửi thất bại", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            string log = Encoding.UTF8.GetString(logStream.ToArray());
            txtLog.Text = log.Replace("\r\n", "\n").Replace("\n", "\r\n");
            try { File.WriteAllText("smtp-log.txt", log); } catch { /* bỏ qua */ }
            btnSend.Enabled = true;
        }
    }
}
