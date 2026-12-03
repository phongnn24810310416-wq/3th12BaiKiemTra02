namespace Bai3_SupermarketMDI;

/// <summary>Form cha MDI (IsMdiContainer = true).</summary>
public class frmMain : Form
{
    private readonly MenuStrip menuStrip = new();
    private readonly StatusStrip statusStrip = new();
    private readonly ToolStripStatusLabel lblUser = new();
    private readonly ToolStripStatusLabel lblStatus = new() { Spring = true, TextAlign = ContentAlignment.MiddleLeft, Text = "Sẵn sàng" };
    private readonly ToolStripProgressBar prgBusy = new() { Width = 180, Visible = false };
    private int _busyCount;

    public bool LoggedOut { get; private set; }

    public frmMain(string userName)
    {
        Text = "Hệ thống quản lý siêu thị (MDI)";
        IsMdiContainer = true;
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(900, 600);

        lblUser.Text = $"Người dùng: {userName}";
        lblUser.BorderSides = ToolStripStatusLabelBorderSides.Right;
        statusStrip.Items.AddRange(new ToolStripItem[] { lblUser, lblStatus, prgBusy });

        BuildMenu();
        Controls.Add(statusStrip);
        Controls.Add(menuStrip);
        MainMenuStrip = menuStrip;

        FormClosing += (_, e) =>
        {
            if (LoggedOut || e.CloseReason != CloseReason.UserClosing) return;
            if (MessageBox.Show("Bạn có chắc chắn muốn thoát chương trình?", "Xác nhận thoát",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                e.Cancel = true;
        };
    }

    private void BuildMenu()
    {
        var mSys = new ToolStripMenuItem("Hệ thống");
        mSys.DropDownItems.Add(new ToolStripMenuItem("Đăng xuất", null, (_, _) => Logout()));
        mSys.DropDownItems.Add(new ToolStripMenuItem("Thoát", null, (_, _) => Close()));

        var mCat = new ToolStripMenuItem("Danh mục");
        mCat.DropDownItems.Add(new ToolStripMenuItem("Quản lý Sản phẩm", null, (_, _) => OpenChild<frmProductCatalog>()));
        mCat.DropDownItems.Add(new ToolStripMenuItem("Quản lý Nhập xuất", null, (_, _) => OpenChild<frmStockMovement>()));

        var mRpt = new ToolStripMenuItem("Báo cáo");
        mRpt.DropDownItems.Add(new ToolStripMenuItem("Thống kê Doanh thu", null, (_, _) => OpenChild<frmAsyncReport>()));

        var mWin = new ToolStripMenuItem("Cửa sổ");
        mWin.DropDownItems.Add(new ToolStripMenuItem("Cascade", null, (_, _) => LayoutMdi(MdiLayout.Cascade)));
        mWin.DropDownItems.Add(new ToolStripMenuItem("Tile Horizontal", null, (_, _) => LayoutMdi(MdiLayout.TileHorizontal)));
        mWin.DropDownItems.Add(new ToolStripMenuItem("Tile Vertical", null, (_, _) => LayoutMdi(MdiLayout.TileVertical)));

        menuStrip.Items.AddRange(new ToolStripItem[] { mSys, mCat, mRpt, mWin });
        menuStrip.MdiWindowListItem = mWin;   // liệt kê các cửa sổ con đang mở
    }

    /// <summary>Scenario A: đã mở thì Activate, chưa thì tạo mới + MdiParent + Show.</summary>
    private void OpenChild<T>() where T : Form, new()
    {
        var existing = MdiChildren.OfType<T>().FirstOrDefault();
        if (existing != null && !existing.IsDisposed)
        {
            if (existing.WindowState == FormWindowState.Minimized)
                existing.WindowState = FormWindowState.Normal;
            existing.Activate();
            return;
        }
        var child = new T { MdiParent = this };
        child.Show();
    }

    private void Logout()
    {
        if (MessageBox.Show("Bạn muốn đăng xuất?", "Đăng xuất", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;
        LoggedOut = true;
        Close();
    }

    // ------------------------------------------------ API dùng chung cho Form con
    /// <summary>Bật ProgressBar (dạng marquee) khi bắt đầu tác vụ nặng. Gọi từ UI thread.</summary>
    public void BeginBusy(string message)
    {
        _busyCount++;
        prgBusy.Style = ProgressBarStyle.Marquee;
        prgBusy.MarqueeAnimationSpeed = 30;
        prgBusy.Visible = true;
        lblStatus.Text = message;
    }

    /// <summary>Hiển thị % tiến độ (0-100). Gọi từ UI thread.</summary>
    public void SetProgress(int percent)
    {
        prgBusy.Style = ProgressBarStyle.Continuous;
        prgBusy.Minimum = 0;
        prgBusy.Maximum = 100;
        prgBusy.Value = Math.Clamp(percent, 0, 100);
    }

    public void EndBusy(string message = "Sẵn sàng")
    {
        _busyCount = Math.Max(0, _busyCount - 1);
        if (_busyCount == 0) prgBusy.Visible = false;
        lblStatus.Text = message;
    }

    public void SetStatus(string message) => lblStatus.Text = message;
}
