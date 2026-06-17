using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using JTGuard.AsyncServerManager;
using JTGuard.Database.Models;
using JTGuard.Database;
using JTGuard.Helpers;
using JTGuard.Server.DownloadServer;
using JTGuard.Server;
using JTGuard.SessionManager;
using Microsoft.Data.SqlClient;
using SilkroadSecurityAPI;
using Dapper;
using Serilog;
using static System.Collections.Specialized.BitVector32;

namespace JTGuard.ServerManagers;
public static class ServerManager
{
    public static List<IAsyncServer> Servers { get; set; }
    public static HashSet<ISession> AgentSessions { get; set; }
    public static HashSet<ISession> DownloadSessions { get; set; }
    public static HashSet<ISession> GatewaySessions { get; set; }
    public static string ConnectionStringShardDB { get; set; } = null!;
    public static DelayedJobManager g_DelayedJobMgr = new DelayedJobManager();
    public static List<(string Message, ConsoleColor Color)> ServerStatusLog { get; set; } = new List<(string, ConsoleColor)>();
    public static async Task<int> GetIPCount(string hwid)
    {
        int count = 0;
        if (AgentSessions != null)
        {
            foreach (var x in AgentSessions)
            {
                if (x.ClientIp == hwid && x.SessionData.IsInSafeRegion == false)
                    count++;
            }
        }
        return count;
    }
    public static async Task<int> GetHWIDCount(string hwid)
    {
        int count = 0;
        if (AgentSessions != null)
        {
            foreach (var x in AgentSessions)
            {
                if (x.SessionData.Hwid == hwid && x.SessionData.IsInSafeRegion == false)
                    count++;
            }
        }
        return count;
    } 
    public static async Task<int> GetHWIDCountFtw(string hwid)
    {
        int count = 0;
        if (AgentSessions != null)
        {
            foreach (var x in AgentSessions)
            {
                if (x.SessionData.Hwid == hwid && (x.SessionData.WorldID >= 2 && x.SessionData.WorldID <= 9))
                    count++;
            }
        }
        return count;
    }
    public static async Task<int> GetHWIDCountTown(string hwid)
    {
        int count = 0;
        if (AgentSessions != null)
        {
            foreach (var x in AgentSessions)
            {
                if (x.SessionData.Hwid == hwid && x.SessionData.IsInSafeRegion)
                    count++;
            }
        }
        return count;
    }
    public static async Task<int> GetArenaSessionCountForHwid(string hwid)
    {
        int count = 0;
        if (AgentSessions != null)
        {
            foreach (var x in AgentSessions)
            {
                //if (x.SessionData.Hwid == hwid && x.SessionData.ArenaRegistered)
                //    count++;
            }
        }
        return count;
    }
    public static async Task<string> GetCharnamebyUniqueId(int UniqueID)
    {
        try
        {
            if (AgentSessions != null && AgentSessions.Any())
            {
                var result = AgentSessions.FirstOrDefault(x => x.SessionData?.UniqueCharId == UniqueID);
                return result?.SessionData?.Charname ?? string.Empty;
            }

            return string.Empty;
        }
        catch (Exception ex)
        {
            return string.Empty;
        }
    }
    public static async Task<int> GetJobHWIDCount(string hwid)
    {
        int count = 0;
        if (AgentSessions != null)
        {
            foreach (var x in AgentSessions)
            {
                if (x.SessionData.Hwid == hwid && x.SessionData.JobType != 4)
                    count++;
            }
        }
        return count;
    }
    public static async Task<int> GetHWIDCountbyWorldID(string hwid, int WorldId)
    {
        int count = 0;
        if (AgentSessions != null)
        {
            foreach (var x in AgentSessions)
            {
                if (x.SessionData.Hwid == hwid && x.SessionData.WorldID == WorldId)
                    count++;
            }
        }
        return count;
    }
    public static async Task<int> GetJobIPCount(string ip)
    {
        int count = 0;
        if (AgentSessions != null)
        {
            foreach (var x in AgentSessions)
            {
                if (x.ClientIp == ip && x.SessionData.JobType != 4)
                    count++;
            }
        }
        return count;
    }
    public async static void InitialServers()
    {
        try
        {
            await _serverSettings.InitServerSettings();
            await RefManager.Initialize();

            DatabaseCommands.InitializeTimer();
            DatabaseCommands.InitializePlannedTimer();
            Scheduler.InitializeSchedulerTimer();


            //// await RankManager.ReLoadRanks();
            //RankManager.StartRankTimer();

            g_DelayedJobMgr.Run();
            AgentSessions = new HashSet<ISession>();
            DownloadSessions = new HashSet<ISession>();
            GatewaySessions = new HashSet<ISession>();

            Servers = new List<IAsyncServer>();

            using (var connection = new SqlConnection(Program.Connectionstring))
            {
                await connection.OpenAsync();
                var result1 = await connection.QueryAsync<__ProxyServices>($"SELECT * FROM {Program.ProxyDb}..__ProxyServices");
                if (result1 != null)
                {
                    foreach (var service in result1)
                    {
                        AddServer(service);
                    }
                }
            }
            var thread = new Thread(TrackServerConnections) { IsBackground = true };
            thread.Start();
            Start(true);


            using (var connection = new SqlConnection(Program.Connectionstring))
            {
                await connection.OpenAsync();
                string query = $"EXEC _FilterStartup";

                using (var command = new SqlCommand(query, connection))
                {
                    await command.ExecuteNonQueryAsync();
                }
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("VSRO FILTER: Ket Noi Thanh Cong.!");
                Console.ResetColor();
            }
        }
        catch (Exception EX)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine(EX.Message.ToString() + "Ket noi that bai..can setting lai.!");
            Console.ResetColor();
        }
    }

    public static async Task sendNotice(ISession session, NoticeType type, string Text)
    {
        await Task.Run(() =>
        {
            Packet stMsg = new Packet(0x168A);
            stMsg.WriteUInt8(type);
            stMsg.WriteUnicode(Text);
            session.SendToClient(stMsg);
        });
    }
    public async static Task BroadcastPacket(Packet packet, ServerType serverType = ServerType.AgentServer, bool clientIsReady = true)
    {
        await Task.Run(() =>
        {
            if (AgentSessions != null)
            {
                foreach (var session in AgentSessions)
                {
                    if (session != null)
                    {
                        session.SendToClient(packet);
                    }

                }
            }

        });
    }
    public static async Task BroadcastPacketToCharName(string CharName, Packet packet, bool clientIsReady = true)
    {
        await Task.Run(() =>
        {
            if (AgentSessions != null)
            {
                foreach (var targetSession in AgentSessions)
                {
                    if (clientIsReady && !targetSession.CharacterGameReady)
                    {
                        continue;
                    }

                    if (targetSession.SessionData.Charname == CharName)
                    {
                        targetSession.SendToClient(packet);
                    }
                }
            }

        });
    }
    public static async Task BroadcastPacketbyWorldID(int WorldID, Packet packet, bool clientIsReady = true)
    {
        await Task.Run(() =>
        {
            if (AgentSessions != null)
            {
                foreach (var targetSession in AgentSessions)
                {
                    if (clientIsReady && !targetSession.CharacterGameReady)
                    {
                        continue;
                    }

                    if (targetSession.SessionData.WorldID == WorldID)
                    {
                        targetSession.SendToClient(packet);
                    }
                }
            }

        });
    }
    public static async Task BroadcastPacketbyRegionID(int Region, Packet packet, bool clientIsReady = true)
    {
        await Task.Run(() =>
        {
            if (AgentSessions != null)
            {
                foreach (var targetSession in AgentSessions)
                {
                    if (clientIsReady && !targetSession.CharacterGameReady)
                    {
                        continue;
                    }

                    if (targetSession.SessionData.LatestRegion == Region)
                    {
                        targetSession.SendToClient(packet);
                    }
                }
            }

        });
    }
    private static void TrackServerConnections()
    {
        while (true)
        {
            var gatewayCount = GatewaySessions.Count;
            var agentCount = AgentSessions.Count;
            var downloadCount = DownloadSessions.Count;

            Console.Title = $"[VSRO FILTER | Gateway: {gatewayCount} | Agent: {agentCount} | Download: {downloadCount}]";
            Thread.Sleep(1000); // 1 saniye bekle
        }
    }

    public static void AddServer(__ProxyServices service)
    {
        switch (service.ServerType)
        {
            case ServerType.GatewayServer:
                var gatewayServer = new GatewayServer(service);
                Servers.Add(gatewayServer);
                break;
            case ServerType.DownloadServer:
                var downloadServer = new DownloadServer(service);
                Servers.Add(downloadServer);
                break;
            case ServerType.AgentServer:
                var agentServer = new AgentServer(service);
                Servers.Add(agentServer);
                break;
            case ServerType.None:
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
    }

    public static void Dispose()
    {
        if (Servers != null)
        {
            foreach (var asyncServer in Servers)
            {
                asyncServer.Dispose();
            }
        }

        Servers = null;
    }
    public static void Stop(__ProxyServices service)
    {
        IAsyncServer temp = null;
        foreach (var asyncServer in Servers.Where(asyncServer => asyncServer.Service.Equals(service)))
        {
            temp = asyncServer;
        }

        if (temp == null)
        {
            return;
        }

        temp.Dispose();
        Servers.Remove(temp);
    }
    public static void Start()
    {
        Start(false);
    }

    public static void Start(bool firstStart)
    {
        foreach (var asyncServer in Servers.Where(asyncServer =>
                     (firstStart && asyncServer.Service.AutoStart) || !firstStart))
        {
            asyncServer.Start();
        }
    }

    public static void Start(string name)
    {
        Start(name, false);
    }

    public static void Start(string name, bool firstStart)
    {
        //foreach (var asyncServer in Servers
        //             .Where(asyncServer => asyncServer.Service.Name.ToLower().Equals(name.ToLower()))
        //             .Where(asyncServer => (firstStart && asyncServer.Service.AutoStart) || !firstStart))
        //{
        //    asyncServer.Start();
        //}
    }

    public static void Start(__ProxyServices service)
    {
        Start(service, false);
    }

    public static void Start(__ProxyServices service, bool firstStart)
    {
        foreach (var asyncServer in Servers.Where(asyncServer => asyncServer.Service.Equals(service))
                     .Where(asyncServer => (firstStart && asyncServer.Service.AutoStart) || !firstStart))
        {
            asyncServer.Start();
        }
    }
}