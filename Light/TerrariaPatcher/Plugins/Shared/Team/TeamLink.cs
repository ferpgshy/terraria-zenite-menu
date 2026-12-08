using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Threading;

namespace TranscendPlugins.Shared.Team
{
    /// <summary>
    /// The connection to the Modo Zênite's room, a WebSocket kept by a thread of its own so the game never waits on
    /// the internet. What arrives is queued for the game's own thread, and a dropped connection is made again, a
    /// little later each time. Two marks are queued besides the room's messages: <see cref="Opened"/> when a
    /// connection is ready, and <see cref="Closed"/> followed by the reason when it is lost.
    /// </summary>
    public sealed class TeamLink : IDisposable
    {
        public const string Opened = "\u0001aberto", Closed = "\u0001fechado:";

        private static readonly int[] Waits = { 2, 5, 10, 20, 30 };

        private readonly Uri address;
        private readonly ConcurrentQueue<string> incoming = new ConcurrentQueue<string>();
        private readonly BlockingCollection<string> outgoing = new BlockingCollection<string>();
        private readonly CancellationTokenSource stop = new CancellationTokenSource();
        private readonly Thread thread;

        private ClientWebSocket socket;
        private volatile bool open;

        static TeamLink()
        {
            // The game is built for an old .NET, which offers only old TLS unless asked.
            try
            {
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType) 3072;
            }
            catch (Exception)
            {
                // Not there: the connection says why.
            }
        }

        public TeamLink(Uri address)
        {
            this.address = address;
            thread = new Thread(Run) { IsBackground = true, Name = "Zenite sala" };
            thread.Start();
        }

        public bool IsOpen
        {
            get { return open; }
        }

        /// <summary>
        /// The next message that arrived, or null.
        /// </summary>
        public string Next()
        {
            string text;
            return incoming.TryDequeue(out text) ? text : null;
        }

        /// <summary>
        /// Sends a message, if connected. Nothing is kept for later: the room sorts that out on its own.
        /// </summary>
        public void Send(string text)
        {
            if (open && !stop.IsCancellationRequested) outgoing.Add(text);
        }

        public void Dispose()
        {
            open = false;
            stop.Cancel();

            var current = socket;
            if (current != null)
            {
                try
                {
                    current.Abort();
                }
                catch (Exception)
                {
                    // Gone already.
                }
            }
        }

        private void Run()
        {
            var tries = 0;

            while (!stop.IsCancellationRequested)
            {
                string reason;

                try
                {
                    reason = Connect(ref tries);
                }
                catch (Exception ex)
                {
                    reason = Explain(ex);
                }

                open = false;
                if (stop.IsCancellationRequested) return;

                incoming.Enqueue(Closed + reason);

                var wait = Waits[Math.Min(tries, Waits.Length - 1)];
                tries++;
                if (stop.Token.WaitHandle.WaitOne(TimeSpan.FromSeconds(wait))) return;
            }
        }

        /// <summary>
        /// One connection, from the first word to the last. Returns why it ended.
        /// </summary>
        private string Connect(ref int tries)
        {
            using (var current = new ClientWebSocket())
            {
                socket = current;
                current.Options.KeepAliveInterval = TimeSpan.FromSeconds(20);

                var connecting = current.ConnectAsync(address, stop.Token);
                if (!connecting.Wait(TimeSpan.FromSeconds(15))) return "o servidor não respondeu";

                // Whatever was waiting belongs to the last connection.
                string old;
                while (outgoing.TryTake(out old))
                {
                }

                tries = 0;
                open = true;
                incoming.Enqueue(Opened);

                var sender = new Thread(() => Sending(current)) { IsBackground = true, Name = "Zenite envio" };
                sender.Start();

                try
                {
                    return Receiving(current);
                }
                finally
                {
                    open = false;
                    outgoing.Add(null);
                    sender.Join(2000);
                }
            }
        }

        private string Receiving(ClientWebSocket current)
        {
            var buffer = new byte[16 * 1024];
            var message = new MemoryStream();
            var lastPing = DateTime.UtcNow;

            while (current.State == WebSocketState.Open && !stop.IsCancellationRequested)
            {
                var receiving = current.ReceiveAsync(new ArraySegment<byte>(buffer), stop.Token);

                // Waits in short steps, to say "ping" now and then, which the room answers without waking up.
                while (!receiving.Wait(TimeSpan.FromSeconds(5)))
                {
                    if ((DateTime.UtcNow - lastPing).TotalSeconds < 30) continue;

                    lastPing = DateTime.UtcNow;
                    outgoing.Add("ping");
                }

                var result = receiving.Result;
                if (result.MessageType == WebSocketMessageType.Close)
                    return string.IsNullOrEmpty(result.CloseStatusDescription) ? "o servidor fechou" : result.CloseStatusDescription;

                message.Write(buffer, 0, result.Count);
                if (message.Length > 4 * 1024 * 1024) return "mensagem grande demais";
                if (!result.EndOfMessage) continue;

                var text = Encoding.UTF8.GetString(message.GetBuffer(), 0, (int) message.Length);
                message.SetLength(0);

                if (text != "pong") incoming.Enqueue(text);
            }

            return "a conexão caiu";
        }

        private void Sending(ClientWebSocket current)
        {
            try
            {
                while (true)
                {
                    var text = outgoing.Take(stop.Token);
                    if (text == null || current.State != WebSocketState.Open) return;

                    var bytes = Encoding.UTF8.GetBytes(text);
                    current.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, stop.Token).Wait();
                }
            }
            catch (Exception)
            {
                // The receiving side finds out and says why.
                try
                {
                    current.Abort();
                }
                catch (Exception)
                {
                    // Gone already.
                }
            }
        }

        private static string Explain(Exception ex)
        {
            var aggregate = ex as AggregateException;
            if (aggregate != null) ex = aggregate.Flatten().InnerException ?? ex;

            if (ex is PlatformNotSupportedException) return "este Windows não tem WebSocket";

            var web = ex as WebSocketException;
            if (web != null && web.InnerException != null) ex = web.InnerException;

            var message = ex.Message ?? "";
            return message.Length > 120 ? message.Substring(0, 120) : message;
        }
    }
}
