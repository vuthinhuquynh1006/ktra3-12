using System;
using System.Windows.Forms;

namespace SupermarketApp
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Vòng lặp: Đăng nhập -> Form chính -> (Đăng xuất thì quay lại Đăng nhập)
            while (true)
            {
                string userName;
                using (var login = new frmLogin())
                {
                    if (login.ShowDialog() != DialogResult.OK) break;   // bấm Thoát
                    userName = login.UserName;
                }

                var main = new frmMain(userName);
                Application.Run(main);

                if (!main.IsLoggingOut) break;   // đóng form bình thường -> thoát hẳn
            }
        }
    }
}
