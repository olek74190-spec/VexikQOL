using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace QoLPlugin.Haptics
{
    public enum OwoConnectionState
    {
        Stopped,
        Searching,
        Connected,
        Failed
    }

    /// <summary>
    /// Lekki klient UDP aplikacji OWO. Sieć działa w tle; metody publiczne nie blokują klatki.
    /// </summary>
    public sealed class OwoUdpClient : IDisposable
    {
        private Session? _session;

        public OwoConnectionState State => _session?.State ?? OwoConnectionState.Stopped;

        /// <summary>Zamyka poprzednie połączenie i zaczyna szukać aplikacji pod nowym adresem.</summary>
        public void Start(IPAddress address, int port)
        {
            Stop();
            _session = new Session(address, port);
        }

        public void Stop()
        {
            _session?.Dispose();
            _session = null;
        }

        /// <returns>False, gdy brak połączenia (zdarzenie jest wtedy pomijane, nie kolejkowane).</returns>
        public bool Send(OwoSensation sensation) =>
            _session?.SendIfConnected(OwoProtocol.Sensation(sensation)) ?? false;

        public void StopSensation() => _session?.SendIfConnected(OwoProtocol.Stop);

        public void Dispose() => Stop();

        /// <summary>Jedno połączenie od "ping" do zamknięcia; restart tworzy nową sesję.</summary>
        private sealed class Session : IDisposable
        {
            private static readonly TimeSpan PingInterval = TimeSpan.FromMilliseconds(500);

            private readonly IPAddress _address;
            private readonly int _port;
            private readonly CancellationTokenSource _cts = new();
            private readonly UdpClient? _udp;
            private volatile IPEndPoint? _connectedTo;
            private volatile bool _failed;

            public Session(IPAddress address, int port)
            {
                _address = address;
                _port = port;
                try
                {
                    _udp = new UdpClient(new IPEndPoint(IPAddress.Any, 0)) { EnableBroadcast = true };
                }
                catch (SocketException e)
                {
                    _failed = true;
                    PluginLog.Warn($"OWO: nie można otworzyć gniazda UDP: {e.Message}");
                    return;
                }

                var token = _cts.Token;
                _ = Task.Run(() => PingLoopAsync(token));
                _ = Task.Run(() => ReceiveLoopAsync(token));
            }

            public OwoConnectionState State =>
                _failed ? OwoConnectionState.Failed
                : _connectedTo != null ? OwoConnectionState.Connected
                : OwoConnectionState.Searching;

            public bool SendIfConnected(string message)
            {
                var target = _connectedTo;
                return target != null && TrySend(message, target);
            }

            public void Dispose()
            {
                SendIfConnected(OwoProtocol.Stop);
                _connectedTo = null;
                _cts.Cancel();
                _udp?.Dispose();
                _cts.Dispose();
            }

            private async Task PingLoopAsync(CancellationToken token)
            {
                var target = new IPEndPoint(_address, _port);
                try
                {
                    while (true)
                    {
                        if (_connectedTo == null)
                        {
                            TrySend(OwoProtocol.Ping, target);
                        }

                        await Task.Delay(PingInterval, token).ConfigureAwait(false);
                    }
                }
                catch (OperationCanceledException)
                {
                    // Zamknięcie sesji.
                }
            }

            private async Task ReceiveLoopAsync(CancellationToken token)
            {
                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        var packet = await _udp!.ReceiveAsync(token).ConfigureAwait(false);
                        Handle(Encoding.ASCII.GetString(packet.Buffer), packet.RemoteEndPoint);
                    }
                    catch (Exception e) when (e is OperationCanceledException or ObjectDisposedException)
                    {
                        return;
                    }
                    catch (SocketException) when (token.IsCancellationRequested)
                    {
                        return;
                    }
                    catch (SocketException e) when (e.SocketErrorCode == SocketError.ConnectionReset)
                    {
                        // Windows zgłasza tak odpowiedź ICMP "port zamknięty": aplikacja OWO nie działa.
                    }
                    catch (SocketException e)
                    {
                        _connectedTo = null;
                        _failed = true;
                        PluginLog.Warn($"OWO: błąd odbioru: {e.Message}");
                        return;
                    }
                }
            }

            private void Handle(string message, IPEndPoint sender)
            {
                // Pakiety z innych adresów niż skonfigurowany są ignorowane.
                var broadcast = _address.Equals(IPAddress.Broadcast);
                if (!broadcast && !sender.Address.Equals(_address))
                {
                    return;
                }

                var target = new IPEndPoint(sender.Address, _port);
                switch (message)
                {
                    case OwoProtocol.AppAvailable when _connectedTo == null:
                        TrySend(OwoProtocol.Auth, target);
                        break;
                    case OwoProtocol.Connected when _connectedTo == null:
                        _connectedTo = target;
                        PluginLog.Info($"OWO: połączono z {sender.Address}.");
                        break;
                    case OwoProtocol.AppClosed when target.Equals(_connectedTo):
                        _connectedTo = null;
                        PluginLog.Info("OWO: aplikacja zamknięta, wznawiam szukanie.");
                        break;
                }
            }

            private bool TrySend(string message, IPEndPoint target)
            {
                try
                {
                    var bytes = Encoding.ASCII.GetBytes(message);
                    return _udp!.Send(bytes, bytes.Length, target) == bytes.Length;
                }
                catch (Exception e) when (e is SocketException or ObjectDisposedException)
                {
                    // Np. chwilowy brak Wi-Fi: pętla ping ponowi próbę.
                    return false;
                }
            }
        }
    }
}
