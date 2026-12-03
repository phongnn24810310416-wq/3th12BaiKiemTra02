namespace Bai3_SupermarketMDI;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        // Vòng lặp: Đăng nhập -> Form MDI -> (Đăng xuất thì quay lại Đăng nhập)
        while (true)
        {
            using var login = new frmLogin();
            if (login.ShowDialog() != DialogResult.OK) break;

            var main = new frmMain(login.UserName);
            Application.Run(main);
            if (!main.LoggedOut) break;
        }
    }
}
