namespace PartsOrderTracker.Api.Dtos;

// Posted by the Worker when an order changes status; broadcast to the owning user's group.
public sealed record OrderStatusNotification(string UserId, string OrderId, string Status);
