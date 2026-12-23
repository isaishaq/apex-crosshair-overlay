using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using CrosshairStudio.Models;

namespace CrosshairStudio.Services
{
    /// <summary>
    /// Loopback-only (127.0.0.1:47832) read/sync endpoint that lets the companion
    /// UWP Xbox Game Bar Widget mirror live crosshair edits inside Exclusive Fullscreen games.
    /// Zero external network access and zero interaction with any game process.
    /// </summary>
    public sealed class GameBarSyncServer : IDisposable
    {
        public const int DefaultPort = 47832;

        private readonly Func<CrosshairSettings> _settingsProvider;
        private readonly Action _cyclePresetCallback;
        private TcpListener _listener;
        private Thread _acceptThread;
        private volatile bool _running;

        public bool IsRunning
        {
            get { return _running; }
        }

        public GameBarSyncServer(Func<CrosshairSettings> settingsProvider, Action cyclePresetCallback)
        {
            _settingsProvider = settingsProvider;
            _cyclePresetCallback = cyclePresetCallback;
        }

        public void Start()
        {
            if (_running) return;
            try
            {
                _listener = new TcpListener(IPAddress.Loopback, DefaultPort);
                _listener.Start();
                _running = true;

                _acceptThread = new Thread(AcceptLoop)
                {
                    IsBackground = true,
                    Name = "GameBarLoopbackSync"
                };
                _acceptThread.Start();
            }
            catch
            {
                _running = false;
            }
        }

        private void AcceptLoop()
        {
            while (_running)
            {
                try
                {
                    TcpClient client = _listener.AcceptTcpClient();
                    ThreadPool.QueueUserWorkItem(HandleClient, client);
                }
                catch
                {
                    if (!_running) break;
                }
            }
        }

        private void HandleClient(object state)
        {
            using (TcpClient client = (TcpClient)state)
            {
                try
                {
                    client.ReceiveTimeout = 1500;
                    client.SendTimeout = 1500;

                    using (NetworkStream stream = client.GetStream())
                    using (StreamReader reader = new StreamReader(stream, Encoding.UTF8, false, 1024, true))
                    {
                        string requestLine = reader.ReadLine();
                        if (string.IsNullOrEmpty(requestLine)) return;

                        // Drain remaining headers
                        string line;
                        while (!string.IsNullOrEmpty(line = reader.ReadLine())) { }

                        if (requestLine.IndexOf("/api/cycle", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            if (_cyclePresetCallback != null)
                            {
                                _cyclePresetCallback();
                            }
                        }

                        CrosshairSettings current = _settingsProvider != null ? _settingsProvider() : new CrosshairSettings();
                        string json = ConfigService.ExportProfileCode(current);
                        byte[] bodyBytes = Encoding.UTF8.GetBytes(json);

                        string header =
                            "HTTP/1.1 200 OK\r\n" +
                            "Content-Type: application/json; charset=utf-8\r\n" +
                            "Cache-Control: no-store, no-cache\r\n" +
                            "Access-Control-Allow-Origin: *\r\n" +
                            "Content-Length: " + bodyBytes.Length + "\r\n" +
                            "Connection: close\r\n\r\n";

                        byte[] headerBytes = Encoding.ASCII.GetBytes(header);
                        stream.Write(headerBytes, 0, headerBytes.Length);
                        stream.Write(bodyBytes, 0, bodyBytes.Length);
                        stream.Flush();
                    }
                }
                catch
                {
                }
            }
        }

        public void Dispose()
        {
            _running = false;
            try
            {
                if (_listener != null)
                {
                    _listener.Stop();
                }
            }
            catch
            {
            }
        }
    }
}
