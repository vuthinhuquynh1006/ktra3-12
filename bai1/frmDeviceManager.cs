using System;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace DeviceManagerApp
{
    public class frmDeviceManager : Form
    {
        // ====== Controls ======
        private GroupBox grpInput;
        private Label lblId, lblName, lblCategory, lblPrice, lblQuantity;
        private TextBox txtDeviceId, txtDeviceName, txtPrice;
        private ComboBox cboCategory;
        private NumericUpDown numQuantity;

        private Panel pnlButtons;
        private Button btnAdd, btnUpdate, btnDelete, btnClear;

        private DataGridView dgvDevices;

        private ErrorProvider errorProvider;

        // ====== Dữ liệu ======
        private readonly BindingList<Device> _devices = new BindingList<Device>();
        private readonly BindingSource _bindingSource = new BindingSource();
        private int _idCounter = 0;

        public frmDeviceManager()
        {
            BuildUi();              // 1. Dựng giao diện bằng code
            ConfigureGrid();        // 2. Cấu hình cột DataGridView bằng code
            ConfigureBinding();     // 3. Gắn BindingSource + Data Binding
            LoadSampleData();       // 4. Dữ liệu mẫu
            ClearForm();            // 5. Trạng thái ban đầu
        }

        // =====================================================================
        // 1. DỰNG GIAO DIỆN
        // =====================================================================
        private void BuildUi()
        {
            Text = "Quản lý danh mục thiết bị điện tử";
            Name = "frmDeviceManager";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(900, 560);
            MinimumSize = new Size(800, 500);
            Font = new Font("Segoe UI", 10F);

            errorProvider = new ErrorProvider
            {
                BlinkStyle = ErrorBlinkStyle.NeverBlink
            };

            // ---- GroupBox nhập liệu ----
            grpInput = new GroupBox
            {
                Text = "Thông tin thiết bị",
                Dock = DockStyle.Top,
                Height = 190,
                Padding = new Padding(10)
            };

            lblId = MakeLabel("Mã thiết bị:", 20, 33);
            txtDeviceId = new TextBox { Name = "txtDeviceId", Left = 130, Top = 30, Width = 200, ReadOnly = true, BackColor = SystemColors.Control };

            lblName = MakeLabel("Tên thiết bị:", 20, 73);
            txtDeviceName = new TextBox { Name = "txtDeviceName", Left = 130, Top = 70, Width = 200 };

            lblCategory = MakeLabel("Loại thiết bị:", 20, 113);
            cboCategory = new ComboBox
            {
                Name = "cboCategory",
                Left = 130,
                Top = 110,
                Width = 200,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cboCategory.Items.AddRange(new object[]
            {
                "Điện thoại", "Laptop", "Máy tính bảng", "Phụ kiện", "Thiết bị mạng", "Đồ gia dụng thông minh"
            });

            lblPrice = MakeLabel("Đơn giá (VNĐ):", 400, 33);
            txtPrice = new TextBox { Name = "txtPrice", Left = 520, Top = 30, Width = 200, TextAlign = HorizontalAlignment.Right };

            lblQuantity = MakeLabel("Số lượng tồn:", 400, 73);
            numQuantity = new NumericUpDown
            {
                Name = "numQuantity",
                Left = 520,
                Top = 70,
                Width = 200,
                Minimum = 0,
                Maximum = 100000,
                TextAlign = HorizontalAlignment.Right
            };

            grpInput.Controls.AddRange(new Control[]
            {
                lblId, txtDeviceId, lblName, txtDeviceName, lblCategory, cboCategory,
                lblPrice, txtPrice, lblQuantity, numQuantity
            });

            // ---- Panel nút ----
            pnlButtons = new Panel { Dock = DockStyle.Top, Height = 55 };
            btnAdd = MakeButton("btnAdd", "Thêm mới", 20);
            btnUpdate = MakeButton("btnUpdate", "Cập nhật", 160);
            btnDelete = MakeButton("btnDelete", "Xóa", 300);
            btnClear = MakeButton("btnClear", "Làm mới / Hủy", 440);
            btnClear.Width = 140;
            pnlButtons.Controls.AddRange(new Control[] { btnAdd, btnUpdate, btnDelete, btnClear });

            // ---- DataGridView ----
            dgvDevices = new DataGridView { Name = "dgvDevices", Dock = DockStyle.Fill };

            // Thứ tự Add: Fill trước, các control Dock Top sau (control add sau nằm trên cùng)
            Controls.Add(dgvDevices);
            Controls.Add(pnlButtons);
            Controls.Add(grpInput);

            // ---- Sự kiện ----
            btnAdd.Click += btnAdd_Click;
            btnUpdate.Click += btnUpdate_Click;
            btnDelete.Click += btnDelete_Click;
            btnClear.Click += btnClear_Click;

            dgvDevices.SelectionChanged += dgvDevices_SelectionChanged;

            // Xóa icon lỗi ngay khi người dùng bắt đầu sửa lại
            txtDeviceName.TextChanged += (s, e) => errorProvider.SetError(txtDeviceName, "");
            cboCategory.SelectedIndexChanged += (s, e) => errorProvider.SetError(cboCategory, "");
            txtPrice.TextChanged += (s, e) => errorProvider.SetError(txtPrice, "");
        }

        private Label MakeLabel(string text, int x, int y)
        {
            return new Label { Text = text, Left = x, Top = y, AutoSize = true };
        }

        private Button MakeButton(string name, string text, int x)
        {
            return new Button { Name = name, Text = text, Left = x, Top = 10, Width = 120, Height = 34 };
        }

        // =====================================================================
        // 2. CẤU HÌNH DATAGRIDVIEW (hoàn toàn bằng code)
        // =====================================================================
        private void ConfigureGrid()
        {
            dgvDevices.AutoGenerateColumns = false;          // Không tự sinh cột
            dgvDevices.ReadOnly = true;                      // Không sửa trực tiếp
            dgvDevices.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvDevices.MultiSelect = false;
            dgvDevices.AllowUserToAddRows = false;
            dgvDevices.AllowUserToDeleteRows = false;
            dgvDevices.AllowUserToResizeRows = false;
            dgvDevices.RowHeadersVisible = false;
            dgvDevices.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvDevices.BackgroundColor = Color.White;
            dgvDevices.EnableHeadersVisualStyles = false;
            dgvDevices.ColumnHeadersDefaultCellStyle.BackColor = Color.SteelBlue;
            dgvDevices.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgvDevices.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            dgvDevices.ColumnHeadersHeight = 34;
            dgvDevices.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgvDevices.AlternatingRowsDefaultCellStyle.BackColor = Color.AliceBlue;

            dgvDevices.Columns.Clear();

            // Cột Mã
            dgvDevices.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colId",
                HeaderText = "Mã TB",
                DataPropertyName = nameof(Device.Id),
                FillWeight = 12
            });

            // Cột Tên
            dgvDevices.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colName",
                HeaderText = "Tên thiết bị",
                DataPropertyName = nameof(Device.Name),
                FillWeight = 34
            });

            // Cột Loại
            dgvDevices.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colCategory",
                HeaderText = "Loại thiết bị",
                DataPropertyName = nameof(Device.Category),
                FillWeight = 22
            });

            // Cột Đơn giá - định dạng tiền tệ VNĐ
            var priceCol = new DataGridViewTextBoxColumn
            {
                Name = "colPrice",
                HeaderText = "Đơn giá",
                DataPropertyName = nameof(Device.Price),
                FillWeight = 20
            };
            priceCol.DefaultCellStyle.Format = "C0";
            priceCol.DefaultCellStyle.FormatProvider = new CultureInfo("vi-VN");
            priceCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dgvDevices.Columns.Add(priceCol);

            // Cột Số lượng
            var qtyCol = new DataGridViewTextBoxColumn
            {
                Name = "colQuantity",
                HeaderText = "Tồn kho",
                DataPropertyName = nameof(Device.Quantity),
                FillWeight = 12
            };
            qtyCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgvDevices.Columns.Add(qtyCol);
        }

        // =====================================================================
        // 3. DATA BINDING
        // =====================================================================
        private void ConfigureBinding()
        {
            // Nguồn dữ liệu: BindingList<Device> -> BindingSource -> DataGridView
            _bindingSource.DataSource = _devices;
            dgvDevices.DataSource = _bindingSource;

            // Chiều Grid -> Controls: khi chọn dòng, BindingSource.Current đổi
            // và các binding bên dưới tự đổ dữ liệu lên control.
            // DataSourceUpdateMode.Never: sửa control KHÔNG tự ghi xuống đối tượng,
            // chỉ ghi khi bấm "Cập nhật" (tránh grid đổi khi chưa xác nhận).
            txtDeviceId.DataBindings.Add("Text", _bindingSource, nameof(Device.Id), true, DataSourceUpdateMode.Never);
            txtDeviceName.DataBindings.Add("Text", _bindingSource, nameof(Device.Name), true, DataSourceUpdateMode.Never);
            cboCategory.DataBindings.Add("SelectedItem", _bindingSource, nameof(Device.Category), true, DataSourceUpdateMode.Never);
            txtPrice.DataBindings.Add("Text", _bindingSource, nameof(Device.Price), true, DataSourceUpdateMode.Never, "", "0.##");
            numQuantity.DataBindings.Add("Value", _bindingSource, nameof(Device.Quantity), true, DataSourceUpdateMode.Never);
        }

        private void LoadSampleData()
        {
            _devices.Add(new Device { Id = NextId(), Name = "remid", Category = "Điện thoại", Price = 28990000, Quantity = 15 });
            _devices.Add(new Device { Id = NextId(), Name = "hp", Category = "Laptop", Price = 32500000, Quantity = 8 });
            _devices.Add(new Device { Id = NextId(), Name = "Tai nghe ", Category = "Phụ kiện", Price = 7490000, Quantity = 25 });
        }

        private string NextId()
        {
            _idCounter++;
            return "TB" + _idCounter.ToString("D3");
        }

        // =====================================================================
        // 4. VALIDATION
        // =====================================================================
        private bool TryGetPrice(out decimal price)
        {
            return decimal.TryParse(txtPrice.Text.Trim(), NumberStyles.Number, CultureInfo.CurrentCulture, out price)
                   || decimal.TryParse(txtPrice.Text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out price);
        }

        private bool ValidateInput()
        {
            bool isValid = true;
            errorProvider.Clear();

            if (string.IsNullOrWhiteSpace(txtDeviceName.Text))
            {
                errorProvider.SetError(txtDeviceName, "Tên thiết bị không được để trống!");
                isValid = false;
            }

            if (cboCategory.SelectedIndex < 0)
            {
                errorProvider.SetError(cboCategory, "Vui lòng chọn loại thiết bị!");
                isValid = false;
            }

            if (!TryGetPrice(out decimal price))
            {
                errorProvider.SetError(txtPrice, "Đơn giá phải là một số hợp lệ!");
                isValid = false;
            }
            else if (price < 0)
            {
                errorProvider.SetError(txtPrice, "Đơn giá không được nhỏ hơn 0!");
                isValid = false;
            }

            return isValid;
        }

        // =====================================================================
        // 5. XỬ LÝ SỰ KIỆN
        // =====================================================================
        private bool HasSelectedRow => dgvDevices.SelectedRows.Count > 0;

        private void dgvDevices_SelectionChanged(object sender, EventArgs e)
        {
            // Chỉ cho Cập nhật / Xóa khi đang chọn một dòng
            btnUpdate.Enabled = HasSelectedRow;
            btnDelete.Enabled = HasSelectedRow;
            if (HasSelectedRow) errorProvider.Clear();
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            if (!ValidateInput()) return;

            TryGetPrice(out decimal price);

            var device = new Device
            {
                Id = NextId(),   // Trùng với mã đã xem trước ở ô txtDeviceId
                Name = txtDeviceName.Text.Trim(),
                Category = cboCategory.SelectedItem.ToString(),
                Price = price,
                Quantity = (int)numQuantity.Value
            };

            // Thêm vào BindingList -> Grid tự hiển thị, không cần nạp lại
            _devices.Add(device);

            ClearForm();
            MessageBox.Show("Thêm thiết bị thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void btnUpdate_Click(object sender, EventArgs e)
        {
            if (!HasSelectedRow || _bindingSource.Current == null)
            {
                MessageBox.Show("Vui lòng chọn một thiết bị trên danh sách để cập nhật.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!ValidateInput()) return;

            TryGetPrice(out decimal price);

            // Ghi dữ liệu từ Form xuống đối tượng đang chọn.
            // Device cài INotifyPropertyChanged nên Grid tự cập nhật.
            var device = (Device)_bindingSource.Current;
            device.Name = txtDeviceName.Text.Trim();
            device.Category = cboCategory.SelectedItem.ToString();
            device.Price = price;
            device.Quantity = (int)numQuantity.Value;

            errorProvider.Clear();
            MessageBox.Show("Cập nhật thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (!HasSelectedRow || _bindingSource.Current == null)
            {
                MessageBox.Show("Vui lòng chọn một thiết bị để xóa.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var device = (Device)_bindingSource.Current;
            var result = MessageBox.Show(
                $"Bạn có chắc chắn muốn xóa thiết bị \"{device.Name}\" không?",
                "Xác nhận xóa",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                _bindingSource.RemoveCurrent();   // Xóa khỏi BindingList, Grid tự cập nhật
                ClearForm();
            }
        }

        private void btnClear_Click(object sender, EventArgs e)
        {
            ClearForm();
        }

        /// <summary>
        /// Đưa form về trạng thái nhập mới: bỏ chọn dòng, xóa ô nhập,
        /// sinh mã thiết bị mới, xóa icon lỗi.
        /// </summary>
        private void ClearForm()
        {
            dgvDevices.ClearSelection();
            dgvDevices.CurrentCell = null;

            txtDeviceId.Text = "TB" + (_idCounter + 1).ToString("D3");   // Xem trước mã kế tiếp
            txtDeviceName.Clear();
            cboCategory.SelectedIndex = -1;
            txtPrice.Clear();
            numQuantity.Value = 0;

            errorProvider.Clear();
            btnUpdate.Enabled = false;
            btnDelete.Enabled = false;
            txtDeviceName.Focus();
        }

        // Bỏ chọn dòng đầu tiên khi form vừa mở
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            dgvDevices.ClearSelection();
        }
    }
}
