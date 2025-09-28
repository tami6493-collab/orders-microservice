namespace OrdersService.DTOs.Requests
{
    public class CreateOrderRequestDto
    {
        public record CreateOrderItemRequest(string Sku, int Quantity, decimal UnitPrice);

        public record CreateOrderRequest(string CustomerId, List<CreateOrderItemRequest>? Items);

    }
}
