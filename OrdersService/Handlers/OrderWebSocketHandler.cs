namespace OrdersService.Handlers
{
    using System.Net.WebSockets;
    using System.Text;
    using System.Text.Json;

    public class OrderWebSocketHandler
    {
        private readonly List<WebSocket> _sockets = new();

        public async Task HandleAsync(WebSocket webSocket)
        {
            _sockets.Add(webSocket);

            var buffer = new byte[1024 * 4];
            while (webSocket.State == WebSocketState.Open)
            {
                var result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);

                // Optional: handle messages from clients
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    _sockets.Remove(webSocket);
                    await webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closed by client", CancellationToken.None);
                }
            }
        }

        public async Task BroadcastAsync<T>(T message)
        {
            var json = JsonSerializer.Serialize(message);
            var bytes = Encoding.UTF8.GetBytes(json);
            var tasks = _sockets
                .Where(s => s.State == WebSocketState.Open)
                .Select(s => s.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None));
            await Task.WhenAll(tasks);
        }
    }

}
