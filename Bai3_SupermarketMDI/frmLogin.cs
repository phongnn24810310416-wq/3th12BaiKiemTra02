namespace Bai3_SupermarketMDI;

/// <summary>Đăng nhập đơn giản (tài khoản demo: admin / 123).</summary>
public class frmLogin : Form
{
    private readonly TextBox txtUser = new() { Text = "admin" };
    private readonly TextBox txtPass = new() { UseSystemPasswordChar = true };
    public string UserName => txtUser.Text.Trim();

    public frmLogin()
    {
        Text = "Đăng nhập hệ thống siêu thị";
        ClientSize = new Size(340, 170);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;

        Controls.Add(new Label { Text = "Tài khoản:", Left = 20, Top = 24, Width = 80 });
        Controls.Add(new Label { Text = "Mật khẩu:", Left = 20, Top = 64, Width = 80 });
        txtUser.SetBounds(105, 20, 210, 25);
        txtPass.SetBounds(105, 60, 210, 25);
        Controls.Add(txtUser);
        Controls.Add(txtPass);

        var btnOk = new Button { Text = "Đăng nhập", Left = 105, Top = 105, Width = 100, Height = 32 };
        var btnCancel = new Button { Text = "Thoát", Left = 215, Top = 105, Width = 100, Height = 32, DialogResult = DialogResult.Cancel };
        btnOk.Click += (_, _) =>
        {
            if (txtUser.Text.Trim() == "admin" && txtPass.Text == "123") DialogResult = DialogResult.OK;
            else MessageBox.Show("Sai tài khoản hoặc mật khẩu.\n(Demo: admin / 123)", "Đăng nhập", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        };
        Controls.Add(btnOk);
        Controls.Add(btnCancel);
        AcceptButton = btnOk;
        CancelButton = btnCancel;
    }
}
