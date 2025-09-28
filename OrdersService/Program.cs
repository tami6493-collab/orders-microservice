using Microsoft.EntityFrameworkCore;
using OrdersService.Handlers;
using OrdersService.Infrastructure;
using OrdersService.Middleware;
using OrdersService.Services;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Add DbContext
builder.Services.AddDbContext<OrdersDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));


// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddSingleton<OrderWebSocketHandler>();
builder.Services.AddHostedService<PriceRefreshWorker>();

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Application", "OrdersMicroservice") // optional
    .WriteTo.Console()  // JSON or text
    .WriteTo.File("logs/orders-log.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();

// Replace default logging
builder.Host.UseSerilog();

var app = builder.Build();

app.UseSerilogRequestLogging();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Enable WebSockets
app.UseWebSockets();

// Map WebSocket endpoint
app.Map("/ws/orders", async context =>
{
    if (context.WebSockets.IsWebSocketRequest)
    {
        var webSocket = await context.WebSockets.AcceptWebSocketAsync();
        var handler = context.RequestServices.GetRequiredService<OrderWebSocketHandler>();
        await handler.HandleAsync(webSocket);
    }
    else
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
    }
});

app.UseHttpsRedirection();

app.UseAuthorization();

app.UseMiddleware<CorrelationMiddleware>();

app.MapControllers();

app.Run();
