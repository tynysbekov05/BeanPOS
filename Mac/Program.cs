using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using System.Data;
using Bean;

public class CoffeeApp : Application
{
    [STAThread]
    public static void Main(string[] args) =>
        AppBuilder.Configure<CoffeeApp>().UseAvaloniaNative().UseSkia().StartWithClassicDesktopLifetime(args);
    public override void Initialize()
    {
        RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Light;
        Styles.Add(new FluentTheme());
    }
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var shop = new Shop();
            desktop.MainWindow = new MacPages(shop).Window;
            desktop.Exit += (_, _) => shop.Dispose();
        }
        base.OnFrameworkInitializationCompleted();
    }
}

public class MacPages : Pages
{
    private readonly StackPanel content = new() { Spacing = 11, Margin = new Thickness(22,26), MaxWidth = 960 };
    private readonly ScrollViewer scroll = new() { HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
    private readonly TextBlock error = new() { Foreground = Brushes.Firebrick, TextWrapping = TextWrapping.Wrap };
    private WrapPanel row;
    private static readonly IBrush Green = Brush.Parse("#135849");
    private static readonly IBrush Ink = Brush.Parse("#28211D");
    public Window Window { get; } = new() { Title = "Bean  •  Coffee Shop", Width = 970, Height = 740,
        Background = Brush.Parse("#FAF6EF"), WindowStartupLocation = WindowStartupLocation.CenterScreen };

    public MacPages(Shop shop) : base(shop)
    {
        scroll.Content = content;
        Window.Content = scroll;
        Login();
    }

    protected override void Clear()
    {
        content.Children.Clear();
        scroll.ScrollToHome();
        error.Text = "";
        content.Children.Add(error);
    }

    protected override void Message(string value)
    {
        error.Text = value;
        scroll.ScrollToHome();
    }

    protected override void Text(string value, int size = 16)
    {
        content.Children.Add(new TextBlock { Text = value, FontSize = size, TextWrapping = TextWrapping.Wrap,
            FontWeight = size == 16 ? FontWeight.Normal : FontWeight.SemiBold,
            Foreground = size == 14 ? Green : Ink, Margin = new Thickness(0,size >= 18 ? 6 : 0,0,0) });
    }

    protected override void Row()
    {
        row = new WrapPanel();
        content.Children.Add(row);
    }

    protected override void Button(string label, Action click, bool primary = false)
    {
        var button = new Button { Content = new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap },
            Tag = label, Background = primary ? Green : Brushes.White, Foreground = primary ? Brushes.White : Ink,
            Padding = new Thickness(15,10), CornerRadius = new CornerRadius(9), MaxWidth = 270,
            MinHeight = 44, FontSize = 16, Margin = new Thickness(0,0,7,6) };
        button.Click += (_, _) => {
            try { click(); }
            catch (Exception e) { Message(Shop.Error(e)); }
        };
        row.Children.Add(button);
    }

    protected override Func<string> Field(string label, string value, bool secret)
    {
        Text(label);
        var box = new TextBox { Text = value, PasswordChar = secret ? '●' : '\0', MaxWidth = 350,
            HorizontalAlignment = HorizontalAlignment.Stretch, MinHeight = 42, FontSize = 17 };
        var holder = new Grid { MaxWidth = 350, HorizontalAlignment = HorizontalAlignment.Left };
        box.Width = 280;
        holder.Children.Add(box);
        content.Children.Add(holder);
        if (secret) Dispatcher.UIThread.Post(() => box.Focus());
        return () => box.Text ?? "";
    }

    protected override Func<int> Choice(string[] names, int selected)
    {
        var list = new ComboBox { ItemsSource = names, SelectedIndex = selected, Width = 280 };
        content.Children.Add(list);
        return () => list.SelectedIndex;
    }

    protected override void Table(DataTable data)
    {
        foreach (DataRow line in data.Rows)
            Text($"{line["Name"]}    ·    {line["Sold"]} sold    ·    {line["Revenue"]} KZT");
    }
}
