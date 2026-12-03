using System.ComponentModel;

namespace Bai3_SupermarketMDI;

public class StockMovement
{
    public DateTime Time { get; set; }
    public string Type { get; set; }
    public string ProductName { get; set; }
    public int Quantity { get; set; }
}

/// <summary>Form con phụ cho menu "Quản lý Nhập xuất": ghi nhận phiếu nhập / xuất kho đơn giản.</summary>
public class frmStockMovement : Form
{
    private readonly BindingList<StockMovement> _list = new();
    private readonly ComboBox cboType = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox txtProduct = new();
    private readonly NumericUpDown numQty = new() { Minimum = 1, Maximum = 100000, Value = 1 };
    private readonly DataGridView dgv = new();
    private readonly ErrorProvider _err = new();

    public frmStockMovement()
    {
        Text = "Quản lý Nhập xuất";
        ClientSize = new Size(720, 420);

        var pnl = new Panel { Dock = DockStyle.Top, Height = 60 };
        cboType.Items.AddRange(new object[] { "Nhập", "Xuất" });
        cboType.SelectedIndex = 0;
        cboType.SetBounds(12, 18, 90, 25);
        txtProduct.SetBounds(112, 18, 250, 25);
        numQty.SetBounds(372, 18, 90, 25);
        var btn = new Button { Text = "Ghi nhận", Left = 475, Top = 15, Width = 110, Height = 30 };
        btn.Click += (_, _) =>
        {
            _err.Clear();
            if (string.IsNullOrWhiteSpace(txtProduct.Text)) { _err.SetError(txtProduct, "Nhập tên sản phẩm."); return; }
            _list.Add(new StockMovement { Time = DateTime.Now, Type = (string)cboType.SelectedItem, ProductName = txtProduct.Text.Trim(), Quantity = (int)numQty.Value });
            txtProduct.Clear();
        };
        pnl.Controls.AddRange(new Control[] { cboType, txtProduct, numQty, btn });

        dgv.Dock = DockStyle.Fill;
        dgv.AutoGenerateColumns = false;
        dgv.ReadOnly = true;
        dgv.AllowUserToAddRows = false;
        dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgv.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Thời gian", DataPropertyName = "Time", DefaultCellStyle = new DataGridViewCellStyle { Format = "dd/MM/yyyy HH:mm:ss" } });
        dgv.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Loại phiếu", DataPropertyName = "Type", FillWeight = 40 });
        dgv.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Sản phẩm", DataPropertyName = "ProductName", FillWeight = 120 });
        dgv.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Số lượng", DataPropertyName = "Quantity", FillWeight = 50 });
        dgv.DataSource = _list;

        Controls.Add(dgv);
        Controls.Add(pnl);
    }
}
