using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace SupermarketApp
{
    /// <summary>Form đăng nhập đơn giản (tài khoản demo) để có "người dùng đang đăng nhập".</summary>
    public class frmLogin : Form
    {
        private TextBox txtUser, txtPass;
        private Button btnLogin, btnCancel;
        private ErrorProvider errorProvider;

        // Tài khoản demo: tên đăng nhập -> mật khẩu
        private static readonly Dictionary<string, string> Accounts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "admin", "123456" },
            { "nhanvien", "123456" }
        };

        public string UserName { get; private set; } = "";

        public frmLogin()
        {
            Text = "Đăng nhập hệ thống siêu thị";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(380, 240);
            Font = new Font("Segoe UI", 10F);

            errorProvider = new ErrorProvider { BlinkStyle = ErrorBlinkStyle.NeverBlink };

            var lblTitle = new Label
            {
                Text = "ĐĂNG NHẬP",
                Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                ForeColor = Color.SteelBlue,
                AutoSize = true,
                Left = 120,
                Top = 15
            };

            var lblUser = new Label { Text = "Tài khoản:", Left = 30, Top = 70, AutoSize = true };
            txtUser = new TextBox { Left = 130, Top = 67, Width = 210 };

            var lblPass = new Label { Text = "Mật khẩu:", Left = 30, Top = 110, AutoSize = true };
            txtPass = new TextBox { Left = 130, Top = 107, Width = 210, UseSystemPasswordChar = true };

            var lblHint = new Label
            {
                Text = "Demo: admin / 123456",
                ForeColor = Color.Gray,
                Left = 130,
                Top = 140,
                AutoSize = true
            };

            btnLogin = new Button { Text = "Đăng nhập", Left = 130, Top = 175, Width = 100, Height = 34 };
            btnCancel = new Button { Text = "Thoát", Left = 240, Top = 175, Width = 100, Height = 34, DialogResult = DialogResult.Cancel };

            Controls.AddRange(new Control[] { lblTitle, lblUser, txtUser, lblPass, txtPass, lblHint, btnLogin, btnCancel });

            AcceptButton = btnLogin;   // Enter = Đăng nhập
            CancelButton = btnCancel;  // Esc = Thoát

            btnLogin.Click += btnLogin_Click;
            txtUser.TextChanged += (s, e) => errorProvider.SetError(txtUser, "");
            txtPass.TextChanged += (s, e) => errorProvider.SetError(txtPass, "");
        }

        private void btnLogin_Click(object sender, EventArgs e)
        {
            errorProvider.Clear();
            string user = txtUser.Text.Trim();

            if (user.Length == 0)
            {
                errorProvider.SetError(txtUser, "Vui lòng nhập tài khoản!");
                return;
            }
            if (txtPass.Text.Length == 0)
            {
                errorProvider.SetError(txtPass, "Vui lòng nhập mật khẩu!");
                return;
            }

            if (Accounts.TryGetValue(user, out string pass) && pass == txtPass.Text)
            {
                UserName = user;
                DialogResult = DialogResult.OK;   // đóng form và trả kết quả OK
            }
            else
            {
                MessageBox.Show("Sai tài khoản hoặc mật khẩu!", "Đăng nhập thất bại",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtPass.Clear();
                txtPass.Focus();
            }
        }
    }
}
