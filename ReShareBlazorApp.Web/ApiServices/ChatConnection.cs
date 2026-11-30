using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.SignalR.Client;
using ReShareBlazorApp.Shared.DTOs;

namespace ReShareBlazorApp.Web.ApiServices
{
    // Połączenie SignalR z API. Jedno na obwód Blazora (scoped) - Blazor Server
    // łączy się z hubem po stronie serwera, więc token JWT nie trafia do przeglądarki.
    public sealed class ChatConnection : IAsyncDisposable
    {
        private readonly AuthenticationStateProvider _authStateProvider;
        private readonly string _hubUrl;
        private readonly SemaphoreSlim _gate = new(1, 1);
        private HubConnection? _connection;

        public event Func<ChatMessageDTO, Task>? MessageReceived;
        public event Action? StateChanged;

        public ChatConnection(AuthenticationStateProvider authStateProvider, IConfiguration configuration)
        {
            _authStateProvider = authStateProvider;

            var baseAddress = (configuration["ApiSettings:BaseAddress"] ?? "").TrimEnd('/');
            _hubUrl = $"{baseAddress}/hubs/chat";
        }

        public bool IsConnected => _connection?.State == HubConnectionState.Connected;

        public async Task EnsureStartedAsync()
        {
            await _gate.WaitAsync();
            try
            {
                if (_connection == null)
                {
                    var user = (await _authStateProvider.GetAuthenticationStateAsync()).User;
                    var token = user.FindFirst("access_token")?.Value;

                    if (string.IsNullOrEmpty(token))
                        throw new InvalidOperationException("Brak tokenu - użytkownik niezalogowany.");

                    _connection = new HubConnectionBuilder()
                        .WithUrl(_hubUrl, options =>
                        {
                            options.AccessTokenProvider = () => Task.FromResult<string?>(token);
                        })
                        .WithAutomaticReconnect()
                        .Build();

                    _connection.On<ChatMessageDTO>("ReceiveMessage", async message =>
                    {
                        var handlers = MessageReceived;
                        if (handlers == null)
                            return;

                        foreach (var handler in handlers.GetInvocationList().Cast<Func<ChatMessageDTO, Task>>())
                        {
                            try
                            {
                                await handler(message);
                            }
                            catch (Exception)
                            {
                                // Błąd jednego odbiorcy (np. zamkniętej strony) nie może zatrzymać pozostałych.
                            }
                        }
                    });

                    _connection.Reconnecting += _ => { StateChanged?.Invoke(); return Task.CompletedTask; };
                    _connection.Reconnected += _ => { StateChanged?.Invoke(); return Task.CompletedTask; };
                    _connection.Closed += _ => { StateChanged?.Invoke(); return Task.CompletedTask; };
                }

                if (_connection.State == HubConnectionState.Disconnected)
                {
                    await _connection.StartAsync();
                    StateChanged?.Invoke();
                }
            }
            finally
            {
                _gate.Release();
            }
        }

        public async Task SendMessageAsync(int conversationId, string content)
        {
            await EnsureStartedAsync();
            await _connection!.InvokeAsync("SendMessage", conversationId, content);
        }

        public async Task MarkReadAsync(int conversationId)
        {
            await EnsureStartedAsync();
            await _connection!.InvokeAsync("MarkRead", conversationId);
        }

        public async ValueTask DisposeAsync()
        {
            if (_connection != null)
            {
                await _connection.DisposeAsync();
                _connection = null;
            }

            _gate.Dispose();
        }
    }
}
