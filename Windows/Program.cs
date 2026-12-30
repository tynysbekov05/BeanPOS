using System.Data;
using Bean;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        try
        {
            using var shop = new Shop();
            Application.Run(new Form1(shop));
        }
        catch (Exception e) { MessageBox.Show(Shop.Error(e)); }
    }
}

