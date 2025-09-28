namespace OrdersService.Middleware
{
    public class CorrelationMiddleware
    {
        private readonly RequestDelegate _next;
        private const string CorrelationIdHeader = "x-correlation-id";
        private const string TraceParentHeader = "traceparent";

        public CorrelationMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            if (!context.Request.Headers.ContainsKey(CorrelationIdHeader))
            {
                context.Request.Headers[CorrelationIdHeader] = Guid.NewGuid().ToString();
            }

            if (!context.Request.Headers.ContainsKey(TraceParentHeader))
            {
                context.Request.Headers[TraceParentHeader] = $"00-{Guid.NewGuid():N}-{Guid.NewGuid():N}-01";
            }

            context.Response.OnStarting(() =>
            {
                context.Response.Headers[CorrelationIdHeader] = context.Request.Headers[CorrelationIdHeader];
                context.Response.Headers[TraceParentHeader] = context.Request.Headers[TraceParentHeader];
                return Task.CompletedTask;
            });

            await _next(context);
        }
    }

}
