namespace OrdersService.Models
{    
        public enum OrderStatus
        {
            Draft,
            Confirmed,
            Cancelled
        }

        public class Order
        {
            public Guid Id { get; set; }
            public string CustomerId { get; set; } = string.Empty;
            public OrderStatus Status { get; set; } = OrderStatus.Draft;
            public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
            public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
            public byte[] Version { get; set; } = Array.Empty<byte>(); // RowVersion for concurrency
            public decimal TotalAmount { get; set; }

            public List<OrderItem> Items { get; set; } = new();
        
    }
}
