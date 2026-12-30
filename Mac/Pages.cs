using System.Data;
namespace Bean;

// Mac demo pages use the same Shop and Cart classes as Form1.
public abstract class Pages
{
    private readonly Shop shop;
    private readonly Cart cart = new();
    protected Pages(Shop database) { shop = database; }

    protected abstract void Clear();
    protected abstract void Text(string value, int size = 16);
    protected abstract void Row();
    protected abstract void Button(string label, Action click, bool primary = false);
    protected abstract Func<string> Field(string label, string value = "", bool secret = false);
    protected abstract Func<int> Choice(string[] names, int selected);
    protected abstract void Message(string value);
    protected abstract void Table(DataTable data);

    private void Header(string title)
    {
        Clear();
        Text("BEAN  /  COFFEE SHOP", 14);
        Row();
        Button("Register", () => Register(), title == "Register");
        Button("Menu", () => Catalog(true), title == "Menu");
        Button("Categories", () => Catalog(false), title == "Categories");
        Button("Orders", Orders, title == "Orders");
        Button("Report", Report, title == "Report");
        Button("Sign out", () => {
            if (cart.Items.Count > 0) throw new Exception("Finish or clear the order first.");
            shop.Logout();
            Login();
        });
        Text(title, 29);
    }

    public void Login()
    {
        Clear();
        Text("BEAN  /  COFFEE SHOP", 14);
        Text("Staff sign in", 30);
        var username = Field("Username", "admin");
        var password = Field("Password", "", true);
        Row();
        Button("Sign in", () => {
            if (!shop.Login(username(), password())) throw new Exception("Incorrect username or password.");
            Register();
        }, true);
    }

    private void Register(string notice = "")
    {
        Header("Register");
        if (notice != "") Text(notice, 18);
        Text($"Current order     ·     {cart.Total()} KZT", 21);
        foreach (var item in cart.Items)
        {
            Text($"{item.Name}    {item.Quantity} × {item.Price}   =   {(long)item.Price * item.Quantity} KZT");
            Row();
            Button("−", () => { cart.Minus(item); Register(); });
            Button("+", () => { cart.Add(item.Id, item.Name, item.Price); Register(); });
        }
        if (cart.Items.Count > 0)
        {
            Row();
            Button("Complete sale", () => {
                long total = cart.Total();
                long id = shop.Checkout(cart);
                Register($"Order #{id} saved    ·    {total} KZT");
            }, true);
            Button("Clear cart", () => { cart.Items.Clear(); Register(); });
        }
        else Text("Select a product to start an order.");
        string previous = "";
        foreach (DataRow product in shop.Products().Rows)
        {
            string category = product["Category"].ToString();
            if (category != previous)
            {
                Text(category, 20);
                Row();
                previous = category;
            }
            int id = Convert.ToInt32(product["Id"]);
            string name = product["Name"].ToString();
            int price = Convert.ToInt32(product["Price"]);
            Button($"{name}   ·   {price}", () => { cart.Add(id, name, price); Register(); });
        }
    }

    private void Catalog(bool products)
    {
        Header(products ? "Menu" : "Categories");
        if (cart.Items.Count > 0)
        {
            Text("Complete or clear the current order before editing the menu.");
            return;
        }
        Row();
        Button(products ? "New product" : "New category", () => Edit(products, null), true);
        DataTable data = products ? shop.Products() : shop.Categories();
        foreach (DataRow entry in data.Rows)
        {
            string name = entry["Name"].ToString();
            if (products) name += $"    ·    {entry["Category"]}    ·    {entry["Price"]} KZT";
            Text(name, 18);
            Row();
            Button("Edit", () => Edit(products, entry));
            Button("Delete", () => {
                Header("Delete " + entry["Name"] + "?");
                Row();
                Button("Cancel", () => Catalog(products));
                Button("Confirm delete", () => {
                    int id = Convert.ToInt32(entry["Id"]);
                    if (products) shop.DeleteProduct(id);
                    else shop.DeleteCategory(id);
                    Catalog(products);
                }, true);
            });
        }
    }

    private void Edit(bool product, DataRow entry)
    {
        int id = entry == null ? 0 : Convert.ToInt32(entry["Id"]);
        Header((id == 0 ? "New " : "Edit ") + (product ? "product" : "category"));
        var name = Field("Name", entry?["Name"].ToString() ?? "");
        if (product)
        {
            DataRow[] categories = shop.Categories().Select();
            if (categories.Length == 0) { Text("Create a category first."); return; }
            var price = Field("Price in KZT", entry?["Price"].ToString() ?? "");
            Text("Category");
            int selected = Array.FindIndex(categories, c => c["Id"].Equals(entry?["CategoryId"]));
            var index = Choice(categories.Select(c => c["Name"].ToString()).ToArray(), Math.Max(0, selected));
            Row();
            Button("Save", () => {
                if (!int.TryParse(price(), out int amount)) throw new Exception("Enter a whole number.");
                shop.SaveProduct(id, name(), amount, Convert.ToInt32(categories[index()]["Id"]));
                Catalog(true);
            }, true);
        }
        else
        {
            Row();
            Button("Save", () => { shop.SaveCategory(id, name()); Catalog(false); }, true);
        }
        Button("Cancel", () => Catalog(product));
    }

    private void Orders()
    {
        Header("Orders");
        var orders = shop.Orders();
        if (orders.Rows.Count == 0) Text("No sales yet.");
        foreach (DataRow order in orders.Rows)
        {
            long id = (long)order["Id"];
            Text($"#{id}    ·    {order["Created"]}    ·    {order["Username"]}    ·    {order["Total"]} KZT");
            Row();
            Button("View receipt", () => {
                Header($"Receipt #{id}");
                foreach (DataRow line in shop.Receipt(id).Rows)
                    Text($"{line["Name"]}    ·    {line["Quantity"]} × {line["Price"]} KZT");
                Text($"Total    {order["Total"]} KZT", 22);
                Row();
                Button("Back to orders", Orders);
            });
        }
    }

    private void Report()
    {
        Header("Report");
        var data = shop.Report();
        long revenue = 0;
        foreach (DataRow row in data.Rows) revenue += (long)row["Revenue"];
        Text($"All sales    ·    {revenue} KZT", 22);
        if (data.Rows.Count == 0) Text("No sales yet.");
        else Table(data);
    }
}
