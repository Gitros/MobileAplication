namespace SolutionOrdersMobile.Domain.Enums;

/// <summary>
/// Cykl życia zamówienia: Pending → Paid → Shipped → Delivered.
/// Cancelled jest możliwe tylko przed wysyłką (z Pending albo Paid).
/// </summary>
public enum OrderStatus
{
    Pending,
    Paid,
    Shipped,
    Delivered,
    Cancelled
}
