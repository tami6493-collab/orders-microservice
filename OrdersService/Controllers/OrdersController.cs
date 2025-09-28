using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdersService.DTOs.Requests;
using OrdersService.Handlers;
using OrdersService.Infrastructure;
using OrdersService.Models;
using static OrdersService.DTOs.Requests.CreateOrderRequestDto;

namespace OrdersService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class OrdersController : ControllerBase
    {
        private readonly OrderWebSocketHandler _webSocketHandler;
        private readonly OrdersDbContext _context;

        public OrdersController(OrderWebSocketHandler webSocketHandler, OrdersDbContext context)
        {
            _webSocketHandler = webSocketHandler;
            _context = context;
        }

        [HttpPost]
        public async Task<IActionResult> CreateOrder([FromBody] CreateOrderRequest request, CancellationToken ct)
        {
            if (request == null)
                return BadRequest();

            // Create Order entity (server-controlled fields only)
            var order = new Order
            {
                Id = Guid.NewGuid(),
                CustomerId = request.CustomerId ?? string.Empty,
                Status = OrderStatus.Draft,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            if (request.Items != null)
            {
                foreach (var it in request.Items)
                {
                    var item = new OrderItem
                    {
                        Id = Guid.NewGuid(),
                        OrderId = order.Id,
                        Sku = it.Sku,
                        Quantity = it.Quantity,
                        UnitPrice = it.UnitPrice
                    };
                    order.Items.Add(item);
                }
            }

            // Compute total server-side
            order.TotalAmount = order.Items.Sum(x => x.Quantity * x.UnitPrice);

            _context.Orders.Add(order);
            await _context.SaveChangesAsync(ct);

            // Return minimal DTO or the created entity (prefer DTO in real app)
            return CreatedAtAction(nameof(GetOrderById), new { id = order.Id }, order);
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetOrderById(Guid id, CancellationToken ct)
        {
            var order = await _context.Orders
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == id, ct);

            if (order == null) return NotFound();

            return Ok(order);
        }

        [HttpPost("{id:guid}/items")]
        public async Task<IActionResult> AddItem(Guid id, [FromBody] AddItemRequestDto request, CancellationToken ct)
        {
            var order = await _context.Orders
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == id, ct);

            if (order == null) return NotFound();

            if (order.Status != OrderStatus.Draft)
                return BadRequest("Items can only be added in Draft status.");

            var item = new OrderItem
            {
                Id = Guid.NewGuid(),
                OrderId = order.Id,
                Sku = request.Sku,
                Quantity = request.Quantity,
                UnitPrice = request.UnitPrice
            };

            order.Items.Add(item);
            order.TotalAmount = order.Items.Sum(x => x.Quantity * x.UnitPrice);
            order.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(ct);

            return Ok(order);
        }

        [HttpDelete("{id:guid}/items/{itemId:guid}")]
        public async Task<IActionResult> DeleteItem(Guid id, Guid itemId, CancellationToken ct)
        {
            var order = await _context.Orders
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == id, ct);

            if (order == null) return NotFound();

            var item = order.Items.FirstOrDefault(i => i.Id == itemId);
            if (item == null) return NotFound();

            if (order.Status != OrderStatus.Draft)
                return BadRequest("Items can only be removed in Draft status.");

            order.Items.Remove(item);
            order.TotalAmount = order.Items.Sum(x => x.Quantity * x.UnitPrice);
            order.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(ct);

            return NoContent();
        }

        [HttpPost("{id:guid}/confirm")]
        public async Task<IActionResult> ConfirmOrder(Guid id, CancellationToken ct)
        {
            var order = await _context.Orders.FirstOrDefaultAsync(o => o.Id == id, ct);

            if (order == null) return NotFound();

            if (order.Status != OrderStatus.Draft)
                return BadRequest("Only Draft orders can be confirmed.");

            order.Status = OrderStatus.Confirmed;
            order.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(ct);

            // Broadcast WebSocket update
            await _webSocketHandler.BroadcastAsync(new
            {
                OrderId = order.Id,
                Status = order.Status,
                TotalAmount = order.TotalAmount
            });

            return Ok(order);
        }
        [HttpPost("{id:guid}/cancel")]
        public async Task<IActionResult> CancelOrder(Guid id, CancellationToken ct)
        {
            var order = await _context.Orders.FirstOrDefaultAsync(o => o.Id == id, ct);

            if (order == null) return NotFound();

            if (order.Status == OrderStatus.Cancelled)
                return BadRequest("Order is already cancelled.");

            order.Status = OrderStatus.Cancelled;
            order.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(ct);

            return Ok(order);
        }

        [HttpGet]
        public async Task<IActionResult> GetOrders(
    [FromQuery] OrderStatus? status,
    [FromQuery] string? customerId,
    [FromQuery] int page = 1,
    [FromQuery] int pageSize = 20,
    CancellationToken ct = default)
        {
            var query = _context.Orders.Include(o => o.Items).AsQueryable();

            if (status.HasValue)
                query = query.Where(o => o.Status == status.Value);

            if (!string.IsNullOrEmpty(customerId))
                query = query.Where(o => o.CustomerId == customerId);

            var total = await query.CountAsync(ct);
            var orders = await query
                .OrderByDescending(o => o.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(ct);

            return Ok(new { total, page, pageSize, orders });
        }

        [HttpGet("/health/ready")]
        public IActionResult Ready() => Ok(new { status = "ready" });

        [HttpGet("/health/live")]
        public IActionResult Live() => Ok(new { status = "alive" });


    }


}
