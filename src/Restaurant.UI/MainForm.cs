using System.Collections.Generic;
using Restaurant.Core;
using Restaurant.Services;

namespace Restaurant.UI;

/// <summary>
/// Главное окно в стиле iiko: слева — тёмная панель навигации с разделами,
/// сверху — строка с названием раздела и пользователем, справа — рабочая область.
/// Состав разделов формируется по роли текущего пользователя (разграничение прав).
/// </summary>
public class MainForm : Form
{
    private static readonly Color SideBg = Color.FromArgb(26, 36, 52);
    private static readonly Color SideHover = Color.FromArgb(40, 54, 78);

    private readonly Panel _content = new() { Dock = DockStyle.Fill, BackColor = Color.White };
    private readonly Label _sectionTitle = new()
    {
        Dock = DockStyle.Left, AutoSize = false, Width = 700,
        TextAlign = ContentAlignment.MiddleLeft, ForeColor = Ui.Accent,
        Font = new Font("Segoe UI", 14F, FontStyle.Bold), Padding = new Padding(16, 0, 0, 0)
    };
    private readonly List<Button> _navButtons = new();

    /// <summary>Признак запроса выхода из учётной записи (для повторного показа окна входа).</summary>
    public bool LogoutRequested { get; private set; }

    public MainForm()
    {
        var user = AppSession.Current!;
        Text = $"Белла Виста — {RoleTitle(user.RoleCode)} ({user.ShortName})";
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1100, 700);
        Font = new Font("Segoe UI", 10F);
        BackColor = Color.White;

        // --- Верхняя строка: раздел + пользователь ---
        var top = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = Color.White };
        top.Paint += (_, e) =>
        {
            using var p = new Pen(Color.FromArgb(225, 228, 233), 1);
            e.Graphics.DrawLine(p, 0, top.Height - 1, top.Width, top.Height - 1);
        };
        var userLbl = new Label
        {
            Text = $"{user.FullName}  ·  {RoleTitle(user.RoleCode)}    ",
            Dock = DockStyle.Right, AutoSize = false, Width = 420,
            TextAlign = ContentAlignment.MiddleRight, ForeColor = Color.FromArgb(90, 100, 115),
            Font = new Font("Segoe UI", 10.5F)
        };
        top.Controls.Add(_sectionTitle);
        top.Controls.Add(userLbl);

        // --- Боковая панель навигации ---
        var side = new Panel { Dock = DockStyle.Left, Width = 232, BackColor = SideBg };

        var brand = new Label
        {
            Text = "БЕЛЛА ВИСТА", Dock = DockStyle.Top, Height = 68, BackColor = Ui.Accent,
            ForeColor = Color.White, TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 15F, FontStyle.Bold)
        };

        var logout = new Button
        {
            Text = "Выход", Dock = DockStyle.Bottom, Height = 50, FlatStyle = FlatStyle.Flat,
            BackColor = SideBg, ForeColor = Color.Gainsboro, TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 10.5F), Cursor = Cursors.Hand
        };
        logout.FlatAppearance.BorderSize = 0;
        logout.FlatAppearance.MouseOverBackColor = Color.FromArgb(150, 45, 55);
        logout.Click += (_, _) => { LogoutRequested = true; AppSession.Clear(); Close(); };

        var nav = new Panel { Dock = DockStyle.Fill, BackColor = SideBg };
        side.Controls.Add(nav);
        side.Controls.Add(brand);
        side.Controls.Add(logout);

        // --- Рабочая область ---
        var body = new Panel { Dock = DockStyle.Fill };
        body.Controls.Add(_content);
        body.Controls.Add(side);

        Controls.Add(body);
        Controls.Add(top);

        BuildNav(user.RoleCode, nav);
    }

    private void BuildNav(string role, Panel nav)
    {
        var items = new List<(string title, Func<Control> factory)>();
        switch (role)
        {
            case RoleCode.Admin:
                items.Add(("Схема зала", () => new HallSchemeControl()));
                items.Add(("Брони", () => new ReservationsControl(clientMode: false)));
                items.Add(("Меню и склад", () => new MenuControl()));
                items.Add(("Стоп-лист", () => new StopListControl()));
                items.Add(("Смены", () => new ShiftControl(adminMode: true)));
                items.Add(("Пользователи", () => new UsersControl()));
                items.Add(("Отчёты", () => new ReportsControl()));
                break;
            case RoleCode.Waiter:
                items.Add(("Схема зала", () => new HallSchemeControl()));
                items.Add(("Брони", () => new ReservationsControl(clientMode: false)));
                items.Add(("Заказы", () => new WaiterOrdersControl()));
                items.Add(("Счета и оплата", () => new BillingControl()));
                items.Add(("Стоп-лист", () => new StopListControl()));
                items.Add(("Моя смена", () => new ShiftControl(adminMode: false)));
                break;
            case RoleCode.Kitchen:
                items.Add(("Кухня", () => new KitchenControl()));
                break;
            case RoleCode.Client:
                items.Add(("Схема зала", () => new HallSchemeControl()));
                items.Add(("Мои брони", () => new ReservationsControl(clientMode: true)));
                break;
        }

        // Панели с Dock=Top укладываются снизу вверх, поэтому добавляем в обратном порядке.
        Button? first = null;
        foreach (var (title, factory) in Enumerable.Reverse(items))
        {
            var btn = NavButton(title, factory);
            nav.Controls.Add(btn);
            first = btn;
        }
        // «first» после reverse указывает на верхний (первый) пункт — открываем его.
        first?.PerformClick();
    }

    private Button NavButton(string title, Func<Control> factory)
    {
        var b = new Button
        {
            Text = "    " + title, Dock = DockStyle.Top, Height = 48, FlatStyle = FlatStyle.Flat,
            BackColor = SideBg, ForeColor = Color.Gainsboro, TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 11F), Cursor = Cursors.Hand
        };
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = SideHover;

        Control? cached = null;
        b.Click += (_, _) =>
        {
            foreach (var nb in _navButtons)
            {
                nb.BackColor = SideBg;
                nb.ForeColor = Color.Gainsboro;
                nb.Font = new Font("Segoe UI", 11F);
            }
            b.BackColor = Ui.Accent;
            b.ForeColor = Color.White;
            b.Font = new Font("Segoe UI", 11F, FontStyle.Bold);

            _sectionTitle.Text = title;
            cached ??= Configure(factory());
            _content.Controls.Clear();
            _content.Controls.Add(cached);
            if (cached is IReloadable r) r.Reload();
        };
        _navButtons.Add(b);
        return b;
    }

    private static Control Configure(Control c)
    {
        c.Dock = DockStyle.Fill;
        return c;
    }

    private static string RoleTitle(string code) => code switch
    {
        RoleCode.Admin => "Администратор",
        RoleCode.Waiter => "Официант",
        RoleCode.Kitchen => "Кухня",
        RoleCode.Client => "Клиент",
        _ => code
    };
}

/// <summary>Контракт страниц, обновляющих данные при открытии вкладки.</summary>
public interface IReloadable
{
    void Reload();
}
