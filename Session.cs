using JTGuard.AsyncServerManager;
using JTGuard.Helpers;
using JTGuard.PacketHandlerManager;
using Microsoft.Data.SqlClient;
using Serilog;
using SilkroadSecurityAPI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using static System.Collections.Specialized.BitVector32;

namespace JTGuard.SessionManager
{
    public sealed class Session : ISession
    {
        private readonly byte[] _clientBuffer = new byte[4096];
        private readonly Security _clientSecurity = new();

        private readonly byte[] _serverBuffer = new byte[4096];
        private readonly Security _serverSecurity = new();
        private TcpClient _clientTcpClient;
        private bool _exit;
        private TcpClient _serverTcpClient;
        private readonly bool _isTryCatchDebug;
        public Session(TcpClient clientTcpClient, IAsyncServer asyncServer)
        {
            AsyncServer = asyncServer;
            SessionData = new SessionData();
            _clientTcpClient = clientTcpClient;

            // generates a "unique" id from the address and port hashcode and safes ip
            if (!(_clientTcpClient.Client.RemoteEndPoint is IPEndPoint ep)) return;
            ClientGuid = Guid.NewGuid();
            ClientIp = ep.Address.ToString();
            //Log.Warning($"{ClientIp}");

        }

        public IAsyncServer AsyncServer { get; init; }
        public ISessionData SessionData { get; init; }

        public Guid ClientGuid { get; set; }
        public string ClientIp { get; set; }
        public int ConnectedServerID { get; set; }
        public bool SecondaryCodeEntered { get; set; } = false;
        public int LatestItemPlus { get; set; } = -1;
        public int LatestPlusItemID { get; set; } = -1;
        public Packet TempPacket { get; set; }
   
        public void Stop()
        {
            Stop("Unknown reason");
        }

        public void Stop(string reason)
        {
   
            // double socket close prevention
            if (_exit) return;
            _exit = true;
            Task.Run(() =>
            {

                using (var connection = new SqlConnection(Program.Connectionstring))
                {
                    connection.OpenAsync();
                    if (this.SessionData.IsInParty)
                    {
                        string query = $"IF EXISTS (Select 1 from _PartyData with (nolock) where CharID = {this.SessionData.Charid}) BEGIN DELETE FROM _PartyData where CharID = {this.SessionData.Charid} END";

                        using (var command = new SqlCommand(query, connection))
                        {
                            command.ExecuteNonQuery();
                        }
                    }
                    string query2 = $"UPDATE _HwidList set Active=0 where CharID = {this.SessionData.Charid}";
                    using (var command = new SqlCommand(query2, connection))
                    {
                        command.ExecuteNonQuery();
                    }
                }

            });
        
            // removes the session from the session list - the function has a contains check
            AsyncServer.RemoveSession(this);

            _clientTcpClient?.Close();
            _clientTcpClient = null;
            _serverTcpClient?.Close();
            _serverTcpClient = null;

        }

        public async Task SendToClient(Packet packet)
        {
            if (_clientTcpClient == null || _serverTcpClient == null || _exit)
                return;

            try
            {
                _clientSecurity.Send(packet);
                // probably not needed tho since we're in a permanent circle anyways
                // might be the reason login and so on is FUCKING slow
                await TransferToClient();
            }
            catch (Exception)
            {
                Stop("send to client");
            }
        }

        public async Task SendToServer(Packet packet)
        {
            if (_clientTcpClient == null || _serverTcpClient == null || _exit)
                return;

            try
            {
                _serverSecurity.Send(packet);
                // probably not needed tho since we're in a permanent circle anyways
                // might be the reason login and so on is FUCKING slow
                await TransferToServer();
            }
            catch (Exception)
            {
                Stop("send to server");
            }
        }

        public async Task SendNotice(string message)
        {
            var notice = new Packet(0x3026, false, false);
            notice.WriteByte(7);
            notice.WriteAscii(message);
            await SendToClient(notice);
        }

        public async Task Start()
        {

            _clientSecurity.GenerateSecurity(true, true, true);
            // creates a new server socket and connects it according to the remote addr. and port 
            //_serverTcpClient = new TcpClient(new IPEndPoint(IPAddress.Parse("78.135.85.104"), 0));
            _serverTcpClient = new TcpClient();
            try
            {

                await _serverTcpClient.ConnectAsync(AsyncServer.RemoteEndPoint.Address, AsyncServer.RemoteEndPoint.Port);

            }
            catch
            {
                AsyncServer.RemoveSession(this);
            }

            // Just making sure to disconnect clients that have fucked up
            _ = Task.Factory.StartNew(() =>
            {
                Thread.Sleep(500);
                if (_serverTcpClient is not { Connected: true } || _clientTcpClient is not { Connected: true })
                    Stop("500 ms");

                return Task.CompletedTask;
            });

            // starts receiving loop from server + client - if a destroy was called the loop brakes
            _ = Task.Factory.StartNew(async () =>
            {
                while (!_exit)
                    await DoReceiveFromServer();

                _serverTcpClient?.Close();
                _serverTcpClient = null;
            }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);

            _ = Task.Factory.StartNew(async () =>
            {
                while (!_exit)
                    await DoReceiveFromClient();

                _clientTcpClient?.Close();
                _clientTcpClient = null;
            }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        }

        private static readonly Dictionary<string, FloodInfo> _ipFloodMap = new();

        private class FloodInfo
        {
            public int PacketCount = 0;
            public DateTime FirstSeen = DateTime.Now;
        }

        private async Task DoReceiveFromClient()
        {
            try
            {
                var clientBufferMemory = new Memory<byte>(_clientBuffer);
                var recvCount = await _clientTcpClient.GetStream().ReadAsync(clientBufferMemory);

                if (recvCount == 0)
                {
                    Stop("receive count 0");
                    return;
                }

                _clientSecurity.Recv(_clientBuffer, 0, recvCount);
                var receivedPackets = _clientSecurity.TransferIncoming();

                if (receivedPackets == null)
                {
                    await TransferToServer();
                    return;
                }

                foreach (var packet in receivedPackets)
                {
                    if (packet.Opcode == 0x9000 || packet.Opcode == 0x5000 || packet.Opcode == 0x2001)
                        continue;

                    //_packetCount++;

                    //var currentTime = (DateTime.Now - _lastPacketReset).TotalSeconds;
                    //if (currentTime >= 1)
                    //{
                    //    if (_packetCount > 10)
                    //    {
                    //        Stop("byte limit");
                    //        return;
                    //    }

                    //    _packetCount = 0;
                    //    _lastPacketReset = DateTime.Now;
                    //}

                    #region Flood Protection
                    if (CharScreen)
                    {
                        var ip = ((IPEndPoint)_clientTcpClient.Client.RemoteEndPoint).Address.ToString();
                        if (!_ipFloodMap.TryGetValue(ip, out var floodInfo))
                        {
                            floodInfo = new FloodInfo();
                            _ipFloodMap[ip] = floodInfo;
                        }

                        floodInfo.PacketCount++;
                        var elapsed = (DateTime.Now - floodInfo.FirstSeen).TotalSeconds;

                        if (floodInfo.PacketCount > 5 && elapsed < 3)
                        {
                            Log.Information($"Kicked for byte limit {this.ClientIp}");
                            _ipFloodMap.Remove(ip);
                            Stop($"Flood detected from {ip}");


                            return;
                        }

                        if (elapsed >= 3)
                        {
                            floodInfo.PacketCount = 0;
                            floodInfo.FirstSeen = DateTime.Now;
                        }
                    }
                    #endregion

                    #region Packet Size Check

                    PacketLength = packet.GetBytes().Length;
                    var lastCheckDiff = (DateTime.Now - _lastPacketReset).TotalSeconds;
                    var maxBytesPerTime = lastCheckDiff * 2048;

                    if (_packetSize > maxBytesPerTime && lastCheckDiff > 2.0)
                    {
                        Stop("byte limit");
                        return;
                    }
                    else if (lastCheckDiff > 1)
                    {
                        _lastPacketReset = DateTime.Now;
                        _packetSize = 0;
                    }

                    #endregion

                    PacketResult packetResult;
                    if (_isTryCatchDebug)
                    {
                        try
                        {
                            packetResult = await AsyncServer.PacketHandler.HandleClient(packet, this);
                        }
                        catch (Exception e)
                        {
                            Log.Warning(e.Message);
                            packetResult = new PacketResult(PacketResultType.Block);
                        }
                    }
                    else
                    {
                        packetResult = await AsyncServer.PacketHandler.HandleClient(packet, this);
                    }

                    switch (packetResult.PacketResultType)
                    {
                        case PacketResultType.Override:
                            _serverSecurity.Send(packetResult.OverridePacket);
                            break;
                        case PacketResultType.Block:
                            break;
                        case PacketResultType.Disconnect:
                            Stop("receive from client disconnect");
                            break;
                        case PacketResultType.Nothing:
                            _serverSecurity.Send(packet);
                            break;
                        default:
                            throw new ArgumentOutOfRangeException();
                    }
                }

                await TransferToServer();
            }
            catch (Exception e)
            {
                Stop("receive from client catch " + e?.Message + "\n" + e?.InnerException?.Message);
            }
        }

        private async Task DoReceiveFromServer()
        {
            try
            {
                // receive stuff
                var serverBufferMemory = new Memory<byte>(_serverBuffer);
                var recvCount = await _serverTcpClient.GetStream().ReadAsync(serverBufferMemory);
                if (recvCount == 0)
                {
                    Stop("receive from server disconnect");
                    return;
                }

                // starts receiving again
                _serverSecurity.Recv(_serverBuffer, 0, recvCount);

                // transfers the incoming packets to a list
                var receivedPackets = _serverSecurity.TransferIncoming();

                // if there are no packets start receiving again
                if (receivedPackets == null)
                {
                    await TransferToClient();
                    return;
                }

                // loop through all received packets
                foreach (var packet in receivedPackets)
                {
                    //Log.Warning(2, "Opcode:{Iwa0x" + packet.Opcode.ToString("X") + "}");
                    // ignore handshake
                    if (packet.Opcode == 0x5000 || packet.Opcode == 0x9000)
                        continue;
                    // debug
                    //WriteLine(1, $"Server Packet {packet.Opcode.ToString("X")}");
                    PacketResult packetResult;
                    if (_isTryCatchDebug)
                    {
                        try
                        {
                            packetResult = await AsyncServer.PacketHandler.HandleServer(packet, this);
                        }
                        catch (Exception e)
                        {
                            Log.Warning(e.Message.ToString());
                            packetResult = new PacketResult(PacketResultType.Block);
                        }
                    }
                    else
                    {
                        packetResult = await AsyncServer.PacketHandler.HandleServer(packet, this);
                    }

                    switch (packetResult.PacketResultType)
                    {
                        case PacketResultType.Override:
                            _clientSecurity.Send(packetResult.OverridePacket);
                            break;
                        case PacketResultType.Block:
                            break;
                        case PacketResultType.Disconnect:
                            Stop("receive from server disconnect");
                            break;
                        case PacketResultType.Nothing:
                            _clientSecurity.Send(packet);
                            break;
                        default:
                            throw new ArgumentOutOfRangeException();
                    }
                }

                // transfers packets to the client and starts receiving from server again
                await TransferToClient();
            }
            catch (Exception e)
            {
                Stop("receive from server catch " + e.Message + "\n" + e.InnerException?.Message);
            }
        }

        private async Task TransferToClient()
        {
            if (_exit) return;
            try
            {
                var kvp = _clientSecurity.TransferOutgoing();

                if (kvp == null) return;

                foreach (var t in kvp)
                    //transfers the client packets to the client
                    await _clientTcpClient.GetStream().WriteAsync(t.Key.Buffer, 0, t.Key.Buffer.Length);
            }
            catch (Exception)
            {
                Stop("transfer to client catch");
            }
        }

        private async Task TransferToServer()
        {
            //if (_exit) return;

            try
            {
                var kvp = _serverSecurity.TransferOutgoing();
                if (kvp == null) return;
                foreach (var t in kvp)
                {
                    if (t.Key == null || t.Key.Buffer == null)
                    {
                        Log.Warning("Key or Buffer is null");
                        continue;
                    }
                    _packetSize += t.Key.Buffer.Length;
                    //transfers the server packets to the server
                    if (_serverTcpClient?.GetStream() != null)
                    {
                        await _serverTcpClient.GetStream().WriteAsync(t.Key.Buffer, 0, t.Key.Buffer.Length);
                    }
                    else
                    {
                        Log.Warning("_serverTcpClient or its stream is null");
                    }
                }
            }
            catch (Exception ex)
            {
                Stop("transfer to server catch");
                Log.Warning(ex.Message.ToString());
            }
        }



        #region Features

        //public ITimerManager TimerManager { get; set; }
        //public ICountdownManager CountdownManager { get; set; }
        //public ICharInfo CharInfo { get; init; }
        public string PlayerUserID { get; set; }
        public bool CharacterGameReady { get; set; } = false;
        //public ISessionData SessionData { get; init; }

        #endregion

        #region Protection

        // Packet Modification
        public int PacketLength { get; set; }

        // Packet Flooding
        private int _packetSize;
        private DateTime _lastPacketReset;
        private int _packetCount;

        // timer
        public DateTime LastPing { get; set; } = DateTime.Now;

        // False Packets
        public bool CharnameSent { get; set; } = false;
        public bool CharScreen { get; set; } = false;
        public bool UserLoggedIn { get; set; } = false;

        #endregion

    }
}
