namespace OrdersService.Services
{
    using Microsoft.EntityFrameworkCore;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Hosting;
    using OrdersService.Controllers;
    using OrdersService.Handlers;
    using OrdersService.Infrastructure;
    using OrdersService.Models;
    using System.Threading;
    using System.Threading.Tasks;

    public class PriceRefreshWorker : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly OrderWebSocketHandler _webSocketHandler;
        private readonly ILogger<OrdersController> _logger;


        public PriceRefreshWorker(IServiceProvider serviceProvider, OrderWebSocketHandler webSocketHandler, ILogger<OrdersController> logger)
        {
            _serviceProvider = serviceProvider;
            _webSocketHandler = webSocketHandler;
            _logger = logger;

        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var random = new Random();

            while (!stoppingToken.IsCancellationRequested)
            {
                using var scope = _serviceProvider.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();

                var orders = await db.Orders.Include(o => o.Items).ToListAsync(stoppingToken);
                var selectedOrders = orders.OrderBy(_ => random.Next()).Take(5); 

                foreach (var order in selectedOrders)
                {
                    foreach (var item in order.Items)
                    {
                        item.UnitPrice = item.UnitPrice * (decimal)(0.95 + random.NextDouble() * 0.1); // ±5%
                    }
                    order.TotalAmount = order.Items.Sum(i => i.UnitPrice * i.Quantity);
                    order.UpdatedAt = DateTime.UtcNow;

                    await db.SaveChangesAsync(stoppingToken);

                    // Broadcast WebSocket update
                    await _webSocketHandler.BroadcastAsync(new
                    {
                        OrderId = order.Id,
                        Status = order.Status,
                        TotalAmount = order.TotalAmount
                    });
                    _logger.LogInformation("[Worker] Updated order {order} Status to {Status}", order.Id,order.Status);

                }

                await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
            }
        }
    }


}
