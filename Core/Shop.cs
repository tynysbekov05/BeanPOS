using Microsoft.Data.Sqlite;
using System.Data;
using System.Security.Cryptography;

namespace Bean;

public class Shop : IDisposable
{
    private readonly SqliteConnection db;
    private int userId;
    public bool SignedIn => userId != 0;

    public Shop(string file = null)
    {
        if (file == null)
        {
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BeanPOS");
            Directory.CreateDirectory(folder);
            file = Path.Combine(folder, "bean.db");
        }
        db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = file, ForeignKeys = true }.ToString());
        db.Open();
        Initialize();
    }

    private SqliteCommand Command(string sql, params object[] values)
    {
        var cmd = db.CreateCommand();
        cmd.CommandText = sql;
        for (int i = 0; i < values.Length; i++)
            cmd.Parameters.AddWithValue("@p" + i, values[i]);
        return cmd;
    }

    private int Execute(string sql, params object[] values)
    {
        using var cmd = Command(sql, values);
        return cmd.ExecuteNonQuery();
    }

    private DataTable Query(string sql, params object[] values)
    {
        using var cmd = Command(sql, values);
        using var reader = cmd.ExecuteReader();
        var result = new DataTable();
        result.Load(reader);
        return result;
    }

    private void Initialize()
    {
        Execute("""
            CREATE TABLE IF NOT EXISTS Users(
              Id INTEGER PRIMARY KEY, Username TEXT UNIQUE, Salt BLOB, Hash BLOB);
            CREATE TABLE IF NOT EXISTS Categories(
              Id INTEGER PRIMARY KEY AUTOINCREMENT, Name TEXT UNIQUE COLLATE NOCASE);
            CREATE TABLE IF NOT EXISTS Products(
              Id INTEGER PRIMARY KEY AUTOINCREMENT, Name TEXT UNIQUE COLLATE NOCASE,
              Price INTEGER NOT NULL CHECK(Price>0), CategoryId INTEGER NOT NULL REFERENCES Categories(Id));
            CREATE TABLE IF NOT EXISTS Orders(
              Id INTEGER PRIMARY KEY, Created TEXT NOT NULL, UserId INTEGER NOT NULL REFERENCES Users(Id));
            CREATE TABLE IF NOT EXISTS OrderItems(
              Id INTEGER PRIMARY KEY, OrderId INTEGER NOT NULL REFERENCES Orders(Id),
              ProductId INTEGER REFERENCES Products(Id) ON DELETE SET NULL,
              Name TEXT NOT NULL, Price INTEGER NOT NULL, Quantity INTEGER NOT NULL CHECK(Quantity>0));
            """);
        if (Query("SELECT Id FROM Users").Rows.Count > 0) return;

        Execute("BEGIN");
        try
        {
            var salt = RandomNumberGenerator.GetBytes(16);
            Execute("INSERT INTO Users VALUES(1,'admin',@p0,@p1)", salt, Hash("Coffee123", salt));
            Execute("""
                INSERT INTO Categories(Name) VALUES('Coffee'),('Tea'),('Bakery');
                INSERT INTO Products(Name,Price,CategoryId) VALUES
                ('Espresso',700,1),('Americano',900,1),('Cappuccino',1200,1),('Latte',1300,1),
                ('Matcha',1500,2),('Earl Grey',800,2),('Croissant',950,3),('Brownie',850,3);
                """);
            Execute("COMMIT");
        }
        catch { Execute("ROLLBACK"); throw; }
    }

    private static byte[] Hash(string password, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(password, salt, 600000, HashAlgorithmName.SHA256, 32);

    public bool Login(string username, string password)
    {
        Logout();
        var rows = Query("SELECT * FROM Users WHERE Username=@p0", username.Trim()).Rows;
        if (rows.Count == 0) return false;
        var user = rows[0];
        if (!CryptographicOperations.FixedTimeEquals(Hash(password, (byte[])user["Salt"]), (byte[])user["Hash"]))
            return false;
        userId = Convert.ToInt32(user["Id"]);
        return true;
    }

    public void Logout() => userId = 0;
    private void RequireLogin()
    {
        if (!SignedIn) throw new InvalidOperationException("Please sign in.");
    }

    public DataTable Categories()
    {
        RequireLogin();
        return Query("SELECT * FROM Categories ORDER BY Id");
    }

    public DataTable Products()
    {
        RequireLogin();
        return Query("""
            SELECT p.Id,p.Name,p.Price,p.CategoryId,c.Name AS Category
            FROM Products p JOIN Categories c ON p.CategoryId=c.Id ORDER BY c.Id,p.Id
            """);
    }

    private string ValidateName(string name)
    {
        name = name.Trim();
        if (name.Length < 1 || name.Length > 32 || name.Any(char.IsControl))
            throw new ArgumentException("Use a name with 1 to 32 characters.");
        return name;
    }

    public void SaveCategory(int id, string name)
    {
        RequireLogin();
        name = ValidateName(name);
        if (id == 0) Execute("INSERT INTO Categories(Name) VALUES(@p0)", name);
        else Execute("UPDATE Categories SET Name=@p0 WHERE Id=@p1", name, id);
    }

    public void SaveProduct(int id, string name, int price, int category)
    {
        RequireLogin();
        name = ValidateName(name);
        if (price < 1 || price > 1000000) throw new ArgumentException("Enter 1 to 1,000,000 KZT.");
        if (id == 0)
            Execute("INSERT INTO Products(Name,Price,CategoryId) VALUES(@p0,@p1,@p2)", name, price, category);
        else
            Execute("UPDATE Products SET Name=@p0, Price=@p1, CategoryId=@p2 WHERE Id=@p3", name, price, category, id);
    }

    public void DeleteProduct(int id)
    {
        RequireLogin();
        Execute("DELETE FROM Products WHERE Id=@p0", id);
    }

    public void DeleteCategory(int id)
    {
        RequireLogin();
        Execute("DELETE FROM Categories WHERE Id=@p0", id);
    }

    public long Checkout(Cart cart)
    {
        RequireLogin();
        if (cart.Items.Count == 0) throw new ArgumentException("Add a product first.");
        // Save the order and all its lines together.
        using var transaction = db.BeginTransaction();
        try
        {
            using var order = db.CreateCommand();
            order.Transaction = transaction;
            order.CommandText = "INSERT INTO Orders(Created,UserId) VALUES(datetime('now','localtime'),@user)";
            order.Parameters.AddWithValue("@user", userId);
            order.ExecuteNonQuery();

            // Week 11: read the new order ID before inserting its lines.
            order.CommandText = "SELECT last_insert_rowid()";
            long orderId = (long)order.ExecuteScalar();

            foreach (CartItem item in cart.Items)
            {
                using var line = db.CreateCommand();
                line.Transaction = transaction;
                line.CommandText = """
                    INSERT INTO OrderItems(OrderId,ProductId,Name,Price,Quantity)
                    VALUES(@order,@product,@name,@price,@quantity)
                    """;
                line.Parameters.AddWithValue("@order", orderId);
                line.Parameters.AddWithValue("@product", item.Id);
                line.Parameters.AddWithValue("@name", item.Name);
                line.Parameters.AddWithValue("@price", item.Price);
                line.Parameters.AddWithValue("@quantity", item.Quantity);
                line.ExecuteNonQuery();
            }
            transaction.Commit();
            cart.Items.Clear();
            return orderId;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public DataTable Orders()
    {
        RequireLogin();
        return Query("""
            SELECT o.Id,o.Created,u.Username,SUM(i.Price*i.Quantity) AS Total
            FROM Orders o JOIN Users u ON o.UserId=u.Id JOIN OrderItems i ON o.Id=i.OrderId
            GROUP BY o.Id ORDER BY o.Id DESC
            """);
    }

    public DataTable Receipt(long orderId)
    {
        RequireLogin();
        return Query("SELECT * FROM OrderItems WHERE OrderId=@p0", orderId);
    }

    public DataTable Report()
    {
        RequireLogin();
        return Query("""
            SELECT Name,SUM(Quantity) AS Sold,SUM(Price*Quantity) AS Revenue
            FROM OrderItems GROUP BY Name ORDER BY Revenue DESC
            """);
    }

    public static string Error(Exception e) => e switch {
        SqliteException { SqliteExtendedErrorCode: 787 } => "This record is in use. Move its products first.",
        SqliteException { SqliteExtendedErrorCode: 2067 } => "That name is already in use.",
        SqliteException => "Database error. Close other copies and try again.",
        _ => e.Message
    };
    public void Dispose() => db.Dispose();
}
