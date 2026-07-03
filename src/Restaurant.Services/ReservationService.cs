using Restaurant.Core;
using Restaurant.Data;

namespace Restaurant.Services;

/// <summary>Бизнес-логика бронирования столиков.</summary>
public class ReservationService
{
    private readonly ReservationRepository _repo = new();

    /// <summary>Время открытия ресторана.</summary>
    public static readonly TimeOnly OpenTime = new(9, 0);
    /// <summary>Время закрытия ресторана.</summary>
    public static readonly TimeOnly CloseTime = new(23, 0);
    /// <summary>Минимальная продолжительность брони.</summary>
    public static readonly TimeSpan MinDuration = TimeSpan.FromHours(2);
    /// <summary>Обязательный перерыв между бронями одного стола.</summary>
    public static readonly TimeSpan Gap = TimeSpan.FromHours(1);

    /// <summary>Сдвигает время на дельту с ограничением диапазоном суток (без перехода через 0).</summary>
    private static TimeOnly Widen(TimeOnly t, TimeSpan delta)
    {
        var v = t.ToTimeSpan() + delta;
        if (v < TimeSpan.Zero) v = TimeSpan.Zero;
        if (v > new TimeSpan(23, 59, 59)) v = new TimeSpan(23, 59, 59);
        return TimeOnly.FromTimeSpan(v);
    }

    public List<Reservation> GetByDate(DateTime date) => _repo.GetByDate(date);
    public List<Reservation> GetUpcoming() => _repo.GetUpcoming();
    public List<Reservation> GetByTableAndDate(int tableId, DateTime date) => _repo.GetByTableAndDate(tableId, date);

    /// <summary>
    /// Создаёт бронь с контролем правил:
    /// рабочее время 9:00–23:00, число гостей &gt; 0, достаточная вместимость столов,
    /// отсутствие пересечений с другими активными бронями.
    /// </summary>
    public OperationResult Create(string guestName, string? guestPhone, int guests, DateTime date, TimeOnly start, TimeOnly end, List<int> tableIds)
    {
        if (string.IsNullOrWhiteSpace(guestName))
            return OperationResult.Fail("Укажите имя гостя для брони.");
        if (tableIds.Count == 0)
            return OperationResult.Fail("Выберите хотя бы один столик.");
        if (guests <= 0)
            return OperationResult.Fail("Число гостей должно быть больше нуля.");
        if (date.Date < DateTime.Today)
            return OperationResult.Fail("Нельзя бронировать на прошедшую дату.");
        if (end <= start)
            return OperationResult.Fail("Время окончания должно быть позже времени начала.");
        if (start < OpenTime || end > CloseTime)
            return OperationResult.Fail("Ресторан работает с 9:00 до 23:00.");
        if ((end.ToTimeSpan() - start.ToTimeSpan()) < MinDuration)
            return OperationResult.Fail("Бронь оформляется минимум на 2 часа.");

        int capacity = _repo.SeatsCapacity(tableIds);
        if (guests > capacity)
            return OperationResult.Fail(
                $"Недостаточно мест: выбрано столов на {capacity} мест, а гостей {guests}. Добавьте столы.");

        // Между бронями одного стола должен быть перерыв не менее 1 часа:
        // проверяем занятость в расширенном на 1 час в обе стороны интервале
        // (сама БД не меняется — расширяем интервал запроса в коде).
        var checkStart = Widen(start, -Gap);
        var checkEnd = Widen(end, Gap);
        if (!_repo.AreTablesFree(date, checkStart, checkEnd, tableIds))
            return OperationResult.Fail(
                "Стол недоступен: он уже забронирован на это время либо в пределах часа до/после. " +
                "Выберите другое время или стол.");

        var r = new Reservation
        {
            GuestName = guestName.Trim(), GuestPhone = guestPhone, GuestsCount = (short)guests,
            ReserveDate = date.Date, StartTime = start, EndTime = end
        };
        int id = _repo.Create(r, tableIds);
        return OperationResult.Ok($"Бронь №{id} успешно создана.");
    }

    /// <summary>Отменяет бронь.</summary>
    public OperationResult Cancel(int reservationId)
    {
        _repo.Cancel(reservationId);
        return OperationResult.Ok($"Бронь №{reservationId} отменена.");
    }
}
