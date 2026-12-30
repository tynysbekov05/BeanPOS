namespace Bean;

public class CartItem
{
    public int Id;
    public string Name;
    public int Price;
    public int Quantity;
}

public class Cart
{
    public List<CartItem> Items = new();

    public void Add(int id, string name, int price)
    {
        foreach (CartItem item in Items)
        {
            if (item.Id == id)
            {
                item.Quantity++;
                return;
            }
        }
        Items.Add(new CartItem { Id = id, Name = name, Price = price, Quantity = 1 });
    }

    public void Minus(CartItem item)
    {
        item.Quantity--;
        if (item.Quantity == 0) Items.Remove(item);
    }

    public long Total()
    {
        long total = 0;
        foreach (CartItem item in Items)
            total += (long)item.Price * item.Quantity;
        return total;
    }
}
