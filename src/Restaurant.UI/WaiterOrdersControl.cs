using System.Collections.Generic;
using Restaurant.Core;
using Restaurant.Services;

namespace Restaurant.UI;

/// <summary>
/// Рабочее место официанта в стиле iiko: слева — список заказов, по центру — текущий
/// чек, справа — меню плитками-«карточками». Блюда добавляются кликом по карточке;
/// блюда из стоп-листа отображаются серыми и недоступны.
/// </summary>
public class WaiterOrdersControl : UserControl, IReloadable
{
    private static readonly Color[] Palette =
    {
        Color.FromArgb(198, 80, 80), Color.FromArgb(224, 150, 70),
        Color.FromArgb(70, 140, 200), Color.FromArgb(150, 110, 190),
        Color.FromArgb(90, 160, 110), Color.FromArgb(180, 120, 60),
    };

    private readonly OrderService _orders = new();
    private readonly MenuService _menu = new();
    private readonly ShiftService _shifts = new();

    private readonly DataGridView _orderGrid = Ui.Grid();
    private readonly DataGridView _itemGrid = Ui.Grid();
    private readonly TextBox _search = new() { Width = 300 };
    private readonly FlowLayoutPanel _cards = new()
    {
        Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.White, Padding = new Padding(6)
    };
    private readonly Label _totalLbl = new()
    {
        Dock = DockStyle.Right, AutoSize = false, Width = 240, TextAlign = ContentAlignment.MiddleRight,
        Font = new Font("Segoe UI", 12F, FontStyle.Bold), Padding = new Padding(0, 0, 12, 0)
    };

    private int? _currentOrderId;
    private List<Dish> _allDishes = new();

    public WaiterOrdersControl()
    {
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, Padding = new Padding(8) };
        var create = Ui.Btn("Новый заказ", 130);
        create.Click += (_, _) => CreateOrder();
        var refresh = Ui.Btn("Обновить", 110); refresh.BackColor = Color.Gray;
        refresh.Click += (_, _) => Reload();
        top.Controls.Add(create);
        top.Controls.Add(refresh);

        _orderGrid.SelectionChanged += (_, _) => LoadItems();

        // Центральная колонка — текущий чек с действиями снизу.
        var center = new Panel { Dock = DockStyle.Fill };
        var actionBar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 48, Padding = new Padding(4) };
        var place = Ui.Btn("Оформить", 130);
        place.Click += (_, _) => PlaceOrder();
        var cancel = Ui.Btn("Отменить заказ", 150); cancel.BackColor = Color.Gray;
        cancel.Click += (_, _) => CancelOrder();
        var del = Ui.Btn("Убрать блюдо", 140); del.BackColor = Color.Gray;
        del.Click += (_, _) => RemoveDish();
        actionBar.Controls.Add(place);
        actionBar.Controls.Add(cancel);
        actionBar.Controls.Add(del);
        var totalBar = new Panel { Dock = DockStyle.Bottom, Height = 40, BackColor = Color.FromArgb(245, 247, 250) };
        totalBar.Controls.Add(_totalLbl);
        center.Controls.Add(_itemGrid);
        center.Controls.Add(totalBar);
        center.Controls.Add(actionBar);

        // Правая колонка — меню плитками с поиском.
        var menuPanel = new Panel { Dock = DockStyle.Fill };
        var searchBar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40, Padding = new Padding(6) };
        _search.TextChanged += (_, _) => BuildCards();
        searchBar.Controls.Add(new Label { Text = "Поиск блюда:", AutoSize = true, Margin = new Padding(2, 8, 4, 0) });
        searchBar.Controls.Add(_search);
        menuPanel.Controls.Add(_cards);
        menuPanel.Controls.Add(searchBar);

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1 };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 280));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 560));
        root.Controls.Add(_orderGrid, 0, 0);
        root.Controls.Add(center, 1, 0);
        root.Controls.Add(menuPanel, 2, 0);

        Controls.Add(root);
        Controls.Add(top);
    }

    public void Reload()
    {
        try
        {
            int keep = _currentOrderId ?? -1;
            int cardsScroll = -_cards.AutoScrollPosition.Y;   // текущая прокрутка меню
            int waiterId = AppSession.Current!.Id;
            _orderGrid.DataSource = _orders.GetActiveForWaiter(waiterId)
                .Select(o => new
                {
                    o.Id,
                    Стол = o.TableNumber,
                    Статус = StatusNames.Order(o.Status),
                    Позиций = o.ItemsCount,
                    Сумма = o.OrderTotal
                }).ToList();

            // Восстановить выбранный заказ через CurrentCell (это двигает CurrentRow,
            // из которого берётся текущий заказ), иначе после перепривязки выбор
            // слетал бы на первую строку и блюда добавлялись бы не в тот заказ.
            foreach (DataGridViewRow row in _orderGrid.Rows)
                if (row.Cells["Id"].Value is int id && id == keep)
                { _orderGrid.CurrentCell = row.Cells["Id"]; break; }

            _allDishes = _menu.GetDishes(onlyActive: false);
            BuildCards();
            _cards.AutoScrollPosition = new Point(0, cardsScroll);
            LoadItems();
        }
        catch (Exception ex) { Ui.Error(ex.Message); }
    }

    /// <summary>Строит сетку карточек блюд с учётом поиска и стоп-листа.</summary>
    private void BuildCards()
    {
        _cards.SuspendLayout();
        _cards.Controls.Clear();
        string q = _search.Text.Trim();
        var list = string.IsNullOrEmpty(q)
            ? _allDishes
            : _allDishes.Where(d => d.Name.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();

        foreach (var dish in list)
        {
            bool available = dish.IsActive && dish.Quantity > 0;
            var card = new Button
            {
                Width = 168, Height = 62, Margin = new Padding(5),
                FlatStyle = FlatStyle.Flat, ForeColor = Color.White,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter, Cursor = Cursors.Hand,
                Tag = dish
            };
            card.FlatAppearance.BorderSize = 0;
            if (available)
            {
                card.BackColor = Palette[(dish.CategoryId - 1) % Palette.Length];
                card.Text = $"{dish.Name}\n{dish.BasePrice:N0} ₽";
            }
            else
            {
                card.BackColor = Color.FromArgb(205, 208, 212);
                card.ForeColor = Color.FromArgb(90, 90, 90);
                card.Text = $"{dish.Name}\n{(dish.IsActive ? "нет на складе" : "СТОП")}";
                card.Enabled = false;
            }
            card.Click += (_, _) => AddDishCard(dish);
            _cards.Controls.Add(card);
        }
        _cards.ResumeLayout();
    }

    private void LoadItems()
    {
        if (_orderGrid.CurrentRow?.Cells["Id"].Value is int id)
        {
            _currentOrderId = id;
            var items = _orders.GetItems(id);
            _itemGrid.DataSource = items.Select(i => new
            {
                i.DishName,
                i.Quantity,
                Цена = i.UnitPrice,
                Скидка = i.DiscountPercent,
                Сумма = i.LineTotal
            }).ToList();
            if (_itemGrid.Columns["DishName"] != null) _itemGrid.Columns["DishName"]!.HeaderText = "Блюдо";
            if (_itemGrid.Columns["Quantity"] != null) _itemGrid.Columns["Quantity"]!.HeaderText = "Порций";
            _totalLbl.Text = $"Итого: {items.Sum(i => i.LineTotal):N2} ₽";
        }
        else
        {
            _currentOrderId = null;
            _itemGrid.DataSource = null;
            _totalLbl.Text = "";
        }
    }

    private void AddDishCard(Dish dish)
    {
        if (_currentOrderId is null) { Ui.Error("Сначала создайте или выберите заказ."); return; }
        if (!dish.IsActive) { Ui.Error($"Блюдо «{dish.Name}» в стоп-листе."); return; }
        var r = _orders.AddItem(_currentOrderId.Value, dish.Id, 1);
        if (!r.Success) Ui.Error(r.Message);
        Reload();
    }

    private void CreateOrder()
    {
        // Заказ можно создать только на стол, закреплённый за официантом в его смене.
        var myTables = _shifts.GetAssignedTables(AppSession.Current!.Id, DateTime.Today);
        if (myTables.Count == 0)
        {
            Ui.Error("Нет закреплённых за вами столов. Откройте смену (столы назначает администратор).");
            return;
        }
        using var dlg = new PickTableForm(myTables);
        if (dlg.ShowDialog() != DialogResult.OK || dlg.SelectedTable is null) return;
        int id = _orders.Create(dlg.SelectedTable.Id);
        _currentOrderId = id;
        Ui.Info($"Создан заказ №{id} к столу №{dlg.SelectedTable.Number}.");
        Reload();
    }

    private void RemoveDish()
    {
        if (_currentOrderId is null) { Ui.Error("Выберите заказ."); return; }
        if (_itemGrid.CurrentRow?.Cells["DishName"].Value is not string dishName) { Ui.Error("Выберите позицию."); return; }
        var dish = _allDishes.FirstOrDefault(d => d.Name == dishName);
        if (dish is null) return;
        Ui.Show(_orders.RemoveItem(_currentOrderId.Value, dish.Id));
        Reload();
    }

    private void PlaceOrder()
    {
        if (_currentOrderId is null) { Ui.Error("Выберите заказ."); return; }
        Ui.Show(_orders.Place(_currentOrderId.Value));
        Reload();
    }

    private void CancelOrder()
    {
        if (_currentOrderId is null) { Ui.Error("Выберите заказ."); return; }
        if (!Ui.Confirm($"Отменить заказ №{_currentOrderId}?")) return;
        Ui.Show(_orders.Cancel(_currentOrderId.Value));
        Reload();
    }
}

/// <summary>Диалог выбора стола для нового заказа.</summary>
public class PickTableForm : Form
{
    public RestaurantTable? SelectedTable { get; private set; }

    public PickTableForm(List<RestaurantTable> tables)
    {
        Text = "Выбор стола";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        ClientSize = new Size(300, 360);
        MaximizeBox = false; MinimizeBox = false;

        var list = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false };
        foreach (var t in tables) list.Items.Add(t);
        list.DisplayMember = nameof(RestaurantTable.Number);
        list.Format += (_, e) =>
        {
            if (e.ListItem is RestaurantTable t) e.Value = $"Стол №{t.Number} ({t.Seats} мест)";
        };

        var ok = Ui.Btn("Выбрать", 280);
        ok.Dock = DockStyle.Bottom;
        ok.Click += (_, _) =>
        {
            SelectedTable = list.SelectedItem as RestaurantTable;
            if (SelectedTable is null) { Ui.Error("Выберите стол."); return; }
            DialogResult = DialogResult.OK; Close();
        };

        Controls.Add(list);
        Controls.Add(ok);
    }
}
