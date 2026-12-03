using System.ComponentModel;
using System.Globalization;

namespace Bai3_SupermarketMDI;

/// <summary>
/// Form con 1 - Danh mục sản phẩm (kế thừa Bài 1 và Bài 2):
/// DataGridView cấu hình thủ công, BindingSource, ErrorProvider, ảnh sản phẩm, Import/Export CSV.
/// </summary>
public class frmProductCatalog : Form
{
    private readonly BindingList<Product> _products = new();
    private readonly BindingSource _bs = new();
    private readonly ErrorProvider _err = new();
    private string _imagePath = "";

    private readonly TextBox txtProductId = new(), txtProductName = new(), txtPrice = new();
    private readonly ComboBox cboCategory = new();
    private readonly NumericUpDown numQuantity = new();
    private readonly PictureBox picProductImage = new();
    private readonly Button btnChooseImage = new(), btnAdd = new(), btnUpdate = new(), btnDelete = new(), btnClear = new();
    private readonly Button btnImport = new(), btnExport = new();
    private readonly DataGridView dgvProducts = new();
    private readonly Label lblSummary = new() { Dock = DockStyle.Bottom, Height = 28, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(8, 0, 0, 0) };

    private static readonly string[] Categories =
        { "Thực phẩm", "Đồ uống", "Gia dụng", "Điện tử", "Mỹ phẩm", "Khác" };

    public frmProductCatalog()
    {
        Text = "Quản lý Sản phẩm";
        ClientSize = new Size(960, 600);
        BuildUi();
        ConfigureGrid();
        _products.Add(new Product { Id = "SP001", Name = "Sữa tươi Vinamilk 1L", Category = "Đồ uống", Price = 32_000, Quantity = 120 });
        _products.Add(new Product { Id = "SP002", Name = "Nồi cơm điện Sharp", Category = "Gia dụng", Price = 1_450_000, Quantity = 15 });
        BindData();
        ClearForm();
        UpdateSummary();
    }

    private void BuildUi()
    {
        var grp = new GroupBox { Text = "Thông tin sản phẩm", Dock = DockStyle.Top, Height = 190 };
        AddRow(grp, "Mã sản phẩm:", txtProductId, 15, 28);
        AddRow(grp, "Tên sản phẩm:", txtProductName, 15, 68);
        AddRow(grp, "Loại:", cboCategory, 15, 108);
        AddRow(grp, "Đơn giá (VNĐ):", txtPrice, 400, 28);
        AddRow(grp, "Số lượng tồn:", numQuantity, 400, 68);
        txtProductId.ReadOnly = true;
        txtProductId.BackColor = SystemColors.Control;
        cboCategory.DropDownStyle = ComboBoxStyle.DropDownList;
        cboCategory.Items.AddRange(Categories);
        txtPrice.TextAlign = HorizontalAlignment.Right;
        numQuantity.Maximum = 1_000_000;

        picProductImage.SetBounds(750, 22, 175, 125);
        picProductImage.BorderStyle = BorderStyle.FixedSingle;
        picProductImage.SizeMode = PictureBoxSizeMode.Zoom;
        btnChooseImage.SetBounds(750, 153, 175, 28);
        btnChooseImage.Text = "[Chọn ảnh]";
        btnChooseImage.Click += btnChooseImage_Click;
        grp.Controls.Add(picProductImage);
        grp.Controls.Add(btnChooseImage);

        var pnl = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(12, 8, 0, 0) };
        foreach (var (btn, text) in new[]
        {
            (btnAdd, "Thêm mới"), (btnUpdate, "Cập nhật"), (btnDelete, "Xóa"), (btnClear, "Làm mới / Hủy"),
            (btnImport, "Import CSV"), (btnExport, "Export CSV")
        })
        {
            btn.Text = text;
            btn.Size = new Size(120, 34);
            btn.Margin = new Padding(0, 0, 10, 0);
            pnl.Controls.Add(btn);
        }
        btnAdd.Click += btnAdd_Click;
        btnUpdate.Click += btnUpdate_Click;
        btnDelete.Click += btnDelete_Click;
        btnClear.Click += (_, _) => ClearForm();
        btnImport.Click += (_, _) => ImportCsv();
        btnExport.Click += (_, _) => ExportCsv();

        Controls.Add(dgvProducts);
        Controls.Add(lblSummary);
        Controls.Add(pnl);
        Controls.Add(grp);

        _err.BlinkStyle = ErrorBlinkStyle.NeverBlink;
        txtProductName.TextChanged += (_, _) => _err.SetError(txtProductName, "");
        txtPrice.TextChanged += (_, _) => _err.SetError(txtPrice, "");
        cboCategory.SelectedIndexChanged += (_, _) => _err.SetError(cboCategory, "");
    }

    private static void AddRow(Control parent, string caption, Control ctl, int x, int y)
    {
        parent.Controls.Add(new Label { Text = caption, Left = x, Top = y + 4, Width = 100 });
        ctl.Left = x + 105; ctl.Top = y; ctl.Width = 200;
        parent.Controls.Add(ctl);
    }

    private void ConfigureGrid()
    {
        dgvProducts.Dock = DockStyle.Fill;
        dgvProducts.AutoGenerateColumns = false;
        dgvProducts.ReadOnly = true;
        dgvProducts.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvProducts.MultiSelect = false;
        dgvProducts.AllowUserToAddRows = false;
        dgvProducts.RowHeadersVisible = false;
        dgvProducts.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

        var right = new DataGridViewCellStyle { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight };
        dgvProducts.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Mã SP", DataPropertyName = "Id", FillWeight = 10 });
        dgvProducts.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Tên sản phẩm", DataPropertyName = "Name", FillWeight = 28 });
        dgvProducts.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Loại", DataPropertyName = "Category", FillWeight = 16 });
        dgvProducts.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Đơn giá", DataPropertyName = "Price", FillWeight = 16, DefaultCellStyle = right });
        dgvProducts.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Tồn kho", DataPropertyName = "Quantity", FillWeight = 10, DefaultCellStyle = right });
        dgvProducts.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Tên file ảnh", DataPropertyName = "ImageFileName", FillWeight = 20 });
    }

    private void BindData()
    {
        _bs.DataSource = _products;
        dgvProducts.DataSource = _bs;
        txtProductId.DataBindings.Add(new Binding("Text", _bs, "Id", true, DataSourceUpdateMode.Never));
        txtProductName.DataBindings.Add(new Binding("Text", _bs, "Name", true, DataSourceUpdateMode.Never));
        cboCategory.DataBindings.Add(new Binding("SelectedItem", _bs, "Category", true, DataSourceUpdateMode.Never));
        txtPrice.DataBindings.Add(new Binding("Text", _bs, "Price", true, DataSourceUpdateMode.Never) { FormatString = "N0" });
        numQuantity.DataBindings.Add(new Binding("Value", _bs, "Quantity", true, DataSourceUpdateMode.Never));

        _bs.CurrentChanged += (_, _) => SyncImageFromCurrent();
        dgvProducts.CellClick += (_, e) =>
        {
            if (e.RowIndex < 0) return;
            foreach (var c in new Control[] { txtProductId, txtProductName, cboCategory, txtPrice, numQuantity })
                foreach (Binding b in c.DataBindings) b.ReadValue();
            SyncImageFromCurrent();
        };
        _products.ListChanged += (_, _) => UpdateSummary();
    }

    private void UpdateSummary() =>
        lblSummary.Text = $"Tổng số sản phẩm: {_products.Count}   |   Tổng SL tồn: {_products.Sum(p => p.Quantity):N0}   |   Tổng giá trị kho: {_products.Sum(p => p.Price * p.Quantity):N0} đ";

    private void SyncImageFromCurrent()
    {
        _err.Clear();
        if (_bs.Current is Product p) { _imagePath = p.ImagePath; ShowImage(_imagePath); }
    }

    private void ShowImage(string path)
    {
        picProductImage.Image?.Dispose();
        picProductImage.Image = null;
        if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;
        try
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var img = Image.FromStream(fs);
            picProductImage.Image = new Bitmap(img);
        }
        catch { }
    }

    private string NextId()
    {
        int max = _products.Select(p => int.TryParse(p.Id.Replace("SP", ""), out var n) ? n : 0).DefaultIfEmpty(0).Max();
        return $"SP{max + 1:000}";
    }

    private static bool TryParsePrice(string text, out decimal price) =>
        decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out price) && price >= 0;

    private bool ValidateInput()
    {
        _err.Clear();
        bool ok = true;
        if (string.IsNullOrWhiteSpace(txtProductName.Text)) { _err.SetError(txtProductName, "Tên sản phẩm không được để trống."); ok = false; }
        if (cboCategory.SelectedIndex < 0) { _err.SetError(cboCategory, "Vui lòng chọn loại sản phẩm."); ok = false; }
        if (!TryParsePrice(txtPrice.Text, out _)) { _err.SetError(txtPrice, "Đơn giá phải là số hợp lệ và không nhỏ hơn 0."); ok = false; }
        return ok;
    }

    private void btnAdd_Click(object sender, EventArgs e)
    {
        if (!ValidateInput()) return;
        TryParsePrice(txtPrice.Text, out var price);
        _products.Add(new Product
        {
            Id = txtProductId.Text, Name = txtProductName.Text.Trim(), Category = (string)cboCategory.SelectedItem,
            Price = price, Quantity = (int)numQuantity.Value, ImagePath = _imagePath
        });
        ClearForm();
    }

    private void btnUpdate_Click(object sender, EventArgs e)
    {
        if (dgvProducts.SelectedRows.Count == 0 || _bs.Current is not Product cur)
        {
            MessageBox.Show("Vui lòng chọn một sản phẩm để cập nhật.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (!ValidateInput()) return;
        TryParsePrice(txtPrice.Text, out var price);
        cur.Name = txtProductName.Text.Trim();
        cur.Category = (string)cboCategory.SelectedItem;
        cur.Price = price;
        cur.Quantity = (int)numQuantity.Value;
        cur.ImagePath = _imagePath;
    }

    private void btnDelete_Click(object sender, EventArgs e)
    {
        if (dgvProducts.SelectedRows.Count == 0 || _bs.Current is not Product cur)
        {
            MessageBox.Show("Vui lòng chọn một sản phẩm để xóa.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (MessageBox.Show($"Xóa sản phẩm \"{cur.Name}\"?", "Xác nhận xóa", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        _bs.RemoveCurrent();
        ClearForm();
    }

    private void ClearForm()
    {
        _err.Clear();
        txtProductId.Text = NextId();
        txtProductName.Clear();
        cboCategory.SelectedIndex = -1;
        txtPrice.Clear();
        numQuantity.Value = 0;
        _imagePath = "";
        ShowImage("");
        dgvProducts.ClearSelection();
        txtProductName.Focus();
    }

    private void btnChooseImage_Click(object sender, EventArgs e)
    {
        using var dlg = new OpenFileDialog { Title = "Chọn ảnh sản phẩm", Filter = "Image files (*.jpg;*.png;*.bmp)|*.jpg;*.png;*.bmp" };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        _imagePath = dlg.FileName;
        ShowImage(_imagePath);
    }

    private void ExportCsv()
    {
        using var dlg = new SaveFileDialog { Filter = "CSV file (*.csv)|*.csv", FileName = $"SanPham_{DateTime.Now:yyyyMMdd_HHmm}.csv" };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            CsvHelper.Export(dlg.FileName, _products);
            MessageBox.Show("Xuất CSV thành công.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    private void ImportCsv()
    {
        using var dlg = new OpenFileDialog { Filter = "CSV file (*.csv)|*.csv", CheckFileExists = true };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            var items = CsvHelper.Import(dlg.FileName, out int errors);
            _products.RaiseListChangedEvents = false;
            _products.Clear();
            foreach (var p in items) _products.Add(p);
            _products.RaiseListChangedEvents = true;
            _products.ResetBindings();
            ClearForm();
            MessageBox.Show($"Đã nạp {items.Count} sản phẩm." + (errors > 0 ? $"\nBỏ qua {errors} dòng lỗi." : ""), "Import CSV");
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }
}
