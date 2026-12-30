using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Bean;

AppBuilder.Configure<CoffeeApp>().UseHeadless(new AvaloniaHeadlessPlatformOptions()).SetupWithoutStarting();
void Check(bool ok, string detail)
{
    if (!ok) throw new Exception(detail);
}

foreach (var (width,height) in new[]{(375,667),(390,844),(1280,720),(1440,900)})
{
    using var shop = new Shop(":memory:");
    var window = new MacPages(shop).Window;
    window.Width = width;
    window.Height = height;
    window.Show();
    void Update()
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }
    IEnumerable<T> Find<T>() => window.GetVisualDescendants().OfType<T>();
    void See(string text)
    {
        Update();
        Check(Find<TextBlock>().Any(t => t.Text?.Contains(text) == true), text);
    }
    void Type(int index,string value)
    {
        var box = Find<TextBox>().ElementAt(index);
        box.Focus();
        box.SelectAll();
        window.KeyTextInput(value);
        Update();
    }
    void Click(string name, bool last = false)
    {
        Update();
        var buttons = Find<Button>().Where(b => (string)b.Tag == name);
        var b = last ? buttons.Last() : buttons.First();
        var scroll = (ScrollViewer)window.Content;
        for (int i=0;i<150;i++)
        {
            var p = b.TranslatePoint(new Point(b.Bounds.Width/2,b.Bounds.Height/2),window).Value;
            Check(p.X > 0 && p.X < width, name + " clipped");
            if (p.Y > 0 && p.Y < height)
            {
                window.MouseMove(p);
                window.MouseDown(p, MouseButton.Left);
                window.MouseUp(p, MouseButton.Left);
                Update();
                return;
            }
            window.MouseWheel(new Point(100,200), new Vector(0,p.Y<0?3:-3));
            Update();
        }
        throw new Exception("Scroll failed " + name + scroll.Offset);
    }
    Update();
    Type(1,"bad");
    Click("Sign in");
    See("Incorrect");
    Type(1,"Coffee123");
    Click("Sign in");
    See("Current order");
    Click("Latte   ·   1300");
    Click("+");
    Click("Brownie   ·   850");
    See("3450 KZT");
    Click("−",true);
    See("2600 KZT");
    Click("Complete sale");
    See("Order #1 saved");
    Click("Orders");
    Click("View receipt");
    See("2 × 1300");
    Click("Back to orders");
    Click("Report");
    See("2600 KZT");
    Click("Menu");
    Click("New product");
    Type(0,"Test");
    Type(1,"-1");
    Click("Save");
    See("Enter 1");
    Type(1,"500");
    Click("Save");
    See("Test");
    Click("Edit",true);
    Type(0,"Chocolate brownie");
    Click("Save");
    See("Chocolate brownie");
    Click("Delete",true);
    Click("Confirm delete");
    Click("Categories");
    Click("New category");
    Type(0,"Extra");
    Click("Save");
    See("Extra");
    Click("Delete",true);
    Click("Confirm delete");
    Click("Delete");
    Click("Confirm delete");
    See("in use");
    Click("Cancel");
    Click("Sign out");
    See("Staff sign in");
    window.Close();
    Console.WriteLine($"{width}x{height} OK");
}

string file = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".db");
using (var shop = new Shop(file))
{
    Check(shop.Login("admin","Coffee123"),"login");
    var cart = new Cart();
    cart.Add(4,"Latte",1300);
    cart.Add(4,"Latte",1300);
    cart.Add(8,"Brownie",850);
    shop.Checkout(cart);
    shop.SaveProduct(4,"Latte",1400,1);
    shop.DeleteProduct(8);
    cart.Add(4,"Latte",1400);
    cart.Add(999,"Missing",1);
    try { shop.Checkout(cart); throw new Exception("expected rollback"); }
    catch (Microsoft.Data.Sqlite.SqliteException) { Check(cart.Items.Count == 2,"cart lost"); }
}
using (var shop = new Shop(file))
{
    shop.Login("admin","Coffee123");
    Check(shop.Orders().Rows.Count == 1 && (long)shop.Orders().Rows[0]["Total"] == 3450,"persistence");
    Check(shop.Receipt(1).Rows.Count == 2,"history");
}
Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
File.Delete(file);
Console.WriteLine("Reopen, historic prices, deletion and rollback OK");
