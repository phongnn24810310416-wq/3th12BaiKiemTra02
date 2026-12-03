using System.ComponentModel;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Bai2_InventoryManager;

/// <summary>
/// BÀI 2 - Quản lý kho và xuất báo cáo tổng hợp (Trung cấp và System Dialogs).
/// </summary>
public class frmInventoryManager : Form
{
    private readonly BindingList<Product> _products = new();
    private readonly BindingSource _bs = new();
    private readonly ErrorProvider _err = new();
    private string _imagePath = "";

    // Điều khiển nhập liệu
    private readonly TextBox txtProductId = new(), txtProductName = new(), txtPrice = new();
    private readonly ComboBox cboCategory = new();
    private readonly NumericUpDown numQuantity = new();
    private readonly PictureBox picProductImage = new();
    private readonly Button btnChooseImage = new();
    private readonly Button btnAdd = new(), btnUpdate = new(), btnDelete = new(), btnClear = new();
    private readonly DataGridView dgvProducts = new();

    // Thanh điều khiển
    private readonly MenuStrip menuStrip = new();
    private readonly ToolStrip toolStrip = new();
    private readonly StatusStrip statusStrip = new();
    private readonly ToolStripStatusLabel lblCount = new(), lblTotal = new(), lblClock = new();
    private readonly ToolStripStatusLabel lblSpacer = new() { Spring = true };
    private readonly System.Windows.Forms.Timer _clock = new() { Interval = 1000 };

    private static readonly string[] Categories =
        { "Điện thoại", "Laptop", "Máy tính bảng", "Phụ kiện", "Thiết bị âm thanh", "Thiết bị mạng" };

    public frmInventoryManager()
    {
        Text = "Quản lý kho hàng - Xuất / Nhập báo cáo";
        ClientSize = new Size(960, 680);
        MinimumSize = new Size(940, 600);
        StartPosition = FormStartPosition.CenterScreen;

        BuildUi();
        BuildMenuAndToolbar();
        BuildStatusBar();
        ConfigureGrid();
        SeedData();
        BindData();
        ClearForm();
        UpdateStatus();

        _clock.Tick += (_, _) => lblClock.Text = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");
        _clock.Start();
        lblClock.Text = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");
    }

    // ============================================================ UI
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
        numQuantity.Minimum = 0;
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

        // Thứ tự add: Fill trước -> Top (nhóm, nút) -> ToolStrip -> StatusStrip -> MenuStrip
        Controls.Add(dgvProducts);
        Controls.Add(pnl);
        Controls.Add(grp);
        Controls.Add(toolStrip);
        Controls.Add(statusStrip);
        Controls.Add(menuStrip);
        MainMenuStrip = menuStrip;

        _err.BlinkStyle = ErrorBlinkStyle.NeverBlink;
        txtProductName.TextChanged += (_, _) => _err.SetError(txtProductName, "");
        txtPrice.TextChanged += (_, _) => _err.SetError(txtPrice, "");
        cboCategory.SelectedIndexChanged += (_, _) => _err.SetError(cboCategory, "");

        FormClosing += frmInventoryManager_FormClosing;
    }

    private static void AddRow(Control parent, string caption, Control ctl, int x, int y)
    {
        parent.Controls.Add(new Label { Text = caption, Left = x, Top = y + 4, Width = 100 });
        ctl.Left = x + 105;
        ctl.Top = y;
        ctl.Width = 200;
        parent.Controls.Add(ctl);
    }

    private static Image Icon16(Icon icon) => new Bitmap(icon.ToBitmap(), new Size(16, 16));

    private void BuildMenuAndToolbar()
    {
        var icoOpen = Icon16(SystemIcons.Application);
        var icoSave = Icon16(SystemIcons.Shield);
        var icoImport = Icon16(SystemIcons.Information);
        var icoExport = Icon16(SystemIcons.Question);
        var icoExit = Icon16(SystemIcons.Error);

        // ----- MenuStrip
        var mSystem = new ToolStripMenuItem("System");
        mSystem.DropDownItems.Add(new ToolStripMenuItem("Open File...", icoOpen, (_, _) => OpenDataFile()) { ShortcutKeys = Keys.Control | Keys.O });
        mSystem.DropDownItems.Add(new ToolStripMenuItem("Save Report...", icoSave, (_, _) => SaveReport()) { ShortcutKeys = Keys.Control | Keys.S });
        mSystem.DropDownItems.Add(new ToolStripSeparator());
        mSystem.DropDownItems.Add(new ToolStripMenuItem("Exit", icoExit, (_, _) => Close()) { ShortcutKeys = Keys.Alt | Keys.F4 });

        var mTools = new ToolStripMenuItem("Tools");
        mTools.DropDownItems.Add(new ToolStripMenuItem("Import CSV...", icoImport, (_, _) => ImportCsv()));
        mTools.DropDownItems.Add(new ToolStripMenuItem("Export CSV...", icoExport, (_, _) => ExportCsv()));

        menuStrip.Items.AddRange(new ToolStripItem[] { mSystem, mTools });

        // ----- ToolStrip (nút nhanh có icon)
        toolStrip.Items.Add(new ToolStripButton("Open", icoOpen, (_, _) => OpenDataFile()) { DisplayStyle = ToolStripItemDisplayStyle.ImageAndText });
        toolStrip.Items.Add(new ToolStripButton("Save Report", icoSave, (_, _) => SaveReport()) { DisplayStyle = ToolStripItemDisplayStyle.ImageAndText });
        toolStrip.Items.Add(new ToolStripSeparator());
        toolStrip.Items.Add(new ToolStripButton("Import CSV", icoImport, (_, _) => ImportCsv()) { DisplayStyle = ToolStripItemDisplayStyle.ImageAndText });
        toolStrip.Items.Add(new ToolStripButton("Export CSV", icoExport, (_, _) => ExportCsv()) { DisplayStyle = ToolStripItemDisplayStyle.ImageAndText });
        toolStrip.Items.Add(new ToolStripSeparator());
        toolStrip.Items.Add(new ToolStripButton("Exit", icoExit, (_, _) => Close()) { DisplayStyle = ToolStripItemDisplayStyle.ImageAndText });
    }

    private void BuildStatusBar()
    {
        foreach (var l in new[] { lblCount, lblTotal, lblClock })
            l.BorderSides = ToolStripStatusLabelBorderSides.Right;
        statusStrip.Items.AddRange(new ToolStripItem[] { lblCount, lblTotal, lblSpacer, lblClock });
    }

    private void ConfigureGrid()
    {
        dgvProducts.Dock = DockStyle.Fill;
        dgvProducts.AutoGenerateColumns = false;
        dgvProducts.ReadOnly = true;
        dgvProducts.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvProducts.MultiSelect = false;
        dgvProducts.AllowUserToAddRows = false;
        dgvProducts.AllowUserToDeleteRows = false;
        dgvProducts.RowHeadersVisible = false;
        dgvProducts.BackgroundColor = SystemColors.Window;
        dgvProducts.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

        var right = new DataGridViewCellStyle { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight };
        dgvProducts.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Mã SP", DataPropertyName = "Id", FillWeight = 10 });
        dgvProducts.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Tên sản phẩm", DataPropertyName = "Name", FillWeight = 28 });
        dgvProducts.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Loại", DataPropertyName = "Category", FillWeight = 16 });
        dgvProducts.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Đơn giá", DataPropertyName = "Price", FillWeight = 16, DefaultCellStyle = right });
        dgvProducts.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Tồn kho", DataPropertyName = "Quantity", FillWeight = 10, DefaultCellStyle = right });
        dgvProducts.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Tên file ảnh", DataPropertyName = "ImageFileName", FillWeight = 20 });
    }

    // ============================================================ Data
    private void SeedData()
    {
        _products.Add(new Product { Id = "SP001", Name = "iPhone 15 Pro", Category = "Điện thoại", Price = 28_990_000, Quantity = 12 });
        _products.Add(new Product { Id = "SP002", Name = "Dell XPS 13", Category = "Laptop", Price = 32_500_000, Quantity = 5 });
        _products.Add(new Product { Id = "SP003", Name = "Chuột Logitech MX Master 3S", Category = "Phụ kiện", Price = 2_390_000, Quantity = 30 });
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

        // Mỗi khi danh sách thay đổi (Thêm/Sửa/Xóa/Import) -> cập nhật StatusStrip
        _products.ListChanged += (_, _) => UpdateStatus();
    }

    private void SyncImageFromCurrent()
    {
        _err.Clear();
        if (_bs.Current is Product p)
        {
            _imagePath = p.ImagePath;
            ShowImage(_imagePath);
        }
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
            picProductImage.Image = new Bitmap(img);   // copy để không khóa file
        }
        catch { /* file ảnh hỏng: bỏ qua */ }
    }

    private void UpdateStatus()
    {
        int totalQty = _products.Sum(p => p.Quantity);
        decimal totalValue = _products.Sum(p => p.Price * p.Quantity);
        lblCount.Text = $"Số sản phẩm: {_products.Count}  |  Tổng SL tồn: {totalQty:N0}";
        lblTotal.Text = $"Tổng giá trị kho: {totalValue:N0} đ";
    }

    private string NextId()
    {
        int max = _products.Select(p => int.TryParse(p.Id.Replace("SP", ""), out var n) ? n : 0)
                           .DefaultIfEmpty(0).Max();
        return $"SP{max + 1:000}";
    }

    private void ReplaceAll(IEnumerable<Product> items)
    {
        _products.RaiseListChangedEvents = false;
        _products.Clear();
        foreach (var p in items) _products.Add(p);
        _products.RaiseListChangedEvents = true;
        _products.ResetBindings();    // phát sự kiện Reset -> cập nhật Grid + StatusStrip
        ClearForm();
    }

    // ============================================================ Validation
    private static bool TryParsePrice(string text, out decimal price) =>
        decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out price) && price >= 0;

    private bool ValidateInput()
    {
        _err.Clear();
        bool ok = true;
        if (string.IsNullOrWhiteSpace(txtProductName.Text))
        { _err.SetError(txtProductName, "Tên sản phẩm không được để trống."); ok = false; }
        if (cboCategory.SelectedIndex < 0)
        { _err.SetError(cboCategory, "Vui lòng chọn loại sản phẩm."); ok = false; }
        if (!TryParsePrice(txtPrice.Text, out _))
        { _err.SetError(txtPrice, "Đơn giá phải là số hợp lệ và không nhỏ hơn 0."); ok = false; }
        return ok;
    }

    // ============================================================ CRUD
    private void btnAdd_Click(object sender, EventArgs e)
    {
        if (!ValidateInput()) return;
        TryParsePrice(txtPrice.Text, out var price);
        _products.Add(new Product
        {
            Id = txtProductId.Text,
            Name = txtProductName.Text.Trim(),
            Category = (string)cboCategory.SelectedItem,
            Price = price,
            Quantity = (int)numQuantity.Value,
            ImagePath = _imagePath
        });
        ClearForm();
    }

    private void btnUpdate_Click(object sender, EventArgs e)
    {
        if (dgvProducts.SelectedRows.Count == 0 || _bs.Current is not Product current)
        {
            MessageBox.Show("Vui lòng chọn một sản phẩm để cập nhật.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (!ValidateInput()) return;
        TryParsePrice(txtPrice.Text, out var price);
        current.Name = txtProductName.Text.Trim();
        current.Category = (string)cboCategory.SelectedItem;
        current.Price = price;
        current.Quantity = (int)numQuantity.Value;
        current.ImagePath = _imagePath;
    }

    private void btnDelete_Click(object sender, EventArgs e)
    {
        if (dgvProducts.SelectedRows.Count == 0 || _bs.Current is not Product current)
        {
            MessageBox.Show("Vui lòng chọn một sản phẩm để xóa.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (MessageBox.Show($"Xóa sản phẩm \"{current.Name}\"?", "Xác nhận xóa",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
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

    // ============================================================ System Dialogs
    private void btnChooseImage_Click(object sender, EventArgs e)
    {
        using var dlg = new OpenFileDialog
        {
            Title = "Chọn ảnh sản phẩm",
            Filter = "Image files (*.jpg;*.png;*.bmp)|*.jpg;*.png;*.bmp",
            CheckFileExists = true
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        _imagePath = dlg.FileName;
        ShowImage(_imagePath);
    }

    private void ExportCsv()
    {
        using var dlg = new SaveFileDialog
        {
            Title = "Xuất báo cáo CSV",
            Filter = "CSV file (*.csv)|*.csv",
            FileName = $"BaoCaoKho_{DateTime.Now:yyyyMMdd_HHmm}.csv"
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            CsvHelper.Export(dlg.FileName, _products);
            MessageBox.Show($"Đã xuất {_products.Count} sản phẩm ra file:\n{dlg.FileName}", "Xuất CSV thành công",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Không thể ghi file: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ImportCsv()
    {
        using var dlg = new OpenFileDialog { Title = "Chọn file CSV", Filter = "CSV file (*.csv)|*.csv", CheckFileExists = true };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        LoadFile(dlg.FileName);
    }

    private void OpenDataFile()
    {
        using var dlg = new OpenFileDialog
        {
            Title = "Mở file dữ liệu",
            Filter = "Data files (*.csv;*.json)|*.csv;*.json|CSV (*.csv)|*.csv|JSON (*.json)|*.json",
            CheckFileExists = true
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        LoadFile(dlg.FileName);
    }

    private void LoadFile(string path)
    {
        try
        {
            int errors = 0;
            List<Product> items = Path.GetExtension(path).Equals(".json", StringComparison.OrdinalIgnoreCase)
                ? JsonSerializer.Deserialize<List<Product>>(File.ReadAllText(path, Encoding.UTF8)) ?? new()
                : CsvHelper.Import(path, out errors);

            ReplaceAll(items);
            MessageBox.Show($"Đã nạp {items.Count} sản phẩm." + (errors > 0 ? $"\nBỏ qua {errors} dòng không hợp lệ." : ""),
                "Nạp dữ liệu", MessageBoxButtons.OK, errors > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Không đọc được file: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void SaveReport()
    {
        using var dlg = new SaveFileDialog
        {
            Title = "Lưu báo cáo tổng hợp",
            Filter = "Text file (*.txt)|*.txt",
            FileName = $"TongHopKho_{DateTime.Now:yyyyMMdd_HHmm}.txt"
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        var sb = new StringBuilder();
        sb.AppendLine("BÁO CÁO TỔNG HỢP KHO HÀNG");
        sb.AppendLine($"Thời gian: {DateTime.Now:dd/MM/yyyy HH:mm:ss}");
        sb.AppendLine(new string('-', 80));
        sb.AppendLine($"{"Mã",-8}{"Tên sản phẩm",-34}{"SL",8}{"Đơn giá",16}{"Thành tiền",18}");
        foreach (var p in _products)
            sb.AppendLine($"{p.Id,-8}{p.Name,-34}{p.Quantity,8:N0}{p.Price,16:N0}{p.Price * p.Quantity,18:N0}");
        sb.AppendLine(new string('-', 80));
        sb.AppendLine($"Tổng số sản phẩm : {_products.Count}");
        sb.AppendLine($"Tổng số lượng tồn: {_products.Sum(p => p.Quantity):N0}");
        sb.AppendLine($"Tổng giá trị kho : {_products.Sum(p => p.Price * p.Quantity):N0} đ");
        try
        {
            File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
            MessageBox.Show("Đã lưu báo cáo.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Không thể ghi file: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void frmInventoryManager_FormClosing(object sender, FormClosingEventArgs e)
    {
        if (e.CloseReason != CloseReason.UserClosing) return;
        var rs = MessageBox.Show("Bạn có chắc chắn muốn thoát chương trình?", "Xác nhận thoát",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (rs != DialogResult.Yes) e.Cancel = true;
        else _clock.Stop();
    }
}
