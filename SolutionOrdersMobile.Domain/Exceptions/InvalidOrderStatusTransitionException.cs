using SolutionOrdersMobile.Domain.Enums;

namespace SolutionOrdersMobile.Domain.Exceptions;

public class InvalidOrderStatusTransitionException : DomainConflictException
{
    public OrderStatus From { get; }
    public OrderStatus To { get; }

    public InvalidOrderStatusTransitionException(OrderStatus from, OrderStatus to, IEnumerable<OrderStatus> allowed)
        : base(BuildMessage(from, to, allowed))
    {
        From = from;
        To = to;
    }

    private static string BuildMessage(OrderStatus from, OrderStatus to, IEnumerable<OrderStatus> allowed)
    {
        var allowedList = allowed.ToList();
        var hint = allowedList.Count == 0
            ? $"{from} is a final status."
            : $"Allowed next statuses: {string.Join(", ", allowedList)}.";
        return $"Cannot change order status from {from} to {to}. {hint}";
    }
}
