using Restaurant.Core;
using Restaurant.Services;

namespace Restaurant.UI;

/// <summary>
/// Стоп-лист: перечень блюд с возможностью временно сделать блюдо недоступным
/// (в стоп-листе) или вернуть его в меню. Блюда из стоп-листа нельзя добавить в заказ.
/// </summary>
public class StopListControl : UserControl, IReloadable
{
    private readonly MenuService _menu = new();
    private readonly DataGridView _grid = Ui.Grid();

    public StopListControl()
    {
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, Padding = new Padding(8) };
        var stop = Ui.Btn("В стоп-лист", 150);
        stop.Click += (_, _) => SetAvailable(false);
        var back = Ui.Btn("Вернуть в меню", 160); back.BackColor = Color.Gray;
        back.Click += (_, _) => SetAvailable(true);
        var refresh = Ui.Btn("Обновить", 110); refresh.BackColor = Color.Gray;
        refresh.Click += (_, _) => Reload();
        top.Controls.Add(stop);
        top.Controls.Add(back);
        top.Controls.Add(refresh);

        _grid.DataBindingComplete += (_, _) =>
        {
            foreach (DataGridViewRow row in _grid.Rows)
                if (row.Cells["Статус"].Value as string == "СТОП")
                    row.DefaultCellStyle.BackColor = Color.FromArgb(250, 224, 224);
        };

        Controls.Add(_grid);
        Controls.Add(top);
    }

    public void Reload()
    {
        try
        {
            _grid.DataSource = _menu.GetDishes(onlyActive: false)
                .Select(d => new
                {
                    d.Id,
                    Блюдо = d.Name,
                    Категория = d.CategoryName,
                    Остаток = d.Quantity,
                    Статус = d.IsActive ? "Доступно" : "СТОП"
                }).ToList();
            if (_grid.Columns["Id"] != null) _grid.Columns["Id"]!.Visible = false;
        }
        catch (Exception ex) { Ui.Error(ex.Message); }
    }

    private void SetAvailable(bool available)
    {
        if (_grid.CurrentRow?.Cells["Id"].Value is not int dishId) { Ui.Error("Выберите блюдо."); return; }
        Ui.Show(_menu.SetAvailable(dishId, available));
        Reload();
    }
}
