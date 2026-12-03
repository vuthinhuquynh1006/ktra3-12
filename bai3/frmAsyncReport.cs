using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SupermarketApp
{
    /// <summary>Một dòng kết quả báo cáo doanh thu theo loại hàng.</summary>
    public class ReportRow
    {
        public string Category { get; set; }
        public int ProductCount { get; set; }
        public int UnitsSold { get; set; }
        public decimal Revenue { get; set; }
    }

    /// <summary>Một dòng nhật ký đồng bộ thời gian thực.</summary>
    public class SyncLogEntry
    {
        public string Time { get; set; }
        public decimal Rate { get; set; }
        public int NewOrders { get; set; }
        public string Note { get; set; }
    }

    public class frmAsyncReport : Form
    {
        // ====== Controls ======
        private Panel pnlTop;
        private Button btnLoad, btnCancel, btnTestUi, btnToggleSync;
        private Label lblReportStatus, lblClickCount;

        private GroupBox grpReport, grpSync;
        private DataGridView dgvReport, dgvSyncLog;
        private Label lblTotal, lblRate, lblOrders;

        // ====== Dữ liệu / luồng ======
        private readonly BindingList<SyncLogEntry> _syncLog = new BindingList<SyncLogEntry>();
        private readonly CultureInfo _vn = new CultureInfo("vi-VN");

        private CancellationTokenSource _reportCts;   // hủy tác vụ tải báo cáo
        private CancellationTokenSource _syncCts;     // dừng vòng lặp đồng bộ nền
        private int _clickCount = 0;
        private int _totalNewOrders = 0;              // chỉ được truy cập trên UI thread
        private static double _sink;                  // chống trình biên dịch tối ưu bỏ vòng lặp tính toán

        private frmMain MainForm => MdiParent as frmMain;

        public frmAsyncReport()
        {
            BuildUi();
            ConfigureGrids();

            Shown += (s, e) => StartSync();        // Scenario C: tự chạy đồng bộ nền khi mở form
            FormClosing += frmAsyncReport_FormClosing;
        }

        // =====================================================================
        // DỰNG GIAO DIỆN
        // =====================================================================
        private void BuildUi()
        {
            Text = "Thống kê Doanh thu & Đồng bộ dữ liệu";
            Name = "frmAsyncReport";
            ClientSize = new Size(960, 640);
            Font = new Font("Segoe UI", 10F);

            // ---- Thanh nút phía trên ----
            pnlTop = new Panel { Dock = DockStyle.Top, Height = 95 };

            btnLoad = new Button { Name = "btnLoad", Text = "Tải Báo Cáo Doanh Thu", Left = 15, Top = 10, Width = 210, Height = 36 };
            btnCancel = new Button { Name = "btnCancel", Text = "Hủy tải", Left = 235, Top = 10, Width = 100, Height = 36, Enabled = false };
            btnTestUi = new Button { Name = "btnTestUi", Text = "Bấm thử (test UI không đơ)", Left = 345, Top = 10, Width = 210, Height = 36 };
            btnToggleSync = new Button { Name = "btnToggleSync", Text = "Dừng đồng bộ", Left = 565, Top = 10, Width = 150, Height = 36 };

            lblReportStatus = new Label { Text = "Chưa tải báo cáo.", Left = 15, Top = 58, AutoSize = true };
            lblClickCount = new Label { Text = "Số lần bấm thử: 0", Left = 345, Top = 58, AutoSize = true };

            pnlTop.Controls.AddRange(new Control[] { btnLoad, btnCancel, btnTestUi, btnToggleSync, lblReportStatus, lblClickCount });

            // ---- Khu báo cáo (Fill) ----
            grpReport = new GroupBox { Text = "Báo cáo doanh thu theo loại hàng", Dock = DockStyle.Fill };
            dgvReport = new DataGridView { Name = "dgvReport", Dock = DockStyle.Fill };
            lblTotal = new Label { Dock = DockStyle.Bottom, Height = 30, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 10F, FontStyle.Bold) };
            grpReport.Controls.Add(dgvReport);
            grpReport.Controls.Add(lblTotal);

            // ---- Khu đồng bộ thời gian thực (Bottom) ----
            grpSync = new GroupBox { Text = "Đồng bộ thời gian thực (chạy ngầm, cập nhật mỗi 2 giây)", Dock = DockStyle.Bottom, Height = 250 };
            var pnlSyncInfo = new Panel { Dock = DockStyle.Top, Height = 40 };
            lblRate = new Label { Text = "Tỷ giá USD/VND: ...", Left = 10, Top = 10, AutoSize = true, Font = new Font("Segoe UI", 11F, FontStyle.Bold), ForeColor = Color.SeaGreen };
            lblOrders = new Label { Text = "Đơn hàng mới: ...", Left = 360, Top = 10, AutoSize = true, Font = new Font("Segoe UI", 11F, FontStyle.Bold), ForeColor = Color.SteelBlue };
            pnlSyncInfo.Controls.AddRange(new Control[] { lblRate, lblOrders });

            dgvSyncLog = new DataGridView { Name = "dgvSyncLog", Dock = DockStyle.Fill };
            grpSync.Controls.Add(dgvSyncLog);
            grpSync.Controls.Add(pnlSyncInfo);

            // Fill add trước, Bottom, rồi Top
            Controls.Add(grpReport);
            Controls.Add(grpSync);
            Controls.Add(pnlTop);

            btnLoad.Click += btnLoad_Click;
            btnCancel.Click += (s, e) => _reportCts?.Cancel();
            btnTestUi.Click += (s, e) => lblClickCount.Text = "Số lần bấm thử: " + (++_clickCount);
            btnToggleSync.Click += btnToggleSync_Click;
        }

        private void ConfigureGrids()
        {
            StyleGrid(dgvReport);
            dgvReport.Columns.Add(TextCol("colCat", "Loại hàng", nameof(ReportRow.Category), 35));
            dgvReport.Columns.Add(TextCol("colCount", "Số mặt hàng", nameof(ReportRow.ProductCount), 15, DataGridViewContentAlignment.MiddleCenter));
            dgvReport.Columns.Add(TextCol("colUnits", "Đã bán (SL)", nameof(ReportRow.UnitsSold), 20, DataGridViewContentAlignment.MiddleCenter));
            var rev = TextCol("colRevenue", "Doanh thu", nameof(ReportRow.Revenue), 30, DataGridViewContentAlignment.MiddleRight);
            rev.DefaultCellStyle.Format = "C0";
            rev.DefaultCellStyle.FormatProvider = _vn;
            dgvReport.Columns.Add(rev);

            StyleGrid(dgvSyncLog);
            dgvSyncLog.Columns.Add(TextCol("colTime", "Thời gian", nameof(SyncLogEntry.Time), 22));
            var rate = TextCol("colRate", "Tỷ giá USD/VND", nameof(SyncLogEntry.Rate), 22, DataGridViewContentAlignment.MiddleRight);
            rate.DefaultCellStyle.Format = "N0";
            rate.DefaultCellStyle.FormatProvider = _vn;
            dgvSyncLog.Columns.Add(rate);
            dgvSyncLog.Columns.Add(TextCol("colNew", "Đơn mới", nameof(SyncLogEntry.NewOrders), 14, DataGridViewContentAlignment.MiddleCenter));
            dgvSyncLog.Columns.Add(TextCol("colNote", "Ghi chú", nameof(SyncLogEntry.Note), 42));

            dgvSyncLog.DataSource = _syncLog;
        }

        private static void StyleGrid(DataGridView g)
        {
            g.AutoGenerateColumns = false;
            g.ReadOnly = true;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.MultiSelect = false;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.AllowUserToResizeRows = false;
            g.RowHeadersVisible = false;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.BackgroundColor = Color.White;
            g.EnableHeadersVisualStyles = false;
            g.ColumnHeadersDefaultCellStyle.BackColor = Color.SteelBlue;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.ColumnHeadersHeight = 32;
            g.AlternatingRowsDefaultCellStyle.BackColor = Color.AliceBlue;
        }

        private static DataGridViewTextBoxColumn TextCol(string name, string header, string prop, float weight,
            DataGridViewContentAlignment align = DataGridViewContentAlignment.MiddleLeft)
        {
            var c = new DataGridViewTextBoxColumn { Name = name, HeaderText = header, DataPropertyName = prop, FillWeight = weight };
            c.DefaultCellStyle.Alignment = align;
            return c;
        }

        // =====================================================================
        // SCENARIO B: TẢI BÁO CÁO BẤT ĐỒNG BỘ (async / await + Task.Run)
        // =====================================================================
        private async void btnLoad_Click(object sender, EventArgs e)
        {
            var main = MainForm;   // giữ tham chiếu: nếu form bị đóng giữa chừng, MdiParent sẽ thành null

            // --- Phần chạy trên UI Thread (trước khi await) ---
            btnLoad.Enabled = false;          // chặn bấm lặp
            btnCancel.Enabled = true;
            lblReportStatus.Text = "Đang tải báo cáo... 0%";
            lblTotal.Text = "";
            main?.BeginBusy("Đang tải báo cáo doanh thu...");   // bật ProgressBar trên StatusStrip của Form cha

            // CHỤP DỮ LIỆU trên UI Thread rồi mới đẩy xuống thread phụ,
            // để thread phụ không đụng vào BindingList/Control đang dùng ở UI.
            var snapshot = DataStore.Products
                .Select(p => (Category: p.Category, Name: p.Name, Price: p.Price))
                .ToList();

            _reportCts = new CancellationTokenSource();
            var token = _reportCts.Token;

            // Progress<T> được tạo trên UI Thread -> callback luôn chạy lại trên UI Thread (an toàn)
            var progress = new Progress<int>(percent =>
            {
                if (IsDisposed) return;
                lblReportStatus.Text = $"Đang tải báo cáo... {percent}%";
                main?.ReportProgress(percent);
            });

            var sw = Stopwatch.StartNew();
            string endMessage = "Sẵn sàng";

            try
            {
                // Task.Run đẩy BuildReport xuống thread của ThreadPool.
                // 'await' trả quyền điều khiển về UI Thread -> UI không bị đơ.
                List<ReportRow> rows = await Task.Run(() => BuildReport(snapshot, progress, token), token);

                // --- Sau await: tự động quay lại UI Thread ---
                if (IsDisposed) return;

                dgvReport.DataSource = rows;
                decimal total = rows.Sum(r => r.Revenue);
                lblTotal.Text = $"Tổng doanh thu: {total.ToString("C0", _vn)}   |   Thời gian xử lý: {sw.Elapsed.TotalSeconds:0.0} giây";
                lblReportStatus.Text = "Tải báo cáo hoàn tất.";
                endMessage = "Đã tải xong báo cáo doanh thu";
            }
            catch (OperationCanceledException)
            {
                if (!IsDisposed) lblReportStatus.Text = "Đã hủy tải báo cáo.";
                endMessage = "Đã hủy tải báo cáo";
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                {
                    lblReportStatus.Text = "Lỗi khi tải báo cáo.";
                    MessageBox.Show("Lỗi: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                endMessage = "Lỗi khi tải báo cáo";
            }
            finally
            {
                main?.EndBusy(endMessage);   // tắt ProgressBar (hoặc giảm bộ đếm nếu còn tác vụ khác)
                if (!IsDisposed)
                {
                    btnLoad.Enabled = true;
                    btnCancel.Enabled = false;
                }
                _reportCts?.Dispose();
                _reportCts = null;
            }
        }

        /// <summary>
        /// Chạy trên THREAD PHỤ. TUYỆT ĐỐI không truy cập Control ở đây.
        /// Chỉ làm việc với dữ liệu snapshot và báo tiến độ qua IProgress.
        /// </summary>
        private static List<ReportRow> BuildReport(
            List<(string Category, string Name, decimal Price)> items,
            IProgress<int> progress,
            CancellationToken token)
        {
            const int steps = 20;

            for (int i = 1; i <= steps; i++)
            {
                token.ThrowIfCancellationRequested();   // cho phép hủy giữa chừng

                // Giả lập tính toán nặng (CPU-bound)
                double acc = 0;
                for (int k = 1; k < 1_500_000; k++)
                    acc += Math.Sqrt(k) * Math.Sin(k);
                _sink = acc;

                // Giả lập độ trễ truy xuất CSDL / mạng (I/O-bound) ~ 4 giây tổng cộng
                Thread.Sleep(190);

                progress.Report(i * 100 / steps);
            }

            // Giả lập số lượng đã bán của từng mặt hàng rồi gom theo loại
            var rnd = new Random();
            var sold = items.Select(it =>
            {
                int units = rnd.Next(5, 120);
                return (it.Category, Units: units, Revenue: units * it.Price);
            }).ToList();

            return sold
                .GroupBy(x => x.Category)
                .Select(g => new ReportRow
                {
                    Category = g.Key,
                    ProductCount = g.Count(),
                    UnitsSold = g.Sum(x => x.Units),
                    Revenue = g.Sum(x => x.Revenue)
                })
                .OrderByDescending(r => r.Revenue)
                .ToList();
        }

        // =====================================================================
        // SCENARIO C: ĐỒNG BỘ NỀN + CẬP NHẬT UI AN TOÀN TỪ THREAD PHỤ
        // =====================================================================
        private void StartSync()
        {
            if (_syncCts != null) return;   // đang chạy rồi

            _syncCts = new CancellationTokenSource();
            var token = _syncCts.Token;

            // Task.Run: vòng lặp chạy hoàn toàn trên ThreadPool
            Task.Run(() => SyncLoopAsync(token));

            btnToggleSync.Text = "Dừng đồng bộ";
            MainForm?.SetSyncInfo("Đồng bộ: đang chạy");
        }

        private void StopSync()
        {
            _syncCts?.Cancel();
            _syncCts = null;

            btnToggleSync.Text = "Bật đồng bộ";
            MainForm?.SetSyncInfo("Đồng bộ: đã dừng");
        }

        private void btnToggleSync_Click(object sender, EventArgs e)
        {
            if (_syncCts == null) StartSync();
            else StopSync();
        }

        /// <summary>Chạy trên THREAD PHỤ: mỗi 2 giây giả lập nhận tỷ giá và số đơn hàng mới.</summary>
        private async Task SyncLoopAsync(CancellationToken token)
        {
            var rnd = new Random();
            decimal rate = 25400m;

            try
            {
                while (!token.IsCancellationRequested)
                {
                    await Task.Delay(2000, token);      // chờ 2 giây (không chặn thread)

                    // "Dữ liệu mới" nhận được từ nguồn bên ngoài (giả lập)
                    rate += rnd.Next(-30, 31);
                    int newOrders = rnd.Next(0, 6);
                    DateTime time = DateTime.Now;

                    // KHÔNG được viết: lblRate.Text = ...  ở đây (đang ở thread phụ -> lỗi Cross-thread)
                    UpdateSyncUi(time, rate, newOrders);
                }
            }
            catch (OperationCanceledException) { /* dừng bình thường */ }
            catch (ObjectDisposedException) { /* form đã đóng */ }
            catch (InvalidOperationException) { /* handle đã bị hủy khi form đang đóng */ }
        }

        /// <summary>
        /// Hàm này có thể được gọi từ BẤT KỲ thread nào.
        /// Nếu đang ở thread phụ (InvokeRequired = true) thì tự gọi lại chính nó
        /// qua Invoke để chạy trên UI Thread, rồi mới đụng vào Control.
        /// </summary>
        private void UpdateSyncUi(DateTime time, decimal rate, int newOrders)
        {
            if (IsDisposed) return;

            if (InvokeRequired)
            {
                // Chuyển ngữ cảnh về UI Thread (this.Invoke = chờ UI Thread chạy xong mới đi tiếp)
                Invoke(new Action(() => UpdateSyncUi(time, rate, newOrders)));
                return;
            }

            // ===== Từ đây trở xuống: ĐÃ ở UI Thread, được phép truy cập Control =====
            _totalNewOrders += newOrders;

            lblRate.Text = $"Tỷ giá USD/VND: {rate.ToString("N0", _vn)}";
            lblOrders.Text = $"Đơn hàng mới: +{newOrders}   (tổng phiên: {_totalNewOrders})";

            _syncLog.Insert(0, new SyncLogEntry
            {
                Time = time.ToString("HH:mm:ss"),
                Rate = rate,
                NewOrders = newOrders,
                Note = newOrders > 0 ? $"Nhận {newOrders} đơn hàng mới" : "Không có đơn mới"
            });
            while (_syncLog.Count > 100) _syncLog.RemoveAt(_syncLog.Count - 1);
            dgvSyncLog.ClearSelection();

            // Cập nhật luôn StatusStrip của Form cha (vẫn đang ở UI Thread)
            MainForm?.SetSyncInfo($"Tỷ giá: {rate.ToString("N0", _vn)} | Đơn mới: +{newOrders}");
        }

        // =====================================================================
        // ĐÓNG FORM: DỌN DẸP LUỒNG NỀN
        // =====================================================================
        private void frmAsyncReport_FormClosing(object sender, FormClosingEventArgs e)
        {
            _reportCts?.Cancel();   // hủy tác vụ tải báo cáo nếu đang chạy
            StopSync();             // dừng vòng lặp đồng bộ nền
            MainForm?.SetSyncInfo("Đồng bộ: chưa chạy");
        }
    }
}
