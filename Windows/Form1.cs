using System.Data;
using Bean;

public partial class Form1 : Form
{
    private Shop shop;
    private Cart cart = new Cart();
    private TextBox txtUsername, txtPassword, txtName, txtPrice;
    private ComboBox cmbCategory;
    private DataTable categories;
    private int editId;

    public Form1(Shop database)
    {
        InitializeComponent();
        shop = database;
        ShowLogin();
    }

    private void ShowLogin()
    {
        Clear();
        AddLabel("BEAN  /  COFFEE SHOP", 14);
        AddLabel("Staff sign in", 30);
        txtUsername = Field("Username", "admin", false);
        txtPassword = Field("Password", "", true);
        Row();
        AddButton("Sign in", btnLogin_Click, true);
    }

    private void btnLogin_Click(object sender, EventArgs e)
    {
        if (shop.Login(txtUsername.Text, txtPassword.Text))
            ShowRegister();
        else
            MessageBox.Show("Incorrect username or password.");
    }

    private void Header(string title)
    {
        Clear();
        AddLabel("BEAN  /  COFFEE SHOP", 14);
        Row();
        AddButton("Register", (s,e) => ShowRegister(), title == "Register");
        AddButton("Menu", (s,e) => ShowCatalog(true), title == "Menu");
        AddButton("Categories", (s,e) => ShowCatalog(false), title == "Categories");
        AddButton("Orders", btnOrders_Click, title == "Orders");
        AddButton("Report", btnReport_Click, title == "Report");
        AddButton("Sign out", btnLogout_Click);
        AddLabel(title, 29);
    }

    private void btnLogout_Click(object sender, EventArgs e)
    {
        if (cart.Items.Count > 0)
        {
            MessageBox.Show("Finish or clear the order first.");
            return;
        }
        shop.Logout();
        ShowLogin();
    }

    private void ShowRegister(string notice = "")
    {
        Header("Register");
        if (notice != "") AddLabel(notice, 18);
        AddLabel("Current order     ·     " + cart.Total() + " KZT", 21);
        foreach (CartItem item in cart.Items)
        {
            AddLabel($"{item.Name}    {item.Quantity} × {item.Price}   =   {(long)item.Price * item.Quantity} KZT");
            Row();
            AddButton("−", (s,e) => { cart.Minus(item); ShowRegister(); });
            AddButton("+", (s,e) => { cart.Add(item.Id, item.Name, item.Price); ShowRegister(); });
        }
        if (cart.Items.Count > 0)
        {
            Row();
            AddButton("Complete sale", btnCheckout_Click, true);
            AddButton("Clear cart", (s,e) => { cart.Items.Clear(); ShowRegister(); });
        }
        else AddLabel("Select a product to start an order.");

        string previous = "";
        foreach (DataRow product in shop.Products().Rows)
        {
            string category = product["Category"].ToString();
            if (category != previous)
            {
                AddLabel(category, 20);
                Row();
                previous = category;
            }
            string name = product["Name"].ToString();
            int price = Convert.ToInt32(product["Price"]);
            int id = Convert.ToInt32(product["Id"]);
            AddButton(name + "   ·   " + price, (s,e) => {
                cart.Add(id, name, price);
                ShowRegister();
            });
        }
    }

    private void btnCheckout_Click(object sender, EventArgs e)
    {
        long total = cart.Total();
        long id = shop.Checkout(cart);
        ShowRegister($"Order #{id} saved    ·    {total} KZT");
    }

    private void ShowCatalog(bool products)
    {
        Header(products ? "Menu" : "Categories");
        if (cart.Items.Count > 0)
        {
            AddLabel("Complete or clear the current order before editing the menu.");
            return;
        }
        Row();
        AddButton(products ? "New product" : "New category", (s,e) => EditEntry(products, null), true);
        DataTable data = products ? shop.Products() : shop.Categories();
        foreach (DataRow entry in data.Rows)
        {
            string name = entry["Name"].ToString();
            if (products) name += $"    ·    {entry["Category"]}    ·    {entry["Price"]} KZT";
            AddLabel(name, 18);
            Row();
            AddButton("Edit", (s,e) => EditEntry(products, entry));
            AddButton("Delete", (s,e) => ConfirmDelete(products, entry));
        }
    }

    private void ConfirmDelete(bool products, DataRow entry)
    {
        Header("Delete " + entry["Name"] + "?");
        Row();
        AddButton("Cancel", (s,e) => ShowCatalog(products));
        AddButton("Confirm delete", (s,e) => {
            int id = Convert.ToInt32(entry["Id"]);
            if (products) shop.DeleteProduct(id);
            else shop.DeleteCategory(id);
            ShowCatalog(products);
        }, true);
    }

    private void EditEntry(bool product, DataRow entry)
    {
        editId = 0;
        string name = "";
        if (entry != null)
        {
            editId = Convert.ToInt32(entry["Id"]);
            name = entry["Name"].ToString();
        }
        Header((editId == 0 ? "New " : "Edit ") + (product ? "product" : "category"));
        txtName = Field("Name", name, false);
        if (product)
        {
            categories = shop.Categories();
            if (categories.Rows.Count == 0) { AddLabel("Create a category first."); return; }
            string price = entry == null ? "" : entry["Price"].ToString();
            txtPrice = Field("Price in KZT", price, false);
            AddLabel("Category");
            string[] names = new string[categories.Rows.Count];
            int selected = 0;
            for (int i = 0; i < names.Length; i++)
            {
                names[i] = categories.Rows[i]["Name"].ToString();
                if (entry != null && categories.Rows[i]["Id"].Equals(entry["CategoryId"])) selected = i;
            }
            cmbCategory = Choice(names, selected);
            Row();
            AddButton("Save", btnSaveProduct_Click, true);
        }
        else
        {
            Row();
            AddButton("Save", btnSaveCategory_Click, true);
        }
        AddButton("Cancel", (s,e) => ShowCatalog(product));
    }

    private void btnSaveProduct_Click(object sender, EventArgs e)
    {
        int price;
        if (!int.TryParse(txtPrice.Text, out price))
        {
            MessageBox.Show("Enter a whole number.");
            return;
        }
        int index = cmbCategory.SelectedIndex;
        int categoryId = Convert.ToInt32(categories.Rows[index]["Id"]);
        shop.SaveProduct(editId, txtName.Text, price, categoryId);
        ShowCatalog(true);
    }

    private void btnSaveCategory_Click(object sender, EventArgs e)
    {
        shop.SaveCategory(editId, txtName.Text);
        ShowCatalog(false);
    }

    private void btnOrders_Click(object sender, EventArgs e)
    {
        Header("Orders");
        DataTable orders = shop.Orders();
        if (orders.Rows.Count == 0) AddLabel("No sales yet.");
        foreach (DataRow order in orders.Rows)
        {
            long id = (long)order["Id"];
            AddLabel($"#{id}    ·    {order["Created"]}    ·    {order["Username"]}    ·    {order["Total"]} KZT");
            Row();
            AddButton("View receipt", (s,e) => {
                Header("Receipt #" + id);
                foreach (DataRow line in shop.Receipt(id).Rows)
                    AddLabel($"{line["Name"]}    ·    {line["Quantity"]} × {line["Price"]} KZT");
                AddLabel("Total    " + order["Total"] + " KZT", 22);
                Row();
                AddButton("Back to orders", btnOrders_Click);
            });
        }
    }

    private void btnReport_Click(object sender, EventArgs e)
    {
        Header("Report");
        DataTable data = shop.Report();
        long revenue = 0;
        foreach (DataRow row in data.Rows) revenue += (long)row["Revenue"];
        AddLabel("All sales    ·    " + revenue + " KZT", 22);
        if (data.Rows.Count == 0) AddLabel("No sales yet.");
        else Table(data);
    }
}
