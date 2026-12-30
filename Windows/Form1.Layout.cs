using System.Data;
using Bean;

partial class Form1
{
    private FlowLayoutPanel content = new() { FlowDirection = FlowDirection.TopDown, WrapContents = false,
        AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(18) };
    private FlowLayoutPanel row;
    private Color green = Color.FromArgb(19,88,73);

    private void InitializeComponent()
    {
        Text = "Bean  •  Coffee Shop";
        Width = 990;
        Height = 740;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FloralWhite;
        AutoScroll = true;
        Controls.Add(content);
        Resize += (sender, e) => ResizeRows();
    }

    private int Available => Math.Max(240, this.ClientSize.Width - 68);
    private void ResizeRows()
    {
        foreach (Control control in content.Controls)
            control.MaximumSize = new Size(Available, 0);
    }

    private void Clear()
    {
        this.AcceptButton = null;
        this.AutoScrollPosition = Point.Empty;
        while (content.Controls.Count > 0) content.Controls[0].Dispose();
    }

    private void AddLabel(string value, int size = 16)
    {
        content.Controls.Add(new Label { Text = value, AutoSize = true, UseMnemonic = false,
            MaximumSize = new Size(Available,0), ForeColor = size == 14 ? green : Color.FromArgb(40,33,29),
            Font = new Font("Segoe UI",size, size == 16 ? FontStyle.Regular : FontStyle.Bold,GraphicsUnit.Pixel),
            Margin = new Padding(4,10,4,6) });
    }

    private void Row()
    {
        row = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MaximumSize = new Size(Available,0), WrapContents = true };
        content.Controls.Add(row);
    }

    private void AddButton(string label, EventHandler click, bool primary = false)
    {
        var button = new Button { Text = label, AutoSize = true, UseMnemonic = false, FlatStyle = FlatStyle.Flat,
            Padding = new Padding(9,6,9,6), Font = new Font("Segoe UI",11),
            BackColor = primary ? green : Color.White, ForeColor = primary ? Color.White : Color.Black,
            MaximumSize = new Size(270,0) };
        button.FlatAppearance.BorderColor = Color.Gainsboro;
        button.Click += (sender, e) => {
            try { click(sender, e); }
            catch (Exception ex) { Message(Shop.Error(ex)); }
        };
        row.Controls.Add(button);
        if (label == "Sign in") this.AcceptButton = button;
    }

    private TextBox Field(string label, string value, bool secret)
    {
        AddLabel(label);
        var box = new TextBox { Text = value, Width = 265, Font = new Font("Segoe UI",13), UseSystemPasswordChar = secret };
        content.Controls.Add(box);
        if (secret) this.ActiveControl = box;
        return box;
    }

    private ComboBox Choice(string[] names, int selected)
    {
        var list = new ComboBox { DataSource = names, DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 265, Font = new Font("Segoe UI",12) };
        content.Controls.Add(list);
        list.SelectedIndex = selected;
        return list;
    }

    private void Message(string value) => MessageBox.Show(this, value, "Bean");
    private void Table(DataTable data)
    {
        var grid = new DataGridView { ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
            RowHeadersVisible = false, Width = Math.Min(750,Available), Height = 38 + 26 * data.Rows.Count,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, DataSource = data, ScrollBars = ScrollBars.None };
        content.Controls.Add(grid);
        grid.AutoResizeRows();
        grid.Height = grid.ColumnHeadersHeight + grid.Rows.GetRowsHeight(DataGridViewElementStates.Visible) + 4;
    }
}
