using System.ComponentModel;
using System.Diagnostics;

namespace Bai3_SupermarketMDI;

public class RevenueRow
{
    public string Month { get; set; }
    public int Orders { get; set; }
    public decimal Revenue { get; set; }
    public decimal Cost { get; set; }
    public decimal Profit => Revenue - Cost;
}

public class SyncLog
{
    public string Time { get; set; }
    public decimal ExchangeRate { get; set; }
    public int NewOrders { get; set; }
    public int TotalOrders { get; set; }
}

/// <summary>
/// Form con 2 - Báo cáo thống kê và đồng bộ dữ liệu.
///  - Scenario B: tải báo cáo bằng async/await + Task.Run (UI không bị đơ).
///  - Scenario C: tiến trình nền đồng bộ mỗi 2 giây, cập nhật UI an toàn bằng this.Invoke().
/// </summary>
public class frmAsyncReport : Form
{
    private readonly Button btnLoadReport = new() { Text = "Tải Báo Cáo Doanh Thu" };
    private readonly Label lblReportStatus = new() { Text = "Chưa tải dữ liệu.", AutoSize = false, TextAlign = ContentAlignment.MiddleLeft };
    private readonly DataGridView dgvReport = new();

    private readonly Button btnStartSync = new() { Text = "Bắt đầu đồng bộ" };
    private readonly Button btnStopSync = new() { Text = "Dừng đồng bộ", Enabled = false };
    private readonly Label lblRate = new() { Text = "Tỷ giá USD/VND: --", AutoSize = true, Font = new Font("Segoe UI", 10f, FontStyle.Bold) };
    private readonly Label lblOrders = new() { Text = "Đơn hàng mới: --", AutoSize = true, Font = new Font("Segoe UI", 10f, FontStyle.Bold) };
    private readonly Label lblLastSync = new() { Text = "Lần đồng bộ cuối: --", AutoSize = true };
    private readonly DataGridView dgvSync = new();
    private readonly BindingList<SyncLog> _syncLogs = new();

    private CancellationTokenSource _cts;

    public frmAsyncReport()
    {
        Text = "Báo cáo Thống kê và Đồng bộ dữ liệu";
        ClientSize = new Size(900, 640);
        BuildUi();
        FormClosing += (_, _) => _cts?.Cancel();   // dừng tiến trình nền khi đóng form
    }

    // ============================================================ UI
    private void BuildUi()
    {
        // --- Phần trên: báo cáo
        var pnlTop = new Panel { Dock = DockStyle.Top, Height = 52 };
        btnLoadReport.SetBounds(12, 9, 200, 34);
        lblReportStatus.SetBounds(225, 9, 600, 34);
        btnLoadReport.Click += btnLoadReport_Click;
        pnlTop.Controls.AddRange(new Control[] { btnLoadReport, lblReportStatus });

        StyleGrid(dgvReport);
        var right = new DataGridViewCellStyle { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight };
        dgvReport.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Tháng", DataPropertyName = "Month", FillWeight = 14 });
        dgvReport.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Số đơn", DataPropertyName = "Orders", FillWeight = 14, DefaultCellStyle = right });
        dgvReport.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Doanh thu (VNĐ)", DataPropertyName = "Revenue", FillWeight = 24, DefaultCellStyle = right });
        dgvReport.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Giá vốn (VNĐ)", DataPropertyName = "Cost", FillWeight = 24, DefaultCellStyle = right });
        dgvReport.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Lợi nhuận (VNĐ)", DataPropertyName = "Profit", FillWeight = 24, DefaultCellStyle = right });

        // --- Phần dưới: đồng bộ thời gian thực
        var grp = new GroupBox { Text = "Đồng bộ dữ liệu thời gian thực (chu kỳ 2 giây)", Dock = DockStyle.Bottom, Height = 260 };
        var pnlSync = new Panel { Dock = DockStyle.Top, Height = 78 };
        btnStartSync.SetBounds(12, 10, 140, 30);
        btnStopSync.SetBounds(160, 10, 140, 30);
        lblRate.Location = new Point(330, 10);
        lblOrders.Location = new Point(330, 38);
        lblLastSync.Location = new Point(12, 52);
        btnStartSync.Click += btnStartSync_Click;
        btnStopSync.Click += (_, _) => StopSync();
        pnlSync.Controls.AddRange(new Control[] { btnStartSync, btnStopSync, lblRate, lblOrders, lblLastSync });

        StyleGrid(dgvSync);
        dgvSync.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Thời gian", DataPropertyName = "Time" });
        dgvSync.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Tỷ giá USD/VND", DataPropertyName = "ExchangeRate", DefaultCellStyle = new DataGridViewCellStyle { Format = "N0" } });
        dgvSync.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Đơn mới", DataPropertyName = "NewOrders" });
        dgvSync.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Tổng đơn đã quét", DataPropertyName = "TotalOrders" });
        dgvSync.DataSource = _syncLogs;
        grp.Controls.Add(dgvSync);
        grp.Controls.Add(pnlSync);

        Controls.Add(dgvReport);
        Controls.Add(grp);
        Controls.Add(pnlTop);
    }

    private static void StyleGrid(DataGridView g)
    {
        g.Dock = DockStyle.Fill;
        g.AutoGenerateColumns = false;
        g.ReadOnly = true;
        g.AllowUserToAddRows = false;
        g.RowHeadersVisible = false;
        g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
    }

    // ============================================================ Scenario B
    private async void btnLoadReport_Click(object sender, EventArgs e)
    {
        var main = MdiParent as frmMain;
        btnLoadReport.Enabled = false;
        lblReportStatus.Text = "Đang xử lý...";
        main?.BeginBusy("Đang tải báo cáo doanh thu...");
        var sw = Stopwatch.StartNew();
        try
        {
            // Progress<T> tạo trên UI thread -> callback tự động chạy lại trên UI thread
            var progress = new Progress<int>(p =>
            {
                if (IsDisposed) return;
                lblReportStatus.Text = $"Đang xử lý... {p}%";
                main?.SetProgress(p);
            });

            // Task.Run đẩy việc nặng xuống ThreadPool; await trả quyền điều khiển cho UI thread
            List<RevenueRow> rows = await Task.Run(() => BuildReport(progress));

            // Sau await, code tiếp tục chạy trên UI thread -> gán Grid an toàn
            if (IsDisposed) return;
            dgvReport.DataSource = rows;
            lblReportStatus.Text = $"Hoàn tất sau {sw.Elapsed.TotalSeconds:0.0}s - Tổng doanh thu: {rows.Sum(r => r.Revenue):N0} đ, " +
                                   $"lợi nhuận: {rows.Sum(r => r.Profit):N0} đ";
        }
        catch (Exception ex)
        {
            MessageBox.Show("Lỗi khi tải báo cáo: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            main?.EndBusy("Đã tải xong báo cáo doanh thu.");
            if (!IsDisposed) btnLoadReport.Enabled = true;
        }
    }

    /// <summary>Chạy trên Thread phụ: giả lập truy xuất CSDL và tính toán nặng (~4 giây).</summary>
    private static List<RevenueRow> BuildReport(IProgress<int> progress)
    {
        var rnd = new Random(2026);
        var rows = new List<RevenueRow>();
        for (int m = 1; m <= 12; m++)
        {
            double acc = 0;
            for (int i = 1; i <= 3_000_000; i++) acc += Math.Sqrt(i) * Math.Sin(i);   // tính toán lặp nặng
            Thread.Sleep(300);                                                        // giả lập độ trễ truy vấn CSDL
            if (acc == double.MaxValue) Thread.Yield();                               // tránh trình biên dịch tối ưu bỏ vòng lặp

            int orders = rnd.Next(800, 2500);
            decimal revenue = (decimal)orders * rnd.Next(150_000, 450_000);
            decimal cost = Math.Round(revenue * (decimal)(0.60 + rnd.NextDouble() * 0.15));
            rows.Add(new RevenueRow { Month = $"Tháng {m:00}", Orders = orders, Revenue = revenue, Cost = cost });

            progress.Report(m * 100 / 12);
        }
        return rows;
    }

    // ============================================================ Scenario C
    private void btnStartSync_Click(object sender, EventArgs e)
    {
        if (_cts != null) return;
        _cts = new CancellationTokenSource();
        var token = _cts.Token;
        btnStartSync.Enabled = false;
        btnStopSync.Enabled = true;
        (MdiParent as frmMain)?.SetStatus("Đang đồng bộ dữ liệu nền...");

        // Chạy vòng lặp định kỳ trên thread pool
        _ = Task.Run(() => SyncLoop(token), token);
    }

    private void StopSync()
    {
        _cts?.Cancel();
        _cts = null;
        btnStartSync.Enabled = true;
        btnStopSync.Enabled = false;
        (MdiParent as frmMain)?.SetStatus("Đã dừng đồng bộ.");
    }

    /// <summary>Chạy trên Thread phụ. TUYỆT ĐỐI không chạm vào Control trực tiếp ở đây.</summary>
    private async Task SyncLoop(CancellationToken token)
    {
        var rnd = new Random();
        decimal rate = 25_400m;
        int totalOrders = 0;
        try
        {
            while (!token.IsCancellationRequested)
            {
                await Task.Delay(2000, token);                 // chu kỳ 2 giây

                rate += rnd.Next(-30, 31);                     // giả lập tỷ giá thay đổi
                int newOrders = rnd.Next(0, 8);                // giả lập quét đơn hàng mới
                totalOrders += newOrders;
                string time = DateTime.Now.ToString("HH:mm:ss");

                decimal r = rate; int n = newOrders, t = totalOrders;
                RunOnUi(() => ApplySyncResult(time, r, n, t)); // chuyển về UI thread
            }
        }
        catch (OperationCanceledException) { }
        catch (ObjectDisposedException) { }
        catch (InvalidOperationException) { }                  // form đã đóng trong lúc Invoke
    }

    /// <summary>Quy tắc Thread Safety: InvokeRequired -> this.Invoke.</summary>
    private void RunOnUi(Action action)
    {
        if (IsDisposed || !IsHandleCreated) return;
        if (InvokeRequired) this.Invoke(action);
        else action();
    }

    /// <summary>Luôn chạy trên UI thread.</summary>
    private void ApplySyncResult(string time, decimal rate, int newOrders, int totalOrders)
    {
        lblRate.Text = $"Tỷ giá USD/VND: {rate:N0}";
        lblOrders.Text = $"Đơn hàng mới: {newOrders} (tổng: {totalOrders})";
        lblLastSync.Text = $"Lần đồng bộ cuối: {time}";
        (MdiParent as frmMain)?.SetStatus($"Đồng bộ lúc {time} - Tỷ giá {rate:N0}, đơn mới {newOrders}");

        _syncLogs.Insert(0, new SyncLog { Time = time, ExchangeRate = rate, NewOrders = newOrders, TotalOrders = totalOrders });
        if (_syncLogs.Count > 200) _syncLogs.RemoveAt(_syncLogs.Count - 1);
    }
}
