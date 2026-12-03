namespace Bai2_InventoryManager;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new frmInventoryManager());
    }
}
