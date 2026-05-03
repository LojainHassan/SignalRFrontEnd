namespace SignalRFrontEnd.Service;

using Microsoft.AspNetCore.SignalR.Client;

public class ChatService : IAsyncDisposable
{
    private HubConnection? _hub;
    private readonly IConfiguration _config;

    public event Action<ChatMessageDto>? OnMessageReceived;
    public event Func<Task>? OnReconnecting;
    public event Func<Task>? OnReconnected;

    public bool IsConnected => _hub?.State == HubConnectionState.Connected;

    public ChatService(IConfiguration config)
    {
        _config = config;
    }

    public async Task StartAsync()
    {
        if (_hub is not null) return;

        _hub = new HubConnectionBuilder()
            .WithUrl(_config["ChatApi:HubUrl"]!)
            .WithAutomaticReconnect()
            .Build();

        _hub.On<ChatMessageDto>("ReceiveMessage",
            msg => OnMessageReceived?.Invoke(msg));

        _hub.Reconnecting += _ => { OnReconnecting?.Invoke(); return Task.CompletedTask; };
        _hub.Reconnected += _ => { OnReconnected?.Invoke(); return Task.CompletedTask; };

        await _hub.StartAsync();
    }

    public async Task SendAsync(string username, string message)
    {
        if (!IsConnected) return;
        await _hub!.SendAsync("SendMessage", username, message);
    }

    public async ValueTask DisposeAsync()
    {
        if (_hub is not null)
        {
            await _hub.StopAsync();
            await _hub.DisposeAsync();
        }
    }
}

public record ChatMessageDto(
    Guid Id,
    string Username,
    string Message,
    string SentAt);