using System;
using System.Drawing;
using System.Windows.Forms;

namespace SupermarketApp
{
    /// <summary>
    /// Form con "Quản lý Nhập xuất": nhập/xuất kho làm thay đổi tồn kho trong DataStore.
    /// Vì dùng chung đối tượng Product nên Grid ở frmProductCatalog tự cập nhật theo.
    /// </summary>
    public class frmStockMovement : Form
    {
        private ComboBox cboProduct, cboType;
        private NumericUpDown numAmount;
        private Label lblCurrent;
        private Button btnApply;
        private ListBox lstLog;
        private ErrorProvider errorProvider;
        private BindingSource _bs;

        public frmStockMovement()
        {
            Text = "Quản lý Nhập xuất kho";
            Name = "frmStockMovement";
            ClientSize = new Size(640, 460);
            Font = new Font("Segoe UI", 10F);

            errorProvider = new ErrorProvider { BlinkStyle = ErrorBlinkStyle.NeverBlink };

            var grp = new GroupBox { Text = "Phiếu nhập / xuất", Dock = DockStyle.Top, Height = 190 };

            grp.Controls.Add(new Label { Text = "Sản phẩm:", Left = 20, Top = 38, AutoSize = true });
            cboProduct = new ComboBox { Left = 130, Top = 35, Width = 330, DropDownStyle = ComboBoxStyle.DropDownList };

            grp.Controls.Add(new Label { Text = "Loại phiếu:", Left = 20, Top = 78, AutoSize = true });
            cboType = new ComboBox { Left = 130, Top = 75, Width = 160, DropDownStyle = ComboBoxStyle.DropDownList };
            cboType.Items.AddRange(new object[] { "Nhập kho", "Xuất kho" });
            cboType.SelectedIndex = 0;

            grp.Controls.Add(new Label { Text = "Số lượng:", Left = 20, Top = 118, AutoSize = true });
            numAmount = new NumericUpDown { Left = 130, Top = 115, Width = 160, Minimum = 1, Maximum = 100000, Value = 1 };

            lblCurrent = new Label { Left = 330, Top = 118, AutoSize = true, ForeColor = Color.SteelBlue, Font = new Font("Segoe UI", 10F, FontStyle.Bold) };

            btnApply = new Button { Text = "Xác nhận", Left = 130, Top = 150, Width = 160, Height = 32 };

            grp.Controls.AddRange(new Control[] { cboProduct, cboType, numAmount, lblCurrent, btnApply });

            lstLog = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false };

            Controls.Add(lstLog);
            Controls.Add(grp);

            // Nạp danh sách sản phẩm từ DataStore
            _bs = new BindingSource { DataSource = DataStore.Products };
            cboProduct.DisplayMember = nameof(Product.Name);
            cboProduct.ValueMember = nameof(Product.Id);
            cboProduct.DataSource = _bs;
            cboProduct.SelectedIndex = cboProduct.Items.Count > 0 ? 0 : -1;

            cboProduct.SelectedIndexChanged += (s, e) => UpdateCurrent();
            btnApply.Click += btnApply_Click;
            FormClosed += (s, e) =>
            {
                cboProduct.DataSource = null;   // ngắt liên kết với DataStore khi đóng form
                _bs.Dispose();
            };

            UpdateCurrent();
        }

        private void UpdateCurrent()
        {
            var p = cboProduct.SelectedItem as Product;
            lblCurrent.Text = p == null ? "" : $"Tồn hiện tại: {p.Quantity:N0}";
        }

        private void btnApply_Click(object sender, EventArgs e)
        {
            errorProvider.Clear();

            var p = cboProduct.SelectedItem as Product;
            if (p == null)
            {
                errorProvider.SetError(cboProduct, "Vui lòng chọn sản phẩm!");
                return;
            }

            int amount = (int)numAmount.Value;
            bool isImport = cboType.SelectedIndex == 0;

            if (!isImport && amount > p.Quantity)
            {
                errorProvider.SetError(numAmount, $"Không đủ tồn kho (hiện có {p.Quantity})!");
                return;
            }

            p.Quantity += isImport ? amount : -amount;   // INotifyPropertyChanged -> Grid ở form khác tự cập nhật

            lstLog.Items.Insert(0,
                $"[{DateTime.Now:HH:mm:ss}] {(isImport ? "Nhập" : "Xuất")} {amount} x {p.Name}  ->  tồn mới: {p.Quantity}");
            UpdateCurrent();
        }
    }
}
