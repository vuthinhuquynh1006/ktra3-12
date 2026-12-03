using System;
using System.Collections.Generic;
using System.Text;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace SupermarketApp
{
    /// <summary>
    /// Form con 1: Danh mục sản phẩm - gộp Bài 1 (CRUD, Validation, Data Binding)
    /// và Bài 2 (Ảnh, Import/Export CSV). Dữ liệu lấy từ DataStore dùng chung.
    /// </summary>
    public class frmProductCatalog : Form
    {
        private GroupBox grpInput;
        private TextBox txtProductId, txtProductName, txtPrice, txtImagePath;
        private ComboBox cboCategory;
        private NumericUpDown numQuantity;
        private PictureBox picProductImage;
        private Button btnChooseImage;

        private Panel pnlButtons;
        private Button btnAdd, btnUpdate, btnDelete, btnClear, btnExport, btnImport;

        private DataGridView dgvProducts;
        private Label lblSummary;
        private ErrorProvider errorProvider;

        private readonly BindingSource _bindingSource = new BindingSource();
        private readonly CultureInfo _vn = new CultureInfo("vi-VN");
        private string _currentImagePath = "";

        public frmProductCatalog()
        {
            BuildUi();
            ConfigureGrid();
            ConfigureBinding();
            ClearForm();
            UpdateSummary();
        }

        // =====================================================================
        // GIAO DIỆN
        // =====================================================================
        private void BuildUi()
        {
            Text = "Quản lý Sản phẩm";
            Name = "frmProductCatalog";
            ClientSize = new Size(1000, 620);
            Font = new Font("Segoe UI", 10F);

            errorProvider = new ErrorProvider { BlinkStyle = ErrorBlinkStyle.NeverBlink };

            grpInput = new GroupBox { Text = "Thông tin sản phẩm", Dock = DockStyle.Top, Height = 235 };

            AddLabel("Mã sản phẩm:", 20, 33);
            txtProductId = new TextBox { Left = 130, Top = 30, Width = 200, ReadOnly = true, BackColor = SystemColors.Control };

            AddLabel("Tên sản phẩm:", 20, 73);
            txtProductName = new TextBox { Left = 130, Top = 70, Width = 200 };

            AddLabel("Loại sản phẩm:", 20, 113);
            cboCategory = new ComboBox { Left = 130, Top = 110, Width = 200, DropDownStyle = ComboBoxStyle.DropDownList };
            cboCategory.Items.AddRange(new object[] { "Thực phẩm", "Đồ uống", "Gia dụng", "Chăm sóc cá nhân", "Khác" });

            AddLabel("Đơn giá (VNĐ):", 370, 33);
            txtPrice = new TextBox { Left = 490, Top = 30, Width = 200, TextAlign = HorizontalAlignment.Right };

            AddLabel("Số lượng tồn:", 370, 73);
            numQuantity = new NumericUpDown { Left = 490, Top = 70, Width = 200, Minimum = 0, Maximum = 100000, TextAlign = HorizontalAlignment.Right };

            AddLabel("File ảnh:", 370, 113);
            txtImagePath = new TextBox { Left = 490, Top = 110, Width = 200, ReadOnly = true, BackColor = SystemColors.Control };

            picProductImage = new PictureBox
            {
                Left = 740,
                Top = 25,
                Width = 170,
                Height = 150,
                SizeMode = PictureBoxSizeMode.Zoom,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.WhiteSmoke
            };
            btnChooseImage = new Button { Text = "Chọn ảnh", Left = 740, Top = 185, Width = 170, Height = 32 };

            grpInput.Controls.AddRange(new Control[]
            {
                txtProductId, txtProductName, cboCategory, txtPrice, numQuantity,
                txtImagePath, picProductImage, btnChooseImage
            });

            pnlButtons = new Panel { Dock = DockStyle.Top, Height = 55 };
            btnAdd = MakeButton("Thêm mới", 15);
            btnUpdate = MakeButton("Cập nhật", 140);
            btnDelete = MakeButton("Xóa", 265);
            btnClear = MakeButton("Làm mới / Hủy", 390, 140);
            btnExport = MakeButton("Xuất CSV", 545);
            btnImport = MakeButton("Nhập CSV", 670);
            pnlButtons.Controls.AddRange(new Control[] { btnAdd, btnUpdate, btnDelete, btnClear, btnExport, btnImport });

            dgvProducts = new DataGridView { Dock = DockStyle.Fill };
            lblSummary = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 30,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Padding = new Padding(8, 0, 0, 0)
            };

            Controls.Add(dgvProducts);
            Controls.Add(lblSummary);
            Controls.Add(pnlButtons);
            Controls.Add(grpInput);

            btnAdd.Click += btnAdd_Click;
            btnUpdate.Click += btnUpdate_Click;
            btnDelete.Click += btnDelete_Click;
            btnClear.Click += (s, e) => ClearForm();
            btnChooseImage.Click += btnChooseImage_Click;
            btnExport.Click += (s, e) => ExportCsv();
            btnImport.Click += (s, e) => ImportCsv();
            dgvProducts.SelectionChanged += dgvProducts_SelectionChanged;

            txtProductName.TextChanged += (s, e) => errorProvider.SetError(txtProductName, "");
            cboCategory.SelectedIndexChanged += (s, e) => errorProvider.SetError(cboCategory, "");
            txtPrice.TextChanged += (s, e) => errorProvider.SetError(txtPrice, "");

            // Dọn dẹp khi đóng: ngắt BindingSource khỏi DataStore dùng chung
            FormClosed += (s, e) =>
            {
                dgvProducts.DataSource = null;
                _bindingSource.Dispose();
                picProductImage.Image?.Dispose();
            };
        }

        private void AddLabel(string text, int x, int y)
        {
            grpInput.Controls.Add(new Label { Text = text, Left = x, Top = y, AutoSize = true });
        }

        private Button MakeButton(string text, int x, int width = 115)
        {
            return new Button { Text = text, Left = x, Top = 10, Width = width, Height = 34 };
        }

        private void ConfigureGrid()
        {
            var g = dgvProducts;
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
            g.ColumnHeadersHeight = 34;
            g.AlternatingRowsDefaultCellStyle.BackColor = Color.AliceBlue;

            g.Columns.Clear();
            g.Columns.Add(TextCol("Mã SP", nameof(Product.Id), 9));
            g.Columns.Add(TextCol("Tên sản phẩm", nameof(Product.Name), 26));
            g.Columns.Add(TextCol("Loại", nameof(Product.Category), 16));
            g.Columns.Add(TextCol("Đơn giá", nameof(Product.Price), 14, DataGridViewContentAlignment.MiddleRight, "C0"));
            g.Columns.Add(TextCol("Tồn kho", nameof(Product.Quantity), 8, DataGridViewContentAlignment.MiddleCenter));
            g.Columns.Add(TextCol("Thành tiền", nameof(Product.TotalValue), 15, DataGridViewContentAlignment.MiddleRight, "C0"));
            g.Columns.Add(TextCol("File ảnh", nameof(Product.ImageFileName), 16));
        }

        private DataGridViewTextBoxColumn TextCol(string header, string prop, float weight,
            DataGridViewContentAlignment align = DataGridViewContentAlignment.MiddleLeft, string format = null)
        {
            var c = new DataGridViewTextBoxColumn { HeaderText = header, DataPropertyName = prop, FillWeight = weight };
            c.DefaultCellStyle.Alignment = align;
            if (format != null)
            {
                c.DefaultCellStyle.Format = format;
                c.DefaultCellStyle.FormatProvider = _vn;
            }
            return c;
        }

        // =====================================================================
        // DATA BINDING
        // =====================================================================
        private void ConfigureBinding()
        {
            _bindingSource.DataSource = DataStore.Products;
            dgvProducts.DataSource = _bindingSource;

            txtProductId.DataBindings.Add("Text", _bindingSource, nameof(Product.Id), true, DataSourceUpdateMode.Never);
            txtProductName.DataBindings.Add("Text", _bindingSource, nameof(Product.Name), true, DataSourceUpdateMode.Never);
            cboCategory.DataBindings.Add("SelectedItem", _bindingSource, nameof(Product.Category), true, DataSourceUpdateMode.Never);
            txtPrice.DataBindings.Add("Text", _bindingSource, nameof(Product.Price), true, DataSourceUpdateMode.Never, "", "0.##");
            numQuantity.DataBindings.Add("Value", _bindingSource, nameof(Product.Quantity), true, DataSourceUpdateMode.Never);

            _bindingSource.CurrentChanged += (s, e) =>
            {
                if (_bindingSource.Current is Product p) SetImage(p.ImagePath);
                else SetImage("");
            };

            // BindingSource tự chuyển tiếp ListChanged (thêm/sửa/xóa) từ DataStore
            _bindingSource.ListChanged += (s, e) => UpdateSummary();
        }

        private void UpdateSummary()
        {
            int qty = DataStore.Products.Sum(p => p.Quantity);
            decimal value = DataStore.Products.Sum(p => p.TotalValue);
            lblSummary.Text = $"Số loại SP: {DataStore.Products.Count}   |   Tổng số lượng: {qty:N0}   |   Tổng giá trị kho: {value.ToString("C0", _vn)}";
        }

        // =====================================================================
        // ẢNH
        // =====================================================================
        private void btnChooseImage_Click(object sender, EventArgs e)
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Title = "Chọn ảnh sản phẩm";
                ofd.Filter = "Ảnh (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp";
                ofd.CheckFileExists = true;

                if (ofd.ShowDialog() == DialogResult.OK) SetImage(ofd.FileName);
            }
        }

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
        // VALIDATION + CRUD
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

            DataStore.Products.Add(new Product
            {
                Id = DataStore.NextId(),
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
            var r = MessageBox.Show($"Bạn có chắc chắn muốn xóa \"{p.Name}\" không?", "Xác nhận xóa",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (r == DialogResult.Yes)
            {
                _bindingSource.RemoveCurrent();
                ClearForm();
            }
        }

        private void ClearForm()
        {
            dgvProducts.ClearSelection();
            dgvProducts.CurrentCell = null;

            txtProductId.Text = DataStore.PeekNextId();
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
        // CSV
        // =====================================================================
        private const string CsvHeader = "Id,Name,Category,Price,Quantity,ImagePath";

        private static string EscapeCsv(string value)
        {
            value = value ?? "";
            if (value.Contains(",") || value.Contains("\"") || value.Contains("\n") || value.Contains("\r"))
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            return value;
        }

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
            if (DataStore.Products.Count == 0)
            {
                MessageBox.Show("Danh sách trống, không có dữ liệu để xuất.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var sfd = new SaveFileDialog())
            {
                sfd.Title = "Xuất danh sách sản phẩm ra CSV";
                sfd.Filter = "CSV file (*.csv)|*.csv";
                sfd.DefaultExt = "csv";
                sfd.AddExtension = true;
                sfd.FileName = "SanPham_" + DateTime.Now.ToString("yyyyMMdd_HHmm");
                sfd.OverwritePrompt = true;

                if (sfd.ShowDialog() != DialogResult.OK) return;

                try
                {
                    using (var sw = new StreamWriter(sfd.FileName, false, new UTF8Encoding(true)))
                    {
                        sw.WriteLine(CsvHeader);
                        foreach (var p in DataStore.Products)
                        {
                            sw.WriteLine(string.Join(",",
                                EscapeCsv(p.Id), EscapeCsv(p.Name), EscapeCsv(p.Category),
                                p.Price.ToString(CultureInfo.InvariantCulture),
                                p.Quantity.ToString(CultureInfo.InvariantCulture),
                                EscapeCsv(p.ImagePath)));
                        }
                    }
                    MessageBox.Show($"Đã xuất {DataStore.Products.Count} sản phẩm ra file:\n{sfd.FileName}",
                        "Xuất CSV thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Không thể ghi file: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void ImportCsv()
        {
            var choice = MessageBox.Show(
                "Chọn cách nhập dữ liệu:\n\nYes = Thay thế toàn bộ danh sách hiện tại\nNo = Nối thêm vào danh sách hiện tại\nCancel = Hủy",
                "Nhập CSV", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (choice == DialogResult.Cancel) return;
            bool replace = choice == DialogResult.Yes;

            using (var ofd = new OpenFileDialog())
            {
                ofd.Title = "Chọn file CSV";
                ofd.Filter = "CSV file (*.csv)|*.csv|Tất cả (*.*)|*.*";
                ofd.CheckFileExists = true;
                if (ofd.ShowDialog() != DialogResult.OK) return;

                var list = DataStore.Products;
                try
                {
                    string[] lines = File.ReadAllLines(ofd.FileName, Encoding.UTF8);
                    var loaded = new List<Product>();
                    var errors = new List<string>();

                    for (int i = 0; i < lines.Length; i++)
                    {
                        if (string.IsNullOrWhiteSpace(lines[i])) continue;
                        var f = ParseCsvLine(lines[i]);

                        if (i == 0 && f.Count > 0 && f[0].Trim().Equals("Id", StringComparison.OrdinalIgnoreCase)) continue;
                        if (f.Count < 5) { errors.Add($"Dòng {i + 1}: thiếu cột"); continue; }

                        string pt = f[3].Trim();
                        if (!(decimal.TryParse(pt, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal price)
                              || decimal.TryParse(pt, NumberStyles.Number, CultureInfo.CurrentCulture, out price)) || price < 0)
                        { errors.Add($"Dòng {i + 1}: đơn giá không hợp lệ"); continue; }

                        if (!int.TryParse(f[4].Trim(), out int qty) || qty < 0)
                        { errors.Add($"Dòng {i + 1}: số lượng không hợp lệ"); continue; }

                        if (string.IsNullOrWhiteSpace(f[1])) { errors.Add($"Dòng {i + 1}: tên trống"); continue; }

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

                    list.RaiseListChangedEvents = false;
                    if (replace) { list.Clear(); DataStore.ResetIdCounter(); }
                    else DataStore.SyncIdCounter();

                    foreach (var p in loaded)
                    {
                        if (string.IsNullOrWhiteSpace(p.Id) || list.Any(x => x.Id == p.Id))
                            p.Id = DataStore.NextId();
                        list.Add(p);
                    }
                    list.RaiseListChangedEvents = true;
                    list.ResetBindings();

                    DataStore.SyncIdCounter();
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
                    list.RaiseListChangedEvents = true;
                    MessageBox.Show("Không thể đọc file: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}

