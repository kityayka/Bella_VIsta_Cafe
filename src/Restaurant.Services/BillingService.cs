using Restaurant.Core;
using Restaurant.Data;

namespace Restaurant.Services;

/// <summary>Бизнес-логика счетов и оплаты.</summary>
public class BillingService
{
    private readonly BillingRepository _repo = new();

    public List<Bill> GetOpenBills() => _repo.GetOpenBills();
    public decimal GetBillTotal(int billId) => _repo.GetBillTotal(billId);

    /// <summary>Формирует счёт из готовых/выданных заказов стола.</summary>
    public OperationResult CreateBill(List<int> orderIds)
    {
        if (orderIds.Count == 0)
            return OperationResult.Fail("Нет заказов для формирования счёта.");
        int id = _repo.CreateBill(orderIds);
        decimal total = _repo.GetBillTotal(id);
        return OperationResult.Ok($"Счёт №{id} сформирован на сумму {total:N2} руб.");
    }

    /// <summary>Дозаполняет открытый счёт готовыми заказами (перед оплатой).</summary>
    public OperationResult AddOrders(int billId, List<int> orderIds)
    {
        if (orderIds.Count == 0)
            return OperationResult.Fail("Нет новых готовых заказов для добавления в счёт.");
        _repo.AddOrdersToBill(billId, orderIds);
        decimal total = _repo.GetBillTotal(billId);
        return OperationResult.Ok($"В счёт №{billId} добавлено заказов: {orderIds.Count}. Новая сумма: {total:N2} руб.");
    }

    /// <summary>
    /// Оплачивает счёт и формирует чек. Возвращает текст чека для печати/отображения.
    /// </summary>
    public (OperationResult result, Receipt? receipt) Pay(int billId, string method)
    {
        var receipt = _repo.Pay(billId, method);
        var ok = OperationResult.Ok($"Счёт №{billId} оплачен. Сформирован чек №{receipt.Id}.");
        return (ok, receipt);
    }
}
