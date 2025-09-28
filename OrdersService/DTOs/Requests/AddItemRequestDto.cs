namespace OrdersService.DTOs.Requests
{
    public class AddItemRequestDto
    {
        public string Sku { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
    }

}
