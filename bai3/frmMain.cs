using System;
using System.Collections.Generic;
using System.Text;
using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace SupermarketApp
{
    /// <summary>Form cha MDI: menu điều hướng + StatusStrip (user, đồng bộ, ProgressBar dùng chung).</summary>
    public class frmMain : Form
    {
        // ====== Menu ======
        private MenuStrip menuStrip;
        private ToolStripMenuItem mnuSystem, mnuLogout, mnuExit;
        private ToolStripMenuItem mnuCatalog, mnuProducts, mnuStock;
        private ToolStripMenuItem mnuReport, mnuRevenue;
        private ToolStripMenuItem mnuWindow, mnuCascade, mnuTileH, mnuTileV;

        // ====== StatusStrip ======
        private StatusStrip statusStrip;
        private ToolStripStatusLabel lblUser, lblSync, lblStatus;
        private ToolStripProgressBar progressBar;

        private readonly string _userName;
        private int _busyCount = 0;   // đếm số tác vụ nặng đang chạy (ProgressBar dùng chung)

        public bool IsLoggingOut { get; private set; }

        public frmMain(string userName)
        {
            _userName = userName;
            BuildUi();
        }

        // =====================================================================
        // DỰNG GIAO DIỆN
        // =====================================================================
        private void BuildUi()
        {
            Text = "Hệ thống quản lý siêu thị";
            Name = "frmMain";
            IsMdiContainer = true;                 // BẮT BUỘC: biến form thành MDI container
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1200, 750);
            WindowState = FormWindowState.Maximized;
            Font = new Font("Segoe UI", 10F);

            BuildMenu();
            BuildStatusStrip();

            // Menu add sau cùng -> nằm sát mép trên; StatusStrip nằm sát mép dưới
            Controls.Add(statusStrip);
            Controls.Add(menuStrip);
            MainMenuStrip = menuStrip;

            FormClosing += frmMain_FormClosing;
        }

        private void BuildMenu()
        {
            menuStrip = new MenuStrip();

            // --- Hệ thống ---
            mnuLogout = new ToolStripMenuItem("Đăng xuất");
            mnuExit = new ToolStripMenuItem("Thoát") { ShortcutKeys = Keys.Alt | Keys.F4 };
            mnuSystem = new ToolStripMenuItem("Hệ thống");
            mnuSystem.DropDownItems.AddRange(new ToolStripItem[] { mnuLogout, new ToolStripSeparator(), mnuExit });

            // --- Danh mục ---
            mnuProducts = new ToolStripMenuItem("Quản lý Sản phẩm");
            mnuStock = new ToolStripMenuItem("Quản lý Nhập xuất");
            mnuCatalog = new ToolStripMenuItem("Danh mục");
            mnuCatalog.DropDownItems.AddRange(new ToolStripItem[] { mnuProducts, mnuStock });

            // --- Báo cáo ---
            mnuRevenue = new ToolStripMenuItem("Thống kê Doanh thu");
            mnuReport = new ToolStripMenuItem("Báo cáo");
            mnuReport.DropDownItems.Add(mnuRevenue);

            // --- Cửa sổ ---
            mnuCascade = new ToolStripMenuItem("Cascade");
            mnuTileH = new ToolStripMenuItem("Tile Horizontal");
            mnuTileV = new ToolStripMenuItem("Tile Vertical");
            mnuWindow = new ToolStripMenuItem("Cửa sổ");
            mnuWindow.DropDownItems.AddRange(new ToolStripItem[] { mnuCascade, mnuTileH, mnuTileV });

            menuStrip.Items.AddRange(new ToolStripItem[] { mnuSystem, mnuCatalog, mnuReport, mnuWindow });
            menuStrip.MdiWindowListItem = mnuWindow;   // tự liệt kê các Form con đang mở trong menu Cửa sổ

            // --- Sự kiện ---
            mnuLogout.Click += mnuLogout_Click;
            mnuExit.Click += (s, e) => Close();

            // Scenario A: mở Form con theo kiểu "đã mở thì Activate, chưa thì tạo mới"
            mnuProducts.Click += (s, e) => OpenChild<frmProductCatalog>();
            mnuStock.Click += (s, e) => OpenChild<frmStockMovement>();
            mnuRevenue.Click += (s, e) => OpenChild<frmAsyncReport>();

            mnuCascade.Click += (s, e) => LayoutMdi(MdiLayout.Cascade);
            mnuTileH.Click += (s, e) => LayoutMdi(MdiLayout.TileHorizontal);
            mnuTileV.Click += (s, e) => LayoutMdi(MdiLayout.TileVertical);
        }

        private void BuildStatusStrip()
        {
            statusStrip = new StatusStrip();

            lblUser = new ToolStripStatusLabel
            {
                Text = "Người dùng: " + _userName,
                BorderSides = ToolStripStatusLabelBorderSides.Right
            };

            lblSync = new ToolStripStatusLabel
            {
                Text = "Đồng bộ: chưa chạy",
                BorderSides = ToolStripStatusLabelBorderSides.Right
            };

            lblStatus = new ToolStripStatusLabel
            {
                Text = "Sẵn sàng",
                Spring = true,
                TextAlign = ContentAlignment.MiddleLeft
            };

            progressBar = new ToolStripProgressBar
            {
                Width = 180,
                Visible = false,
                Minimum = 0,
                Maximum = 100
            };

            statusStrip.Items.AddRange(new ToolStripItem[] { lblUser, lblSync, lblStatus, progressBar });
        }

        // =====================================================================
        // SCENARIO A: MỞ FORM CON (SINGLE INSTANCE)
        // =====================================================================
        private void OpenChild<T>() where T : Form, new()
        {
            // Tìm Form con cùng kiểu đang mở
            T form = MdiChildren.OfType<T>().FirstOrDefault();

            if (form == null || form.IsDisposed)
            {
                form = new T();
                form.MdiParent = this;   // nhúng vào Form cha
                form.Show();
            }
            else
            {
                if (form.WindowState == FormWindowState.Minimized)
                    form.WindowState = FormWindowState.Normal;
                form.Activate();         // đưa lên trước
            }
        }

        // =====================================================================
        // API CHO FORM CON: PROGRESSBAR DÙNG CHUNG + STATUS
        // (các hàm tự kiểm tra InvokeRequired nên gọi từ thread nào cũng an toàn)
        // =====================================================================
        public void BeginBusy(string message)
        {
            if (InvokeRequired) { Invoke(new Action(() => BeginBusy(message))); return; }

            _busyCount++;
            lblStatus.Text = message;
            progressBar.Visible = true;
            progressBar.Style = ProgressBarStyle.Marquee;   // chạy qua lại khi chưa biết % tiến độ
            progressBar.MarqueeAnimationSpeed = 30;
        }

        public void ReportProgress(int percent)
        {
            if (InvokeRequired) { Invoke(new Action(() => ReportProgress(percent))); return; }

            progressBar.Style = ProgressBarStyle.Continuous;
            progressBar.Value = Math.Max(0, Math.Min(100, percent));
        }

        public void EndBusy(string message = "Sẵn sàng")
        {
            if (InvokeRequired) { Invoke(new Action(() => EndBusy(message))); return; }

            _busyCount = Math.Max(0, _busyCount - 1);
            lblStatus.Text = message;

            if (_busyCount == 0)   // chỉ ẩn khi KHÔNG còn tác vụ nặng nào
            {
                progressBar.Visible = false;
                progressBar.Style = ProgressBarStyle.Continuous;
                progressBar.Value = 0;
            }
        }

        public void SetSyncInfo(string text)
        {
            if (InvokeRequired) { Invoke(new Action(() => SetSyncInfo(text))); return; }
            lblSync.Text = text;
        }

        // =====================================================================
        // ĐĂNG XUẤT / THOÁT
        // =====================================================================
        private void mnuLogout_Click(object sender, EventArgs e)
        {
            var r = MessageBox.Show("Bạn có chắc chắn muốn đăng xuất không?", "Đăng xuất",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (r == DialogResult.Yes)
            {
                IsLoggingOut = true;   // báo cho Program quay lại màn hình đăng nhập
                Close();
            }
        }

        private void frmMain_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (IsLoggingOut) return;                          // đăng xuất đã hỏi rồi
            if (e.CloseReason != CloseReason.UserClosing) return;   // tắt máy... không hỏi

            var r = MessageBox.Show("Bạn có chắc chắn muốn thoát chương trình không?", "Xác nhận thoát",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (r == DialogResult.No) e.Cancel = true;
        }
    }
}


