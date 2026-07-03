using Restaurant.Core;
using Restaurant.Data;
using Restaurant.Services;
using Xunit;

namespace Restaurant.Tests;

/// <summary>
/// Интеграционные тесты против базы bellavista_db с демонстрационными данными.
/// Тесты не изменяют данные (проверяют чтение и валидацию до записи),
/// поэтому безопасны для повторного запуска.
/// Требуют доступной БД; при её отсутствии тесты пропускаются.
/// </summary>
public class IntegrationTests
{
    private static bool DbAvailable() => Db.TestConnection(out _);

    [SkippableFact]
    public void Login_WithSeededAdmin_Succeeds()
    {
        Skip.IfNot(DbAvailable(), "БД недоступна");
        var auth = new AuthService();
        var r = auth.Login("admin", "admin123");
        Assert.True(r.Success, r.Message);
        Assert.Equal(RoleCode.Admin, AppSession.Current?.RoleCode);
    }

    [SkippableFact]
    public void Login_WrongPassword_Fails()
    {
        Skip.IfNot(DbAvailable(), "БД недоступна");
        var auth = new AuthService();
        var r = auth.Login("admin", "wrong-password");
        Assert.False(r.Success);
    }

    [SkippableFact]
    public void Reservation_GuestsExceedCapacity_Fails()
    {
        Skip.IfNot(DbAvailable(), "БД недоступна");
        var tables = new TableRepository().GetAll();
        var smallTable = tables.First(t => t.Seats <= 2);

        var svc = new ReservationService();
        // 10 гостей за один стол на 2 места — должно быть отклонено.
        var r = svc.Create("Тестовый гость", null, 10, DateTime.Today.AddDays(30),
            new TimeOnly(12, 0), new TimeOnly(14, 0),
            new List<int> { smallTable.Id });
        Assert.False(r.Success);
        Assert.Contains("мест", r.Message);
    }

    [SkippableFact]
    public void Reservation_OutsideWorkingHours_Fails()
    {
        Skip.IfNot(DbAvailable(), "БД недоступна");
        var tableId = new TableRepository().GetAll().First().Id;
        var svc = new ReservationService();
        var r = svc.Create("Тестовый гость", null, 2, DateTime.Today.AddDays(30),
            new TimeOnly(7, 0), new TimeOnly(8, 0),
            new List<int> { tableId });
        Assert.False(r.Success);
        Assert.Contains("9:00", r.Message);
    }

    [SkippableFact]
    public void DishSalesReport_ReturnsRows()
    {
        Skip.IfNot(DbAvailable(), "БД недоступна");
        var report = new ReportService().DishSales(2026, 5, 2026, 6);
        Assert.True(report.Rows.Count > 0, "Отчёт о продажах не должен быть пустым на демо-данных.");
    }

    [SkippableFact]
    public void FreeTablesReport_ReturnsRows()
    {
        Skip.IfNot(DbAvailable(), "БД недоступна");
        var report = new ReportService().FreeTables(DateTime.Today.AddDays(60), new TimeOnly(15, 0));
        Assert.True(report.Rows.Count > 0);
    }

    // --- Проверка чтения date/time и передачи TimeOnly через Dapper ---

    [SkippableFact]
    public void Reservations_GetByDate_ReadsDateAndTimeColumns()
    {
        Skip.IfNot(DbAvailable(), "БД недоступна");
        // На 22.06.2026 в демо-данных есть активные брони; чтение reserve_date
        // (date→DateTime) и start_time/end_time (time→TimeOnly) не должно падать.
        var list = new ReservationRepository().GetByDate(new DateTime(2026, 6, 22));
        Assert.NotEmpty(list);
        Assert.All(list, r => Assert.True(r.EndTime > r.StartTime));
    }

    [SkippableFact]
    public void Tables_GetBusyTableNumbers_AcceptsTimeOnlyParameter()
    {
        Skip.IfNot(DbAvailable(), "БД недоступна");
        // Бронь стола №4 на 13:00–15:00 — в 13:30 он должен быть занят.
        var busy = new TableRepository().GetBusyTableNumbers(new DateTime(2026, 6, 22), new TimeOnly(13, 30));
        Assert.Contains(4, busy);
    }

    [SkippableFact]
    public void Shifts_GetByDate_ReadsWorkDate()
    {
        Skip.IfNot(DbAvailable(), "БД недоступна");
        var shifts = new ShiftRepository().GetByDate(new DateTime(2026, 6, 10));
        Assert.NotEmpty(shifts);
    }

    [SkippableFact]
    public void Reservation_ShorterThanTwoHours_Fails()
    {
        Skip.IfNot(DbAvailable(), "БД недоступна");
        var tableId = new TableRepository().GetAll().First().Id;
        var svc = new ReservationService();
        // 12:00–13:00 = 1 час (меньше двух) — должно быть отклонено.
        var r = svc.Create("Тестовый гость", null, 2, DateTime.Today.AddDays(30),
            new TimeOnly(12, 0), new TimeOnly(13, 0), new List<int> { tableId });
        Assert.False(r.Success);
        Assert.Contains("2 часа", r.Message);
    }

    [SkippableFact]
    public void Reservation_OneHourGap_IsEnforced()
    {
        Skip.IfNot(DbAvailable(), "БД недоступна");
        // Стол №4 занят 13:00–15:00 (22.06.2026). Новая бронь 15:30–17:30 нарушает
        // часовой перерыв: расширенный на 1 час интервал 14:30–18:30 пересекается.
        var tableId = new TableRepository().GetAll().First(t => t.Number == 4).Id;
        var repo = new ReservationRepository();
        bool freeWithGap = repo.AreTablesFree(new DateTime(2026, 6, 22),
            new TimeOnly(14, 30), new TimeOnly(18, 30), new[] { tableId });
        Assert.False(freeWithGap);
        // Без буфера сам интервал 15:30–17:30 не пересекается — стол «свободен».
        bool freeNoGap = repo.AreTablesFree(new DateTime(2026, 6, 22),
            new TimeOnly(15, 30), new TimeOnly(17, 30), new[] { tableId });
        Assert.True(freeNoGap);
    }

    [SkippableFact]
    public void Reservation_AreTablesFree_QueriesWithTimeOnly()
    {
        Skip.IfNot(DbAvailable(), "БД недоступна");
        var tableId = new TableRepository().GetAll().First(t => t.Number == 4).Id;
        var repo = new ReservationRepository();
        // Стол №4 занят 13:00–15:00 22.06.2026 — пересекающийся интервал не свободен.
        bool free = repo.AreTablesFree(new DateTime(2026, 6, 22),
            new TimeOnly(14, 0), new TimeOnly(16, 0), new[] { tableId });
        Assert.False(free);
    }
}
