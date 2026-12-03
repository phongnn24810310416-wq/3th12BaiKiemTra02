using System.ComponentModel;
using System.Globalization;

namespace Bai1_DeviceManager;

/// <summary>
/// BÀI 1 - Quản lý danh mục thiết bị điện tử (Cơ bản và Data Binding).
/// Toàn bộ giao diện và cột DataGridView được dựng bằng code.
/// </summary>
public class frmDeviceManager : Form
{
    private readonly BindingList<Device> _devices = new();
    private readonly BindingSource _bs = new();
    private readonly ErrorProvider _err = new();

    private readonly TextBox txtDeviceId = new();
    private readonly TextBox txtDeviceName = new();
    private readonly ComboBox cboCategory = new();
    private readonly TextBox txtPrice = new();
    private readonly NumericUpDown numQuantity = new();
    private readonly Button btnAdd = new(), btnUpdate = new(), btnDelete = new(), btnClear = new();
    private readonly DataGridView dgvDevices = new();

    private static readonly string[] Categories =
        { "Điện thoại", "Laptop", "Máy tính bảng", "Phụ kiện", "Thiết bị âm thanh", "Thiết bị mạng" };

    public frmDeviceManager()
    {
        Text = "Quản lý danh mục thiết bị điện tử";
        ClientSize = new Size(900, 600);
        MinimumSize = new Size(840, 520);
        StartPosition = FormStartPosition.CenterScreen;

        BuildUi();
        ConfigureGrid();   // cấu hình cột thủ công
        SeedData();
        BindData();        // ràng buộc BindingSource
        ClearForm();
    }

    // ------------------------------------------------------------ UI
    private void BuildUi()
    {
        var grp = new GroupBox { Text = "Thông tin thiết bị", Dock = DockStyle.Top, Height = 150 };
        AddRow(grp, "Mã thiết bị:", txtDeviceId, 15, 30);
        AddRow(grp, "Tên thiết bị:", txtDeviceName, 15, 70);
        AddRow(grp, "Loại thiết bị:", cboCategory, 15, 110);
        AddRow(grp, "Đơn giá (VNĐ):", txtPrice, 450, 30);
        AddRow(grp, "Số lượng tồn:", numQuantity, 450, 70);

        txtDeviceId.ReadOnly = true;
        txtDeviceId.BackColor = SystemColors.Control;
        cboCategory.DropDownStyle = ComboBoxStyle.DropDownList;
        cboCategory.Items.AddRange(Categories);
        txtPrice.TextAlign = HorizontalAlignment.Right;
        numQuantity.Minimum = 0;
        numQuantity.Maximum = 1_000_000;
        numQuantity.ThousandsSeparator = true;

        var pnl = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(12, 8, 0, 0) };
        foreach (var (btn, text) in new[]
        {
            (btnAdd, "Thêm mới"), (btnUpdate, "Cập nhật"), (btnDelete, "Xóa"), (btnClear, "Làm mới / Hủy")
        })
        {
            btn.Text = text;
            btn.Size = new Size(130, 34);
            btn.Margin = new Padding(0, 0, 10, 0);
            pnl.Controls.Add(btn);
        }
        btnAdd.Click += btnAdd_Click;
        btnUpdate.Click += btnUpdate_Click;
        btnDelete.Click += btnDelete_Click;
        btnClear.Click += (_, _) => ClearForm();

        // Control Fill phải được add trước, các control Top add sau
        Controls.Add(dgvDevices);
        Controls.Add(pnl);
        Controls.Add(grp);

        _err.BlinkStyle = ErrorBlinkStyle.NeverBlink;
        txtDeviceName.TextChanged += (_, _) => _err.SetError(txtDeviceName, "");
        txtPrice.TextChanged += (_, _) => _err.SetError(txtPrice, "");
        cboCategory.SelectedIndexChanged += (_, _) => _err.SetError(cboCategory, "");
    }

    private static void AddRow(Control parent, string caption, Control ctl, int x, int y)
    {
        parent.Controls.Add(new Label { Text = caption, Left = x, Top = y + 4, Width = 105 });
        ctl.Left = x + 110;
        ctl.Top = y;
        ctl.Width = 230;
        parent.Controls.Add(ctl);
    }

    private void ConfigureGrid()
    {
        dgvDevices.Dock = DockStyle.Fill;
        dgvDevices.AutoGenerateColumns = false;                       // yêu cầu đề bài
        dgvDevices.ReadOnly = true;                                   // không sửa trực tiếp
        dgvDevices.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvDevices.MultiSelect = false;
        dgvDevices.AllowUserToAddRows = false;
        dgvDevices.AllowUserToDeleteRows = false;
        dgvDevices.RowHeadersVisible = false;
        dgvDevices.BackgroundColor = SystemColors.Window;
        dgvDevices.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgvDevices.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.WhiteSmoke };

        dgvDevices.Columns.Add(new DataGridViewTextBoxColumn
        { Name = "colId", HeaderText = "Mã TB", DataPropertyName = "Id", FillWeight = 12 });
        dgvDevices.Columns.Add(new DataGridViewTextBoxColumn
        { Name = "colName", HeaderText = "Tên thiết bị", DataPropertyName = "Name", FillWeight = 35 });
        dgvDevices.Columns.Add(new DataGridViewTextBoxColumn
        { Name = "colCategory", HeaderText = "Loại", DataPropertyName = "Category", FillWeight = 20 });
        dgvDevices.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "colPrice", HeaderText = "Đơn giá (VNĐ)", DataPropertyName = "Price", FillWeight = 20,
            DefaultCellStyle = new DataGridViewCellStyle { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight }
        });
        dgvDevices.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "colQty", HeaderText = "Tồn kho", DataPropertyName = "Quantity", FillWeight = 13,
            DefaultCellStyle = new DataGridViewCellStyle { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight }
        });
    }

    // ------------------------------------------------------------ Data
    private void SeedData()
    {
        _devices.Add(new Device { Id = "TB001", Name = "iPhone 15 Pro", Category = "Điện thoại", Price = 28_990_000, Quantity = 12 });
        _devices.Add(new Device { Id = "TB002", Name = "Dell XPS 13", Category = "Laptop", Price = 32_500_000, Quantity = 5 });
        _devices.Add(new Device { Id = "TB003", Name = "Tai nghe Sony WH-1000XM5", Category = "Thiết bị âm thanh", Price = 7_490_000, Quantity = 20 });
    }

    private void BindData()
    {
        _bs.DataSource = _devices;
        dgvDevices.DataSource = _bs;

        // Binding: đối tượng đang chọn -> Control (UpdateMode Never: chỉ ghi xuống khi bấm Cập nhật)
        txtDeviceId.DataBindings.Add(new Binding("Text", _bs, "Id", true, DataSourceUpdateMode.Never));
        txtDeviceName.DataBindings.Add(new Binding("Text", _bs, "Name", true, DataSourceUpdateMode.Never));
        cboCategory.DataBindings.Add(new Binding("SelectedItem", _bs, "Category", true, DataSourceUpdateMode.Never));
        txtPrice.DataBindings.Add(new Binding("Text", _bs, "Price", true, DataSourceUpdateMode.Never) { FormatString = "N0" });
        numQuantity.DataBindings.Add(new Binding("Value", _bs, "Quantity", true, DataSourceUpdateMode.Never));

        _bs.CurrentChanged += (_, _) => _err.Clear();
        // Click lại đúng dòng đang là Current (sau khi Làm mới) thì Position không đổi -> đọc lại thủ công
        dgvDevices.CellClick += (_, e) => { if (e.RowIndex >= 0) RefreshBindings(); };
    }

    private void RefreshBindings()
    {
        foreach (var c in new Control[] { txtDeviceId, txtDeviceName, cboCategory, txtPrice, numQuantity })
            foreach (Binding b in c.DataBindings)
                b.ReadValue();
        _err.Clear();
    }

    private string NextId()
    {
        int max = _devices.Select(d => int.TryParse(d.Id.Replace("TB", ""), out var n) ? n : 0)
                          .DefaultIfEmpty(0).Max();
        return $"TB{max + 1:000}";
    }

    // ------------------------------------------------------------ Validation
    private static bool TryParsePrice(string text, out decimal price) =>
        decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out price) && price >= 0;

    private bool ValidateInput()
    {
        _err.Clear();
        bool ok = true;

        if (string.IsNullOrWhiteSpace(txtDeviceName.Text))
        {
            _err.SetError(txtDeviceName, "Tên thiết bị không được để trống.");
            ok = false;
        }
        if (cboCategory.SelectedIndex < 0)
        {
            _err.SetError(cboCategory, "Vui lòng chọn loại thiết bị.");
            ok = false;
        }
        if (!TryParsePrice(txtPrice.Text, out _))
        {
            _err.SetError(txtPrice, "Đơn giá phải là số hợp lệ và không nhỏ hơn 0.");
            ok = false;
        }
        return ok;
    }

    // ------------------------------------------------------------ Events
    private void btnAdd_Click(object sender, EventArgs e)
    {
        if (!ValidateInput()) return;
        TryParsePrice(txtPrice.Text, out var price);

        _devices.Add(new Device
        {
            Id = txtDeviceId.Text,
            Name = txtDeviceName.Text.Trim(),
            Category = (string)cboCategory.SelectedItem,
            Price = price,
            Quantity = (int)numQuantity.Value
        });   // Grid tự hiển thị, không cần nạp lại dữ liệu

        ClearForm();
        if (dgvDevices.RowCount > 0)
            dgvDevices.FirstDisplayedScrollingRowIndex = dgvDevices.RowCount - 1;
    }

    private void btnUpdate_Click(object sender, EventArgs e)
    {
        if (dgvDevices.SelectedRows.Count == 0 || _bs.Current is not Device current)
        {
            MessageBox.Show("Vui lòng chọn một thiết bị trên danh sách để cập nhật.", "Thông báo",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (!ValidateInput()) return;
        TryParsePrice(txtPrice.Text, out var price);

        // Ghi xuống đối tượng; INotifyPropertyChanged làm Grid tự cập nhật
        current.Name = txtDeviceName.Text.Trim();
        current.Category = (string)cboCategory.SelectedItem;
        current.Price = price;
        current.Quantity = (int)numQuantity.Value;

        MessageBox.Show("Cập nhật thành công.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void btnDelete_Click(object sender, EventArgs e)
    {
        if (dgvDevices.SelectedRows.Count == 0 || _bs.Current is not Device current)
        {
            MessageBox.Show("Vui lòng chọn một thiết bị để xóa.", "Thông báo",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var rs = MessageBox.Show($"Bạn có chắc muốn xóa thiết bị \"{current.Name}\"?", "Xác nhận xóa",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (rs != DialogResult.Yes) return;

        _bs.RemoveCurrent();
        ClearForm();
    }

    private void ClearForm()
    {
        _err.Clear();
        txtDeviceId.Text = NextId();
        txtDeviceName.Clear();
        cboCategory.SelectedIndex = -1;
        txtPrice.Clear();
        numQuantity.Value = 0;
        dgvDevices.ClearSelection();
        txtDeviceName.Focus();
    }
}
