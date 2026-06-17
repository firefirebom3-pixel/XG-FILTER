using System.Net;
using System.Net.Sockets;
using JTGuard.Database.Models;
using JTGuard.PacketHandlerManager;
using JTGuard.ServerManagers;
using JTGuard.SessionManager;
using Serilog;

namespace JTGuard.AsyncServerManager
{
    public class AsyncServer : IAsyncServer
    {
        public __ProxyServices Service { get; init; }
        public bool Exit { get; set; }
        public bool Started { get; set; } = false;
        public TcpListener _tcpServer { get; set; }
        public IPEndPoint RemoteEndPoint { get; set; }
        public IPacketHandler PacketHandler { get; set; }
        protected AsyncServer(__ProxyServices service)
        {
            Service = service;
        }
        private bool IsPortAvailable(int port)
        {
            try
            {
                using (var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp))
                {
                    socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                    socket.Bind(new IPEndPoint(IPAddress.Loopback, port));
                    return true; // Port kullanılabilir
                }
            }
            catch (SocketException)
            {
                return false; // Port kullanımda
            }
        }

        public async Task Start()
        {
            try
            {
                // defines a binding endpoint
                var bindEndPoint = new IPEndPoint(IPAddress.Parse(Service.BindIP), Service.BindPort);
                RemoteEndPoint = new IPEndPoint(IPAddress.Parse(Service.RemoteIP), Service.RemotePort);

                _tcpServer = new TcpListener(bindEndPoint);
                _tcpServer.Start();

                Log.Information("{0}/{1}", Service.Name,
                    Service.ServerType);
                var color = ConsoleColor.White;
                if (Service.ServerType.ToString().Contains("Download")) color = ConsoleColor.Cyan;
                else if (Service.ServerType.ToString().Contains("Gateway")) color = ConsoleColor.Green;
                else if (Service.ServerType.ToString().Contains("Agent")) color = ConsoleColor.Magenta;
                //ServerManager.ServerStatusLog.Add(($"{Service.Name}/{Service.ServerType}", color));
                //Log.Information("{0} - Setting up Socket..", Service.Name);
                Log.Information("{0}/{1}:{2}/{3}:{4}", Service.Name,
                    Service.BindIP, Service.BindPort,
                    Service.RemoteIP, Service.RemotePort);
                //ServerManager.ServerStatusLog.Add(($"{Service.Name}/\"{Service.BindIP}\":{Service.BindPort}/\"{Service.RemoteIP}\":{Service.RemotePort}", color));


                Started = true;
                // accepts client connections
                while (!Exit)
                {
                    await _tcpServer.AcceptTcpClientAsync().ContinueWith(OnAccept, TaskScheduler.Default);
                    await Task.Delay(3);
                }
            }
            catch (Exception ex)
            {
                Log.Warning($"Asyncserver + {ex.Message.ToString()}");
            }

        }
        public void Stop()
        {
            try
            {
                _tcpServer?.Stop();
                Started = false;
                Exit = true;
            }
            catch (Exception ex)
            {
                //Log.Warning($"Error stopping server for UserID = {Service.UserID}: {ex.Message}");
            }
        }
        public virtual void Dispose()
        {
            Exit = true;
            _tcpServer?.Stop();
        }
        public async Task OnAccept(Task<TcpClient> task)
        {

            var tcpClient = await task;
            var clientSession = new Session(tcpClient, this);
            AddSession(clientSession);
            await clientSession.Start();
        }

        public virtual void RemoveSession(ISession session)
        {
        }

        public virtual void AddSession(ISession session)
        {

        }


        public async Task<int> GetHWIDCount(string hwid)
        {
            int count = 0;
            foreach (var x in ServerManager.AgentSessions)
            {
                if (x.SessionData.Hwid == hwid)
                    count++;
            }
            return count;
        }

    }
}
