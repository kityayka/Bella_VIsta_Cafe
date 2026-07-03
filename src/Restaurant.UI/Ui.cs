using System.Data;
using Restaurant.Services;

namespace Restaurant.UI;

/// <summary>Вспомогательные методы оформления интерфейса.</summary>
internal static class Ui
{
    public static readonly Color Accent = Color.FromArgb(41, 98, 160);   // фирменный сине-стальной цвет «Белла Виста»
    public static readonly Color Header = Color.FromArgb(26, 36, 52);

    /// <summary>Показывает информационное сообщение.</summary>
    public static void Info(string text) =>
        MessageBox.Show(text, "Белла Виста", MessageBoxButtons.OK, MessageBoxIcon.Information);

    /// <summary>Показывает сообщение об ошибке.</summary>
    public static void Error(string text) =>
        MessageBox.Show(text, "Белла Виста", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    /// <summary>Запрашивает подтверждение действия.</summary>
    public static bool Confirm(string text) =>
        MessageBox.Show(text, "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

    /// <summary>Показывает результат операции подходящим типом сообщения.</summary>
    public static void Show(OperationResult r)
    {
        if (r.Success) Info(r.Message); else Error(r.Message);
    }

    /// <summary>Создаёт настроенную таблицу для отображения данных только для чтения.</summary>
    public static DataGridView Grid()
    {
        var g = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            RowHeadersVisible = false,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            AllowUserToOrderColumns = false,
            EnableHeadersVisualStyles = false,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            GridColor = Color.FromArgb(230, 233, 238),
            Font = new Font("Segoe UI", 10F),
            ColumnHeadersHeight = 36,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
        };
        g.ColumnHeadersDefaultCellStyle.BackColor = Header;
        g.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        g.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 0, 0, 0);
        g.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
        g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
        g.DefaultCellStyle.SelectionBackColor = Accent;
        g.DefaultCellStyle.SelectionForeColor = Color.White;
        g.DefaultCellStyle.Padding = new Padding(6, 0, 0, 0);
        g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(245, 247, 250);
        g.RowTemplate.Height = 30;
        return g;
    }

    /// <summary>Создаёт акцентную кнопку.</summary>
    public static Button Btn(string text, int width = 160)
    {
        var b = new Button
        {
            Text = text,
            Width = width,
            Height = 34,
            FlatStyle = FlatStyle.Flat,
            BackColor = Accent,
            ForeColor = Color.White,
            Margin = new Padding(4)
        };
        b.FlatAppearance.BorderSize = 0;
        return b;
    }

    /// <summary>Создаёт заголовок раздела.</summary>
    public static Label Title(string text) => new()
    {
        Text = text,
        Font = new Font("Segoe UI", 12F, FontStyle.Bold),
        AutoSize = true,
        Margin = new Padding(4, 8, 4, 8)
    };
}
