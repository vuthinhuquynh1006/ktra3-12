using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace InventoryManagerApp
{
    public class frmInventoryManager : Form
    {
        // ====== Menu / Tool / Status ======
        private MenuStrip menuStrip;
        private ToolStripMenuItem mnuSystem, mnuOpenFile, mnuSaveReport, mnuExit;
        private ToolStripMenuItem mnuTools, mnuImportCsv, mnuExportCsv;

        private ToolStrip toolStrip;
        private ToolStripButton tsbOpen, tsbSaveReport, tsbImport, tsbExport, tsbExit;

        private StatusStrip statusStrip;
        private ToolStripStatusLabel lblCount, lblTotalQty, lblTotalValue, lblClock;
        private System.Windows.Forms.Timer clockTimer;

        // ====== Nhập liệu ======
        private GroupBox grpInput;
        private TextBox txtProductId, txtProductName, txtPrice, txtImagePath;
        private ComboBox cboCategory;
        private NumericUpDown numQuantity;
        private PictureBox picProductImage;
        private Button btnChooseImage;

        private Panel pnlButtons;
        private Button btnAdd, btnUpdate, btnDelete, btnClear;

        private DataGridView dgvProducts;
        private ErrorProvider errorProvider;

        // ====== Dữ liệu ======
        private readonly BindingList<Product> _products = new BindingList<Product>();
        private readonly BindingSource _bindingSource = new BindingSource();
        private int _idCounter = 0;
        private string _currentImagePath = "";   // đường dẫn ảnh đang chọn trên form
        private readonly CultureInfo _vn = new CultureInfo("vi-VN");

        public frmInventoryManager()
        {
            BuildUi();
            ConfigureGrid();
            ConfigureBinding();
            LoadSampleData();
            ClearForm();
            UpdateStatus();
        }

        // =====================================================================
        // 1. DỰNG GIAO DIỆN
        // =====================================================================
        private void BuildUi()
        {
            Text = "Quản lý kho & xuất báo cáo";
            Name = "frmInventoryManager";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1050, 650);
            MinimumSize = new Size(1000, 600);
            Font = new Font("Segoe UI", 10F);

            errorProvider = new ErrorProvider { BlinkStyle = ErrorBlinkStyle.NeverBlink };

            BuildMenu();
            BuildToolStrip();
            BuildStatusStrip();
            BuildInputArea();

            dgvProducts = new DataGridView { Name = "dgvProducts", Dock = DockStyle.Fill };

            pnlButtons = new Panel { Dock = DockStyle.Top, Height = 55 };
            btnAdd = MakeButton("btnAdd", "Thêm mới", 20);
            btnUpdate = MakeButton("btnUpdate", "Cập nhật", 160);
            btnDelete = MakeButton("btnDelete", "Xóa", 300);
            btnClear = MakeButton("btnClear", "Làm mới / Hủy", 440);
            btnClear.Width = 140;
            pnlButtons.Controls.AddRange(new Control[] { btnAdd, btnUpdate, btnDelete, btnClear });

            // Thứ tự Add quan trọng với Dock: Fill trước, các control Top/Bottom sau.
            // Control add SAU sẽ nằm sát mép hơn (menu add cuối -> nằm trên cùng).
            Controls.Add(dgvProducts);
            Controls.Add(pnlButtons);
            Controls.Add(grpInput);
            Controls.Add(statusStrip);
            Controls.Add(toolStrip);
            Controls.Add(menuStrip);
            MainMenuStrip = menuStrip;

            // Sự kiện nút
            btnAdd.Click += btnAdd_Click;
            btnUpdate.Click += btnUpdate_Click;
            btnDelete.Click += btnDelete_Click;
            btnClear.Click += (s, e) => ClearForm();
            btnChooseImage.Click += btnChooseImage_Click;

            // Sự kiện grid
            dgvProducts.SelectionChanged += dgvProducts_SelectionChanged;

            // Xóa icon lỗi khi người dùng sửa lại
            txtProductName.TextChanged += (s, e) => errorProvider.SetError(txtProductName, "");
            cboCategory.SelectedIndexChanged += (s, e) => errorProvider.SetError(cboCategory, "");
            txtPrice.TextChanged += (s, e) => errorProvider.SetError(txtPrice, "");

            // Đóng form -> hỏi xác nhận
            FormClosing += frmInventoryManager_FormClosing;
        }

        private void BuildMenu()
        {
            menuStrip = new MenuStrip();

            mnuOpenFile = new ToolStripMenuItem("Open File...") { ShortcutKeys = Keys.Control | Keys.O };
            mnuSaveReport = new ToolStripMenuItem("Save Report...") { ShortcutKeys = Keys.Control | Keys.S };
            mnuExit = new ToolStripMenuItem("Exit") { ShortcutKeys = Keys.Alt | Keys.F4 };
            mnuSystem = new ToolStripMenuItem("System");
            mnuSystem.DropDownItems.AddRange(new ToolStripItem[]
            {
                mnuOpenFile, mnuSaveReport, new ToolStripSeparator(), mnuExit
            });

            mnuImportCsv = new ToolStripMenuItem("Import CSV...") { ShortcutKeys = Keys.Control | Keys.I };
            mnuExportCsv = new ToolStripMenuItem("Export CSV...") { ShortcutKeys = Keys.Control | Keys.E };
            mnuTools = new ToolStripMenuItem("Tools");
            mnuTools.DropDownItems.AddRange(new ToolStripItem[] { mnuImportCsv, mnuExportCsv });

            menuStrip.Items.AddRange(new ToolStripItem[] { mnuSystem, mnuTools });

            mnuOpenFile.Click += (s, e) => OpenDataFile();
            mnuSaveReport.Click += (s, e) => SaveReport();
            mnuExit.Click += (s, e) => Close();            // Close() sẽ kích hoạt FormClosing
            mnuImportCsv.Click += (s, e) => ImportCsv();
            mnuExportCsv.Click += (s, e) => ExportCsv();
        }

        private void BuildToolStrip()
        {
            toolStrip = new ToolStrip { ImageScalingSize = new Size(24, 24), GripStyle = ToolStripGripStyle.Hidden };

            tsbOpen = MakeToolButton("Open", "Mở file dữ liệu (Ctrl+O)", Color.SteelBlue, "O");
            tsbSaveReport = MakeToolButton("Save Report", "Lưu báo cáo (Ctrl+S)", Color.SeaGreen, "S");
            tsbImport = MakeToolButton("Import CSV", "Nhập từ CSV (Ctrl+I)", Color.DarkOrange, "↓");
            tsbExport = MakeToolButton("Export CSV", "Xuất ra CSV (Ctrl+E)", Color.MediumPurple, "↑");
            tsbExit = MakeToolButton("Exit", "Thoát chương trình", Color.Firebrick, "X");

            toolStrip.Items.AddRange(new ToolStripItem[]
            {
                tsbOpen, tsbSaveReport, new ToolStripSeparator(), tsbImport, tsbExport, new ToolStripSeparator(), tsbExit
            });

            tsbOpen.Click += (s, e) => OpenDataFile();
            tsbSaveReport.Click += (s, e) => SaveReport();
            tsbImport.Click += (s, e) => ImportCsv();
            tsbExport.Click += (s, e) => ExportCsv();
            tsbExit.Click += (s, e) => Close();
        }

        private ToolStripButton MakeToolButton(string text, string tip, Color color, string glyph)
        {
            return new ToolStripButton
            {
                Text = text,
                ToolTipText = tip,
                Image = MakeIcon(color, glyph),
                DisplayStyle = ToolStripItemDisplayStyle.ImageAndText,
                TextImageRelation = TextImageRelation.ImageBeforeText
            };
        }

        /// <summary>Vẽ icon tròn màu có ký hiệu bằng GDI+ (không cần file ảnh ngoài).</summary>
        private Image MakeIcon(Color color, string glyph)
        {
            var bmp = new Bitmap(24, 24);
            using (var g = Graphics.FromImage(bmp))
            using (var brush = new SolidBrush(color))
            using (var font = new Font("Segoe UI Symbol", 11F, FontStyle.Bold))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                g.FillEllipse(brush, 1, 1, 22, 22);
                g.DrawString(glyph, font, Brushes.White, new RectangleF(0, 0, 24, 25), sf);
            }
            return bmp;
        }

        private void BuildStatusStrip()
        {
            statusStrip = new StatusStrip();
            lblCount = new ToolStripStatusLabel { BorderSides = ToolStripStatusLabelBorderSides.Right };
            lblTotalQty = new ToolStripStatusLabel { BorderSides = ToolStripStatusLabelBorderSides.Right };
            lblTotalValue = new ToolStripStatusLabel { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
            lblClock = new ToolStripStatusLabel();
            statusStrip.Items.AddRange(new ToolStripItem[] { lblCount, lblTotalQty, lblTotalValue, lblClock });

            // Đồng hồ thời gian thực
            clockTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            clockTimer.Tick += (s, e) => lblClock.Text = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");
            lblClock.Text = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");
            clockTimer.Start();
        }

        private void BuildInputArea()
        {
            grpInput = new GroupBox { Text = "Thông tin sản phẩm", Dock = DockStyle.Top, Height = 235 };

            // Cột trái
            AddLabel("Mã sản phẩm:", 20, 33);
            txtProductId = new TextBox { Name = "txtProductId", Left = 130, Top = 30, Width = 200, ReadOnly = true, BackColor = SystemColors.Control };

            AddLabel("Tên sản phẩm:", 20, 73);
            txtProductName = new TextBox { Name = "txtProductName", Left = 130, Top = 70, Width = 200 };

            AddLabel("Loại sản phẩm:", 20, 113);
            cboCategory = new ComboBox { Name = "cboCategory", Left = 130, Top = 110, Width = 200, DropDownStyle = ComboBoxStyle.DropDownList };
            cboCategory.Items.AddRange(new object[]
            {
                "Điện thoại", "Laptop", "Máy tính bảng", "Phụ kiện", "Thiết bị mạng", "Đồ gia dụng thông minh"
            });

            // Cột giữa
            AddLabel("Đơn giá (VNĐ):", 370, 33);
            txtPrice = new TextBox { Name = "txtPrice", Left = 490, Top = 30, Width = 200, TextAlign = HorizontalAlignment.Right };

            AddLabel("Số lượng tồn:", 370, 73);
            numQuantity = new NumericUpDown
            {
                Name = "numQuantity",
                Left = 490,
                Top = 70,
                Width = 200,
                Minimum = 0,
                Maximum = 100000,
                TextAlign = HorizontalAlignment.Right
            };

            AddLabel("File ảnh:", 370, 113);
            txtImagePath = new TextBox { Name = "txtImagePath", Left = 490, Top = 110, Width = 200, ReadOnly = true, BackColor = SystemColors.Control };

            // Cột phải: ảnh + nút chọn ảnh
            picProductImage = new PictureBox
            {
                Name = "picProductImage",
                Left = 740,
                Top = 25,
                Width = 170,
                Height = 150,
                SizeMode = PictureBoxSizeMode.Zoom,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.WhiteSmoke
            };
            btnChooseImage = new Button { Name = "btnChooseImage", Text = "Chọn ảnh", Left = 740, Top = 185, Width = 170, Height = 32 };

            grpInput.Controls.AddRange(new Control[]
            {
                txtProductId, txtProductName, cboCategory, txtPrice, numQuantity,
                txtImagePath, picProductImage, btnChooseImage
            });
        }

        private void AddLabel(string text, int x, int y)
        {
            grpInput.Controls.Add(new Label { Text = text, Left = x, Top = y, AutoSize = true });
        }

        private Button MakeButton(string name, string text, int x)
        {
            return new Button { Name = name, Text = text, Left = x, Top = 10, Width = 120, Height = 34 };
        }

        // =====================================================================
        // 2. CẤU HÌNH GRID (chỉ hiển thị tên file ảnh, KHÔNG nạp ảnh vào dòng)
        // =====================================================================
        private void ConfigureGrid()
        {
            dgvProducts.AutoGenerateColumns = false;
            dgvProducts.ReadOnly = true;
            dgvProducts.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvProducts.MultiSelect = false;
            dgvProducts.AllowUserToAddRows = false;
            dgvProducts.AllowUserToDeleteRows = false;
            dgvProducts.AllowUserToResizeRows = false;
            dgvProducts.RowHeadersVisible = false;
            dgvProducts.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvProducts.BackgroundColor = Color.White;
            dgvProducts.EnableHeadersVisualStyles = false;
            dgvProducts.ColumnHeadersDefaultCellStyle.BackColor = Color.SteelBlue;
            dgvProducts.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgvProducts.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            dgvProducts.ColumnHeadersHeight = 34;
            dgvProducts.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgvProducts.AlternatingRowsDefaultCellStyle.BackColor = Color.AliceBlue;

            dgvProducts.Columns.Clear();
            dgvProducts.Columns.Add(TextCol("colId", "Mã SP", nameof(Product.Id), 9));
            dgvProducts.Columns.Add(TextCol("colName", "Tên sản phẩm", nameof(Product.Name), 25));
            dgvProducts.Columns.Add(TextCol("colCategory", "Loại", nameof(Product.Category), 16));

            var priceCol = TextCol("colPrice", "Đơn giá", nameof(Product.Price), 14);
            priceCol.DefaultCellStyle.Format = "C0";
            priceCol.DefaultCellStyle.FormatProvider = _vn;
            priceCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dgvProducts.Columns.Add(priceCol);

            var qtyCol = TextCol("colQuantity", "Tồn kho", nameof(Product.Quantity), 8);
            qtyCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgvProducts.Columns.Add(qtyCol);

            var totalCol = TextCol("colTotal", "Thành tiền", nameof(Product.TotalValue), 15);
            totalCol.DefaultCellStyle.Format = "C0";
            totalCol.DefaultCellStyle.FormatProvider = _vn;
            totalCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dgvProducts.Columns.Add(totalCol);

            dgvProducts.Columns.Add(TextCol("colImage", "File ảnh", nameof(Product.ImageFileName), 18));
        }

        private DataGridViewTextBoxColumn TextCol(string name, string header, string prop, float weight)
        {
            return new DataGridViewTextBoxColumn
            {
                Name = name,
                HeaderText = header,
                DataPropertyName = prop,
                FillWeight = weight
            };
        }

        // =====================================================================
        // 3. DATA BINDING
        // =====================================================================
        private void ConfigureBinding()
        {
            _bindingSource.DataSource = _products;
            dgvProducts.DataSource = _bindingSource;

            // Grid -> Controls (Never: chỉ ghi xuống đối tượng khi bấm "Cập nhật")
            txtProductId.DataBindings.Add("Text", _bindingSource, nameof(Product.Id), true, DataSourceUpdateMode.Never);
            txtProductName.DataBindings.Add("Text", _bindingSource, nameof(Product.Name), true, DataSourceUpdateMode.Never);
            cboCategory.DataBindings.Add("SelectedItem", _bindingSource, nameof(Product.Category), true, DataSourceUpdateMode.Never);
            txtPrice.DataBindings.Add("Text", _bindingSource, nameof(Product.Price), true, DataSourceUpdateMode.Never, "", "0.##");
            numQuantity.DataBindings.Add("Value", _bindingSource, nameof(Product.Quantity), true, DataSourceUpdateMode.Never);

            // PictureBox không bind trực tiếp được -> tự nạp ảnh khi dòng hiện hành đổi
            _bindingSource.CurrentChanged += (s, e) =>
            {
                if (_bindingSource.Current is Product p) SetImage(p.ImagePath);
                else SetImage("");
            };

            // Mọi thay đổi danh sách (Thêm/Sửa/Xóa/Import) -> cập nhật StatusStrip
            _products.ListChanged += (s, e) => UpdateStatus();
        }

        private void LoadSampleData()
        {
            _products.Add(new Product { Id = NextId(), Name = "iaaa", Category = "Điện thoại", Price = 28990000, Quantity = 15 });
            _products.Add(new Product { Id = NextId(), Name = "Daaa ", Category = "Laptop", Price = 32500000, Quantity = 8 });
            _products.Add(new Product { Id = NextId(), Name = "Tai nghe S", Category = "Phụ kiện", Price = 7490000, Quantity = 25 });
        }

        private string NextId()
        {
            _idCounter++;
            return "SP" + _idCounter.ToString("D3");
        }

        /// <summary>Sau khi import, đặt lại bộ đếm = số lớn nhất trong các mã dạng SPxxx.</summary>
        private void SyncIdCounter()
        {
            int max = 0;
            foreach (var p in _products)
            {
                if (p.Id != null && p.Id.StartsWith("SP", StringComparison.OrdinalIgnoreCase)
                    && int.TryParse(p.Id.Substring(2), out int n) && n > max)
                    max = n;
            }
            _idCounter = max;
        }

        // =====================================================================
        // 4. STATUS STRIP
        // =====================================================================
        private void UpdateStatus()
        {
            int totalQty = _products.Sum(p => p.Quantity);
            decimal totalValue = _products.Sum(p => p.TotalValue);

            lblCount.Text = $"Số loại SP: {_products.Count}";
            lblTotalQty.Text = $"Tổng số lượng: {totalQty:N0}";
            lblTotalValue.Text = $"Tổng giá trị kho: {totalValue.ToString("C0", _vn)}";
        }

        // =====================================================================
        // 5. XỬ LÝ HÌNH ẢNH (OpenFileDialog)
        // =====================================================================
        private void btnChooseImage_Click(object sender, EventArgs e)
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Title = "Chọn ảnh sản phẩm";
                ofd.Filter = "Ảnh (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp";
                ofd.CheckFileExists = true;
                ofd.Multiselect = false;

                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    SetImage(ofd.FileName);
                }
            }
        }

        /// <summary>
        /// Hiển thị ảnh lên PictureBox và ghi nhớ đường dẫn.
        /// Đọc qua MemoryStream để KHÔNG khóa file trên đĩa.
        /// </summary>
        private void SetImage(string path)
        {
            var old = picProductImage.Image;
            picProductImage.Image = null;
            old?.Dispose();

            _currentImagePath = path ?? "";
            txtImagePath.Text = string.IsNullOrEmpty(_currentImagePath) ? "" : Path.GetFileName(_currentImagePath);

            if (string.IsNullOrEmpty(_currentImagePath)) return;

            if (!File.Exists(_currentImagePath))
            {
                txtImagePath.Text = Path.GetFileName(_currentImagePath) + " (không tìm thấy)";
                return;
            }

            try
            {
                using (var ms = new MemoryStream(File.ReadAllBytes(_currentImagePath)))
                using (var img = Image.FromStream(ms))
                {
                    picProductImage.Image = new Bitmap(img);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không thể mở ảnh: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                _currentImagePath = "";
                txtImagePath.Text = "";
            }
        }

        // =====================================================================
        // 6. VALIDATION
        // =====================================================================
        private bool TryGetPrice(out decimal price)
        {
            string s = txtPrice.Text.Trim();
            return decimal.TryParse(s, NumberStyles.Number, CultureInfo.CurrentCulture, out price)
                   || decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out price);
        }

        private bool ValidateInput()
        {
            bool ok = true;
            errorProvider.Clear();

            if (string.IsNullOrWhiteSpace(txtProductName.Text))
            {
                errorProvider.SetError(txtProductName, "Tên sản phẩm không được để trống!");
                ok = false;
            }
            if (cboCategory.SelectedIndex < 0)
            {
                errorProvider.SetError(cboCategory, "Vui lòng chọn loại sản phẩm!");
                ok = false;
            }
            if (!TryGetPrice(out decimal price))
            {
                errorProvider.SetError(txtPrice, "Đơn giá phải là một số hợp lệ!");
                ok = false;
            }
            else if (price < 0)
            {
                errorProvider.SetError(txtPrice, "Đơn giá không được nhỏ hơn 0!");
                ok = false;
            }
            return ok;
        }

        // =====================================================================
        // 7. CRUD
        // =====================================================================
        private bool HasSelectedRow => dgvProducts.SelectedRows.Count > 0;

        private void dgvProducts_SelectionChanged(object sender, EventArgs e)
        {
            btnUpdate.Enabled = HasSelectedRow;
            btnDelete.Enabled = HasSelectedRow;
            if (HasSelectedRow) errorProvider.Clear();
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            if (!ValidateInput()) return;
            TryGetPrice(out decimal price);

            _products.Add(new Product
            {
                Id = NextId(),
                Name = txtProductName.Text.Trim(),
                Category = cboCategory.SelectedItem.ToString(),
                Price = price,
                Quantity = (int)numQuantity.Value,
                ImagePath = _currentImagePath
            });

            ClearForm();
            MessageBox.Show("Thêm sản phẩm thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void btnUpdate_Click(object sender, EventArgs e)
        {
            if (!HasSelectedRow || _bindingSource.Current == null)
            {
                MessageBox.Show("Vui lòng chọn một sản phẩm để cập nhật.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!ValidateInput()) return;
            TryGetPrice(out decimal price);

            var p = (Product)_bindingSource.Current;
            p.Name = txtProductName.Text.Trim();
            p.Category = cboCategory.SelectedItem.ToString();
            p.Price = price;
            p.Quantity = (int)numQuantity.Value;
            p.ImagePath = _currentImagePath;

            errorProvider.Clear();
            MessageBox.Show("Cập nhật thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (!HasSelectedRow || _bindingSource.Current == null)
            {
                MessageBox.Show("Vui lòng chọn một sản phẩm để xóa.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var p = (Product)_bindingSource.Current;
            var result = MessageBox.Show($"Bạn có chắc chắn muốn xóa \"{p.Name}\" không?",
                "Xác nhận xóa", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                _bindingSource.RemoveCurrent();
                ClearForm();
            }
        }

        private void ClearForm()
        {
            dgvProducts.ClearSelection();
            dgvProducts.CurrentCell = null;

            txtProductId.Text = "SP" + (_idCounter + 1).ToString("D3");
            txtProductName.Clear();
            cboCategory.SelectedIndex = -1;
            txtPrice.Clear();
            numQuantity.Value = 0;
            SetImage("");

            errorProvider.Clear();
            btnUpdate.Enabled = false;
            btnDelete.Enabled = false;
            txtProductName.Focus();
        }

        // =====================================================================
        // 8. EXPORT / IMPORT CSV
        // =====================================================================
        private const string CsvHeader = "Id,Name,Category,Price,Quantity,ImagePath";

        /// <summary>Bọc trong dấu " nếu giá trị chứa dấu phẩy, nháy kép hoặc xuống dòng.</summary>
        private static string EscapeCsv(string value)
        {
            value = value ?? "";
            if (value.Contains(",") || value.Contains("\"") || value.Contains("\n") || value.Contains("\r"))
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            return value;
        }

        /// <summary>Tách một dòng CSV, hỗ trợ giá trị nằm trong dấu nháy kép.</summary>
        private static List<string> ParseCsvLine(string line)
        {
            var result = new List<string>();
            var sb = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                        else inQuotes = false;
                    }
                    else sb.Append(c);
                }
                else
                {
                    if (c == '"') inQuotes = true;
                    else if (c == ',') { result.Add(sb.ToString()); sb.Clear(); }
                    else sb.Append(c);
                }
            }
            result.Add(sb.ToString());
            return result;
        }

        private void ExportCsv()
        {
            if (_products.Count == 0)
            {
                MessageBox.Show("Kho đang trống, không có dữ liệu để xuất.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var sfd = new SaveFileDialog())
            {
                sfd.Title = "Xuất danh sách sản phẩm ra CSV";
                sfd.Filter = "CSV file (*.csv)|*.csv";
                sfd.DefaultExt = "csv";
                sfd.AddExtension = true;
                sfd.FileName = "KhoHang_" + DateTime.Now.ToString("yyyyMMdd_HHmm");
                sfd.OverwritePrompt = true;

                if (sfd.ShowDialog() != DialogResult.OK) return;

                try
                {
                    // UTF-8 có BOM để Excel đọc đúng tiếng Việt
                    using (var sw = new StreamWriter(sfd.FileName, false, new UTF8Encoding(true)))
                    {
                        sw.WriteLine(CsvHeader);
                        foreach (var p in _products)
                        {
                            sw.WriteLine(string.Join(",",
                                EscapeCsv(p.Id),
                                EscapeCsv(p.Name),
                                EscapeCsv(p.Category),
                                p.Price.ToString(CultureInfo.InvariantCulture),
                                p.Quantity.ToString(CultureInfo.InvariantCulture),
                                EscapeCsv(p.ImagePath)));
                        }
                    }
                    MessageBox.Show($"Đã xuất {_products.Count} sản phẩm ra file:\n{sfd.FileName}",
                        "Xuất CSV thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Không thể ghi file: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        /// <summary>Menu Tools > Import CSV: cho chọn Thay thế hoặc Nối thêm.</summary>
        private void ImportCsv()
        {
            var choice = MessageBox.Show(
                "Chọn cách nhập dữ liệu:\n\nYes = Thay thế toàn bộ danh sách hiện tại\nNo = Nối thêm vào danh sách hiện tại\nCancel = Hủy",
                "Import CSV", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);

            if (choice == DialogResult.Cancel) return;
            LoadFromCsvDialog(replace: choice == DialogResult.Yes);
        }

        /// <summary>Menu System > Open File: mở file CSV và thay thế danh sách.</summary>
        private void OpenDataFile()
        {
            if (_products.Count > 0)
            {
                var r = MessageBox.Show("Mở file mới sẽ thay thế danh sách hiện tại. Tiếp tục?",
                    "Open File", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (r != DialogResult.Yes) return;
            }
            LoadFromCsvDialog(replace: true);
        }

        private void LoadFromCsvDialog(bool replace)
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Title = "Chọn file CSV";
                ofd.Filter = "CSV file (*.csv)|*.csv|Text file (*.txt)|*.txt|Tất cả (*.*)|*.*";
                ofd.CheckFileExists = true;

                if (ofd.ShowDialog() != DialogResult.OK) return;

                try
                {
                    string[] lines = File.ReadAllLines(ofd.FileName, Encoding.UTF8);
                    var loaded = new List<Product>();
                    var errors = new List<string>();

                    for (int i = 0; i < lines.Length; i++)
                    {
                        string line = lines[i];
                        if (string.IsNullOrWhiteSpace(line)) continue;

                        var f = ParseCsvLine(line);

                        // Bỏ qua dòng tiêu đề
                        if (i == 0 && f.Count > 0 && f[0].Trim().Equals("Id", StringComparison.OrdinalIgnoreCase))
                            continue;

                        if (f.Count < 5) { errors.Add($"Dòng {i + 1}: thiếu cột"); continue; }

                        string priceText = f[3].Trim();
                        if (!(decimal.TryParse(priceText, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal price)
                              || decimal.TryParse(priceText, NumberStyles.Number, CultureInfo.CurrentCulture, out price))
                            || price < 0)
                        { errors.Add($"Dòng {i + 1}: đơn giá không hợp lệ"); continue; }

                        if (!int.TryParse(f[4].Trim(), out int qty) || qty < 0)
                        { errors.Add($"Dòng {i + 1}: số lượng không hợp lệ"); continue; }

                        if (string.IsNullOrWhiteSpace(f[1]))
                        { errors.Add($"Dòng {i + 1}: tên trống"); continue; }

                        loaded.Add(new Product
                        {
                            Id = f[0].Trim(),
                            Name = f[1].Trim(),
                            Category = f[2].Trim(),
                            Price = price,
                            Quantity = qty,
                            ImagePath = f.Count > 5 ? f[5].Trim() : ""
                        });
                    }

                    // Nạp vào BindingList: tắt sự kiện để nạp nhanh, rồi Reset 1 lần
                    _products.RaiseListChangedEvents = false;
                    if (replace) { _products.Clear(); _idCounter = 0; }
                    else SyncIdCounter();

                    foreach (var p in loaded)
                    {
                        // Mã trống hoặc trùng -> cấp mã mới
                        if (string.IsNullOrWhiteSpace(p.Id) || _products.Any(x => x.Id == p.Id))
                            p.Id = NextId();
                        _products.Add(p);
                    }
                    _products.RaiseListChangedEvents = true;
                    _products.ResetBindings();

                    SyncIdCounter();
                    ClearForm();

                    string msg = $"Đã nhập thành công {loaded.Count} sản phẩm.";
                    if (errors.Count > 0)
                    {
                        msg += $"\nBỏ qua {errors.Count} dòng lỗi:\n" + string.Join("\n", errors.Take(8));
                        if (errors.Count > 8) msg += "\n...";
                    }
                    MessageBox.Show(msg, "Kết quả nhập CSV", MessageBoxButtons.OK,
                        errors.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    _products.RaiseListChangedEvents = true;
                    MessageBox.Show("Không thể đọc file: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        // =====================================================================
        // 9. SAVE REPORT (báo cáo tổng hợp dạng văn bản)
        // =====================================================================
        private void SaveReport()
        {
            using (var sfd = new SaveFileDialog())
            {
                sfd.Title = "Lưu báo cáo tổng hợp kho";
                sfd.Filter = "Text file (*.txt)|*.txt";
                sfd.DefaultExt = "txt";
                sfd.AddExtension = true;
                sfd.FileName = "BaoCaoKho_" + DateTime.Now.ToString("yyyyMMdd_HHmm");

                if (sfd.ShowDialog() != DialogResult.OK) return;

                try
                {
                    var sb = new StringBuilder();
                    sb.AppendLine("BÁO CÁO TỔNG HỢP KHO HÀNG");
                    sb.AppendLine("Thời gian lập: " + DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss"));
                    sb.AppendLine(new string('=', 90));
                    sb.AppendLine($"{"Mã",-8}{"Tên sản phẩm",-30}{"Loại",-18}{"SL",6}{"Đơn giá",16}{"Thành tiền",18}");
                    sb.AppendLine(new string('-', 90));

                    foreach (var p in _products)
                    {
                        sb.AppendLine($"{p.Id,-8}{Cut(p.Name, 28),-30}{Cut(p.Category, 16),-18}{p.Quantity,6}" +
                                      $"{p.Price.ToString("N0", _vn),16}{p.TotalValue.ToString("N0", _vn),18}");
                    }

                    sb.AppendLine(new string('-', 90));
                    sb.AppendLine($"Tổng số loại sản phẩm : {_products.Count}");
                    sb.AppendLine($"Tổng số lượng tồn     : {_products.Sum(p => p.Quantity):N0}");
                    sb.AppendLine($"Tổng giá trị kho      : {_products.Sum(p => p.TotalValue).ToString("C0", _vn)}");

                    File.WriteAllText(sfd.FileName, sb.ToString(), new UTF8Encoding(true));
                    MessageBox.Show("Đã lưu báo cáo:\n" + sfd.FileName, "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Không thể lưu báo cáo: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private static string Cut(string s, int max)
        {
            s = s ?? "";
            return s.Length <= max ? s : s.Substring(0, max - 1) + "…";
        }

        // =====================================================================
        // 10. ĐÓNG FORM -> XÁC NHẬN THOÁT
        // =====================================================================
        private void frmInventoryManager_FormClosing(object sender, FormClosingEventArgs e)
        {
            var result = MessageBox.Show("Bạn có chắc chắn muốn thoát chương trình không?",
                "Xác nhận thoát", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (result == DialogResult.No)
            {
                e.Cancel = true;     // Hủy việc đóng form
            }
            else
            {
                clockTimer.Stop();
            }
        }
    }
}
