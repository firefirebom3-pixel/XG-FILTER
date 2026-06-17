using Dapper;
using JTGuard.Database.Models;
using JTGuard.Database.ModelsEvents;
using JTGuard.Database.RankModels;
using JTGuard.Helpers;
using JTGuard.PacketHandlerManager;
using JTGuard.Server;
using JTGuard.ServerManagers;
using JTGuard.SessionManager;
using Microsoft.Data.SqlClient;
using Serilog;
using SilkroadSecurityAPI;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.NetworkInformation;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Threading.Tasks;
using System.Timers;
using static System.Collections.Specialized.BitVector32;
using static System.Runtime.InteropServices.JavaScript.JSType;
using Timer = System.Timers.Timer;

namespace JTGuard.Database
{
    public static class DatabaseCommands
    {

        public static string FormatNumber(long num)
        {
            if (num >= 100000000)
            {
                return (num / 1000000D).ToString("0.#M");
            }
            if (num >= 1000000)
            {
                return (num / 1000000D).ToString("0.##M");
            }
            if (num >= 100000)
            {
                return (num / 1000D).ToString("0.#k");
            }
            if (num >= 10000)
            {
                return (num / 1000D).ToString("0.##k");
            }

            return num.ToString("#,0");
        }

        private static Timer _commandTimer;
        public static void InitializeTimer()
        {
            _commandTimer = new Timer(500);
            _commandTimer.Elapsed += OnTimerTick;
            _commandTimer.AutoReset = true;
            _commandTimer.Enabled = true;
        }
        public static System.Timers.Timer timers;
        public static async void OnTimerTick(object sender, ElapsedEventArgs e)
        {
            await ProcessCommands(); // Planlanmış komutları çalıştır
        }
        public static async void UpdateTimers(object state)
        {
            // CreatedTimerListWorldID koleksiyonunu kontrol et
            foreach (var key in ActionManager.CreatedTimerListWorldID.Keys)
            {
                if (ActionManager.CreatedTimerListWorldID.TryGetValue(key, out int remainingTime))
                {
                    remainingTime -= 1000; // 1 saniye eksilt
                    if (remainingTime <= 0)
                    {
                        ActionManager.CreatedTimerListWorldID.TryRemove(key, out _); // Süresi dolanları kaldır
                        Packet timer = new Packet(0x220A);
                        timer.WriteUInt8(1);
                        await ServerManager.BroadcastPacketbyWorldID(key, timer);
                    }
                    else
                    {
                        ActionManager.CreatedTimerListWorldID[key] = remainingTime;
                    }
                }
            }
        }
        public static async Task ProcessCommands()
        {
            try
            {
                DateTime currentTime = DateTime.Now;

                using (SqlConnection sharedConnection = new SqlConnection(Program.Connectionstring))
                {
                    await sharedConnection.OpenAsync();
                    var pendingCommands = await sharedConnection.QueryAsync<_AsyncFilterCommands>("SELECT * FROM _AsyncFilterCommands WHERE Status = 1");

                    foreach (var command in pendingCommands)
                    {
                        try
                        {
                            int CommandID = command.CommandID;
                            int ID = command.ID;
                            if (command.Status == 1)
                            {
                                if (CommandID == 1)
                                {
                                    if (command.Data1 != null)
                                    {
                                        if (ServerManager.AgentSessions != null)
                                        {
                                            var session = ServerManager.AgentSessions.FirstOrDefault(x => x.SessionData.Charname == command.Data1);
                                            if (session != null)
                                            {
                                                session.Stop();
                                                ServerManager.AgentSessions.Remove(session);
                                            }
                                        }
                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                } // tested
                                else if (CommandID == 2)
                                {
                                    if (ServerManager.AgentSessions != null)
                                    {
                                        foreach (var line in ServerManager.AgentSessions.ToList())
                                        {
                                            line.Stop();
                                            ServerManager.AgentSessions.Remove(line);
                                        }
                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                } // tested
                                else if (CommandID == 3)
                                {
                                    if (command.Data1 != null && command.Data2 != null && command.Data3 != null)
                                    {
                                        if (byte.TryParse(command.Data2, out byte type))
                                        {
                                            if (command.Data1.ToLower().Contains("sendall"))
                                            {
                                                Packet Notice = new Packet(0x168A);
                                                Notice.WriteUInt8(type);
                                                Notice.WriteUnicode(command.Data3);// Message
                                                await ServerManager.BroadcastPacket(Notice);
                                            }
                                            else if (command.Data1.ToLower().Contains("sendchar") && command.Data4 != null)
                                            {
                                                if (command.Data4.Length > 0)
                                                {
                                                    Packet Notice = new Packet(0x168A);
                                                    Notice.WriteUInt8(type);
                                                    Notice.WriteUnicode(command.Data3);// Message
                                                    if (command.Data4 != null)
                                                    {
                                                        await ServerManager.BroadcastPacketToCharName(command.Data4, Notice);
                                                    }
                                                }
                                            }
                                        }
                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                } // tested
                                else if (CommandID == 4)
                                {
                                    if (command.Data1 != null && command.Data2 != null)
                                    {
                                        if (int.TryParse(command.Data1, out int charid) && byte.TryParse(command.Data2, out byte titleid))
                                        {
                                            var session = ServerManager.AgentSessions?.FirstOrDefault(x => x.SessionData.Charid == charid);

                                            if (session != null)
                                            {
                                                if (!session.SessionData.CharTitles.Contains(titleid))
                                                {
                                                    session.SessionData.CharTitles.Add(titleid);
                                                    Packet Title = new Packet(0x168B);
                                                    Title.WriteUInt8(titleid);
                                                    if (session.SessionData.CHChar)
                                                    {
                                                        Title.WriteAscii(RefManager.RefHwan[titleid].Title_CH70);
                                                    }
                                                    if (session.SessionData.EUChar)
                                                    {
                                                        Title.WriteAscii(RefManager.RefHwan[titleid].Title_EU70);
                                                    }
                                                    await session.SendToClient(Title);
                                                }
                                            }
                                        }
                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                }  // tested
                                else if (CommandID == 5)
                                {
                                    if (command.Data1 != null && command.Data2 != null && command.Data3 != null && command.Data4 != null)
                                    {
                                        if (int.TryParse(command.Data1, out int charid) && int.TryParse(command.Data4, out int ColorDBID))
                                        {
                                            var session = ServerManager.AgentSessions?.FirstOrDefault(x => x.SessionData.Charid == charid);

                                            if (session != null)
                                            {
                                                if (!session.SessionData.CharacterTitleColors.ContainsKey(ColorDBID))
                                                {
                                                    var titlec = new _CharacterTitleManagerColor
                                                    {
                                                        CharID = session.SessionData.Charid,
                                                        ColorName = command.Data2,
                                                        ColorCode = command.Data3,
                                                    };

                                                    session.SessionData.CharacterTitleColors.TryAdd(ColorDBID, titlec);

                                                    Packet TitleColors = new Packet(0x168C);
                                                    TitleColors.WriteInt32(ColorDBID);

                                                    TitleColors.WriteAscii(command.Data2);
                                                    int argbInputColor = Int32.Parse(command.Data3.Replace("#", ""), NumberStyles.HexNumber);
                                                    TitleColors.WriteUInt32(argbInputColor);

                                                    await session.SendToClient(TitleColors);
                                                }
                                            }
                                        }
                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                } // tested
                                else if (CommandID == 6)
                                {
                                    if (command.Data1 != null && command.Data2 != null && command.Data3 != null && command.Data4 != null)
                                    {
                                        if (int.TryParse(command.Data1, out int CharID) && int.TryParse(command.Data2, out int IconID)
                                            && byte.TryParse(command.Data3, out byte Side) && int.TryParse(command.Data4, out int DBID))
                                        {
                                            var session = ServerManager.AgentSessions?.FirstOrDefault(x => x.SessionData.Charid == CharID);

                                            if (session != null)
                                            {
                                                if (!session.SessionData.CharacterIcons.ContainsKey(DBID))
                                                {

                                                    var icon = new _CharacterIconManager
                                                    {
                                                        ID = DBID,
                                                        CharID = session.SessionData.Charid,
                                                        IconID = IconID,
                                                        Side = Side,
                                                    };

                                                    session.SessionData.CharacterIcons.TryAdd(IconID, icon);
                                                    Packet IconPacket = new Packet(0x168D);

                                                    IconPacket.WriteInt32(DBID);

                                                    if (RefManager.m_RefIconsMediaPath.ContainsKey(IconID))
                                                    {
                                                        IconPacket.WriteAscii(RefManager.m_RefIconsMediaPath[IconID]);
                                                    }
                                                    else
                                                    {
                                                        IconPacket.WriteAscii("dummy");
                                                    }
                                                    IconPacket.WriteUInt8(Side);
                                                    await session.SendToClient(IconPacket);
                                                }
                                            }

                                        }
                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                }
                                else if (CommandID == 7)
                                {
                                    if (command.Data1 != null && command.Data2 != null)
                                    {
                                        if (int.TryParse(command.Data1, out int CharID) && int.TryParse(command.Data2, out int TitleID))
                                        {
                                            var session = ServerManager.AgentSessions?.FirstOrDefault(x => x.SessionData.Charid == CharID);

                                            if (session != null)
                                            {
                                                if (session.SessionData.State.BodyState != BodyState.Berserk)
                                                {
                                                    Packet stAckMsg = new Packet(0x3501);
                                                    stAckMsg.WriteAscii(Program.GSPacketKey);
                                                    stAckMsg.WriteUInt8(TitleID);
                                                    await session.SendToServer(stAckMsg);
                                                }
                                            }
                                        }

                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                } // tested
                                else if (CommandID == 8)
                                {
                                    if (command.Data1 != null && command.Data2 != null)
                                    {
                                        if (RefManager.m_ActiveTitleColors.ContainsKey(command.Data1))
                                        {
                                            RefManager.m_ActiveTitleColors[command.Data1] = command.Data2;
                                        }
                                        else
                                        {
                                            RefManager.m_ActiveTitleColors.TryAdd(command.Data1, command.Data2);
                                        }

                                        int argbInputColor = Int32.Parse(command.Data2.Replace("#", ""), NumberStyles.HexNumber);

                                        Packet stAckMsg = new Packet(0x170A);
                                        stAckMsg.WriteAscii(command.Data1);
                                        stAckMsg.WriteUInt32(argbInputColor);
                                        await ServerManager.BroadcastPacket(stAckMsg);
                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                } // tested UPDATE TITLE COLOR
                                else if (CommandID == 9) /// REMOVE TITLE COLOR
                                {
                                    if (command.Data1 != null)
                                    {
                                        if (RefManager.m_ActiveTitleColors.ContainsKey(command.Data1))
                                        {
                                            RefManager.m_ActiveTitleColors.Remove(command.Data1);
                                        }
                                        Packet stAckMsg = new Packet(0x170B);
                                        stAckMsg.WriteAscii(command.Data1);
                                        await ServerManager.BroadcastPacket(stAckMsg);
                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                }
                                else if (CommandID == 10) /// UPDATE LEFT CHAR ICON
                                {
                                    if (command.Data1 != null && command.Data2 != null)
                                    {
                                        if (int.TryParse(command.Data2, out int IconID))
                                        {
                                            if (RefManager.m_LeftCharIcons.ContainsKey(command.Data1))
                                            {
                                                RefManager.m_LeftCharIcons[command.Data1] = IconID;
                                            }
                                            else
                                            {
                                                RefManager.m_LeftCharIcons.TryAdd(command.Data1, IconID);
                                            }
                                            Packet stAckMsg = new Packet(0x173F);
                                            stAckMsg.WriteAscii(command.Data1);
                                            stAckMsg.WriteInt32(IconID);
                                            await ServerManager.BroadcastPacket(stAckMsg);
                                        }
                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                }
                                else if (CommandID == 11) /// UPDATE RIGHT CHAR ICON
                                {
                                    if (command.Data1 != null && command.Data2 != null)
                                    {
                                        if (int.TryParse(command.Data2, out int IconID))
                                        {
                                            if (RefManager.m_RightCharIcons.ContainsKey(command.Data1))
                                            {
                                                RefManager.m_RightCharIcons[command.Data1] = IconID;
                                            }
                                            else
                                            {
                                                RefManager.m_RightCharIcons.TryAdd(command.Data1, IconID);
                                            }
                                            Packet stAckMsg = new Packet(0x174B);
                                            stAckMsg.WriteAscii(command.Data1);
                                            stAckMsg.WriteInt32(IconID);
                                            await ServerManager.BroadcastPacket(stAckMsg);
                                        }
                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                }
                                else if (CommandID == 12) /// REMOVE LEFT CHAR ICON
                                {
                                    if (command.Data1 != null)
                                    {

                                        if (RefManager.m_LeftCharIcons.ContainsKey(command.Data1))
                                        {
                                            RefManager.m_LeftCharIcons.Remove(command.Data1);
                                        }
                                        Packet stAckMsg = new Packet(0x174A);
                                        stAckMsg.WriteAscii(command.Data1);
                                        await ServerManager.BroadcastPacket(stAckMsg);
                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                }
                                else if (CommandID == 13) /// REMOVE right CHAR ICON
                                {
                                    if (command.Data1 != null)
                                    {

                                        if (RefManager.m_RightCharIcons.ContainsKey(command.Data1))
                                        {
                                            RefManager.m_RightCharIcons.Remove(command.Data1);
                                        }
                                        Packet stAckMsg = new Packet(0x174E);
                                        stAckMsg.WriteAscii(command.Data1);
                                        await ServerManager.BroadcastPacket(stAckMsg);
                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                }
                                else if (CommandID == 15)
                                {
                                    if (command.Data1 != null && command.Data2 != null)
                                    {
                                        if (byte.TryParse(command.Data2, out byte TitleID))
                                        {
                                            if (RefManager.m_RefTitleNameNew.ContainsKey(TitleID))
                                            {
                                                if (RefManager.m_ActiveTitleNameNew.ContainsKey(command.Data1))
                                                {
                                                    RefManager.m_ActiveTitleNameNew[command.Data1] = TitleID;
                                                }
                                                else
                                                {
                                                    RefManager.m_ActiveTitleNameNew.TryAdd(command.Data1, TitleID);
                                                }
                                                Packet stAckMsg = new Packet(0x202B);
                                                stAckMsg.WriteAscii(command.Data1);
                                                stAckMsg.WriteAscii(RefManager.m_RefTitleNameNew[TitleID]);
                                                await ServerManager.BroadcastPacket(stAckMsg);
                                            }
                                        }


                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                }
                                else if (CommandID == 16) /// REMOVE new title
                                {
                                    if (command.Data1 != null)
                                    {

                                        if (RefManager.m_ActiveTitleNameNew.ContainsKey(command.Data1))
                                        {
                                            RefManager.m_ActiveTitleNameNew.Remove(command.Data1);
                                        }
                                        Packet stAckMsg = new Packet(0x202C);
                                        stAckMsg.WriteAscii(command.Data1);
                                        await ServerManager.BroadcastPacket(stAckMsg);
                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                }
                                else if (CommandID == 17)
                                {
                                    if (command.Data1 != null && command.Data2 != null && command.Data3 != null && command.Data4 != null && command.Data5 != null &&
                                        command.Data6 != null && command.Data7 != null && command.Data8 != null)
                                    {

                                        if (int.TryParse(command.Data1, out int DbID) && int.TryParse(command.Data2, out int CharID) && int.TryParse(command.Data4, out int ItemIdx)
                                            && int.TryParse(command.Data5, out int Quantity) && byte.TryParse(command.Data8, out byte Plus))
                                        {
                                            var session = ServerManager.AgentSessions?.FirstOrDefault(x => x.SessionData.Charid == CharID);
                                            if (session != null)
                                            {
                                                if (!session.SessionData.CharacterChest.ContainsKey(DbID))
                                                {
                                                    var newrow = new _ItemChest();
                                                    newrow.ID = DbID;
                                                    newrow.CharID = CharID;
                                                    newrow.ItemCodeName = command.Data3;
                                                    newrow.ItemID = ItemIdx;
                                                    newrow.Quantity = Quantity;
                                                    newrow.Date = command.Data6;
                                                    newrow.Plus = Plus;

                                                    session.SessionData.CharacterChest.TryAdd(DbID, newrow);

                                                    Packet ach = new Packet(0x203B);
                                                    ach.WriteInt32(DbID);
                                                    ach.WriteInt32(ItemIdx);
                                                    ach.WriteInt32(Quantity);

                                                    ach.WriteAscii(command.Data6 ?? string.Empty);
                                                    ach.WriteAscii(command.Data7 ?? string.Empty);
                                                    ach.WriteUInt8(Plus);
                                                    await session.SendToClient(ach);



                                                }
                                            }
                                        }
                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                }
                                else if (CommandID == 18)
                                {
                                    if (command.Data1 != null && command.Data2 != null)
                                    {
                                        if (int.TryParse(command.Data1, out int GateID) && bool.TryParse(command.Data2, out bool State))
                                        {
                                            //if (ServerManager.eventManager.LiveTeleportManagement.ContainsKey(GateID))
                                            //{
                                            //    ServerManager.eventManager.LiveTeleportManagement[GateID] = State;
                                            //}
                                            //else
                                            //{
                                            //    ServerManager.eventManager.LiveTeleportManagement.TryAdd(GateID, State);
                                            //}
                                        }

                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                }
                                else if (CommandID == 19)
                                {
                                    if (command.Data1 != null && command.Data2 != null)
                                    {
                                        if (int.TryParse(command.Data1, out int RegionID) && bool.TryParse(command.Data2, out bool State))
                                        {
                                            if (ActionManager.m_CanAttackbyregionId.ContainsKey(RegionID))
                                            {
                                                ActionManager.m_CanAttackbyregionId[RegionID] = State;
                                            }
                                            else
                                            {
                                                ActionManager.m_CanAttackbyregionId.TryAdd(RegionID, State);
                                            }
                                        }

                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                }
                                else if (CommandID == 20)
                                {
                                    if (command.Data1 != null && command.Data2 != null)
                                    {
                                        if (int.TryParse(command.Data1, out int WorldID) && bool.TryParse(command.Data2, out bool State))
                                        {
                                            if (ActionManager.m_CanAttackbyWorldId.ContainsKey(WorldID))
                                            {
                                                ActionManager.m_CanAttackbyWorldId[WorldID] = State;
                                            }
                                            else
                                            {
                                                ActionManager.m_CanAttackbyWorldId.TryAdd(WorldID, State);
                                            }
                                        }

                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                }
                                else if (CommandID == 21)
                                {
                                    if (command.Data1 != null && command.Data2 != null)
                                    {
                                        if (int.TryParse(command.Data1, out int TimeMin) && int.TryParse(command.Data2, out int WorldID))
                                        {
                                            Packet pck = new Packet(0x220A);
                                            pck.WriteUInt8(0);
                                            pck.WriteInt32(TimeMin * 1000);

                                            await ServerManager.BroadcastPacketbyWorldID(WorldID, pck);
                                        }
                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                }
                                else if (CommandID == 22)
                                {
                                    if (command.Data1 != null && command.Data2 != null)
                                    {
                                        if (int.TryParse(command.Data1, out int TimeMin) && int.TryParse(command.Data2, out int RegionID))
                                        {
                                            Packet pck = new Packet(0x220A);
                                            pck.WriteUInt8(0);
                                            pck.WriteInt32(TimeMin * 1000);

                                            await ServerManager.BroadcastPacketbyRegionID(RegionID, pck);
                                        }
                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                }
                                else if (CommandID == 23)
                                {
                                    if (command.Data1 != null && command.Data2 != null)
                                    {
                                        if (int.TryParse(command.Data1, out int TimeMin) && int.TryParse(command.Data2, out int WorldID))
                                        {
                                            Packet pck = new Packet(0x220A);
                                            pck.WriteUInt8(0);
                                            pck.WriteInt32(TimeMin * 1000);

                                            await ServerManager.BroadcastPacketbyWorldID(WorldID, pck);

                                            if (ActionManager.CreatedTimerListWorldID.ContainsKey(WorldID))
                                            {
                                                ActionManager.CreatedTimerListWorldID[WorldID] = TimeMin * 1000;
                                            }
                                            else
                                            {
                                                ActionManager.CreatedTimerListWorldID.TryAdd(WorldID, TimeMin * 1000);
                                            }
                                            if (timers == null)
                                            {
                                                timers = new System.Timers.Timer();
                                                timers.Elapsed += (sender, e) => UpdateTimers(null); // Timer tetiklendiğinde UpdateTimers fonksiyonunu çağır
                                                timers.Interval = 1000; // Timer'ı her 1 saniyede bir tetiklemek için interval değerini ayarla
                                                timers.AutoReset = true; // Timer'ın otomatik olarak yeniden başlatılmasını etkinleştir
                                                timers.Start(); // Timer'ı başlat
                                            }
                                        }
                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                }
                                else if (CommandID == 24)
                                {
                                    if (command.Data1 != null && command.Data2 != null)
                                    {
                                        if (int.TryParse(command.Data1, out int TimeMin) && int.TryParse(command.Data2, out int RegionID))
                                        {
                                            Packet pck = new Packet(0x220A);
                                            pck.WriteUInt8(0);
                                            pck.WriteInt32(TimeMin * 1000);

                                            await ServerManager.BroadcastPacketbyRegionID(RegionID, pck);

                                            //if (ServerManager.eventManager.CreatedTimerListRegionID.ContainsKey(RegionID))
                                            //{
                                            //    ServerManager.eventManager.CreatedTimerListRegionID[RegionID] = TimeMin * 1000;
                                            //}
                                            //else
                                            //{
                                            //    ServerManager.eventManager.CreatedTimerListRegionID.TryAdd(RegionID, TimeMin * 1000);
                                            //}
                                            //if (timers == null)
                                            //{
                                            //    timers = new System.Timers.Timer();
                                            //    timers.Elapsed += (sender, e) => UpdateTimers(null); // Timer tetiklendiğinde UpdateTimers fonksiyonunu çağır
                                            //    timers.Interval = 1000; // Timer'ı her 1 saniyede bir tetiklemek için interval değerini ayarla
                                            //    timers.AutoReset = true; // Timer'ın otomatik olarak yeniden başlatılmasını etkinleştir
                                            //    timers.Start(); // Timer'ı başlat
                                            //}
                                        }
                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                }
                                else if (CommandID == 25)
                                {
                                    if (command.Data1 != null && command.Data2 != null)
                                    {
                                        if (int.TryParse(command.Data2, out int WorldID))
                                        {

                                            if (ActionManager.CreatedKillCounterWorldID.ContainsKey(WorldID))
                                            {
                                                ActionManager.CreatedKillCounterWorldID[WorldID] = command.Data1;
                                                Packet pck = new Packet(0x207A);
                                                pck.WriteUInt8(0);
                                                pck.WriteAscii(command.Data1);
                                                await ServerManager.BroadcastPacketbyWorldID(WorldID, pck);

                                                if (ActionManager.KillCounterKillList.Count() > 0)
                                                {
                                                    foreach (var line in ActionManager.KillCounterKillList)
                                                    {
                                                        if (line.Value.WorldID == WorldID)
                                                        {
                                                            ActionManager.KillCounterKillList.TryRemove(line.Value.CharName16, out SCreatedKillCounterKillList s);
                                                        }
                                                    }
                                                }

                                            }
                                            else
                                            {
                                                ActionManager.CreatedKillCounterWorldID.TryAdd(WorldID, command.Data1);
                                                Packet pck = new Packet(0x207A);
                                                pck.WriteUInt8(1);
                                                pck.WriteAscii(command.Data1);
                                                await ServerManager.BroadcastPacketbyWorldID(WorldID, pck);

                                            }
                                        }
                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                }
                                else if (CommandID == 26)
                                {

                                    if (command.Data1 != null && command.Data2 != null && command.Data3 != null)
                                    {
                                        if (int.TryParse(command.Data1, out int WorldID) && int.TryParse(command.Data3, out int Kill))
                                        {
                                            if (ActionManager.CreatedKillCounterWorldID.ContainsKey(WorldID))
                                            {
                                                string Charname = command.Data2;
                                                if (ActionManager.KillCounterKillList.ContainsKey(Charname))
                                                {
                                                    if (ActionManager.KillCounterKillList[Charname].WorldID == WorldID)
                                                    {
                                                        ActionManager.KillCounterKillList[Charname].Kill += Kill;
                                                        var topKillers = ActionManager.KillCounterKillList.Where(x => x.Value.WorldID == WorldID).OrderByDescending(x => x.Value.Kill).Take(5).ToList();


                                                        if (topKillers.Count() > 0)
                                                        {
                                                            Packet counter = new Packet(0x207C);
                                                            counter.WriteUInt8(topKillers.Count());
                                                            foreach (var line in topKillers)
                                                            {
                                                                counter.WriteAscii(line.Value.CharName16);
                                                                counter.WriteInt32(line.Value.Kill);
                                                            }
                                                            await ServerManager.BroadcastPacketbyWorldID(WorldID, counter);
                                                        }

                                                    }
                                                    else
                                                    {
                                                        ActionManager.KillCounterKillList[Charname].WorldID = WorldID;
                                                        ActionManager.KillCounterKillList[Charname].Kill = 1;
                                                        var topKillers = ActionManager.KillCounterKillList.Where(x => x.Value.WorldID == WorldID).OrderByDescending(x => x.Value.Kill).Take(5).ToList();


                                                        if (topKillers.Count() > 0)
                                                        {
                                                            Packet counter = new Packet(0x207C);
                                                            counter.WriteUInt8(topKillers.Count());
                                                            foreach (var line in topKillers)
                                                            {
                                                                counter.WriteAscii(line.Value.CharName16);
                                                                counter.WriteInt32(line.Value.Kill);
                                                            }
                                                            await ServerManager.BroadcastPacketbyWorldID(WorldID, counter);
                                                        }
                                                        if (topKillers.Count() > 0)
                                                        {
                                                            Packet counter = new Packet(0x207C);
                                                            counter.WriteUInt8(topKillers.Count());
                                                            foreach (var line in topKillers)
                                                            {
                                                                counter.WriteAscii(line.Value.CharName16);
                                                                counter.WriteInt32(line.Value.Kill);
                                                            }
                                                            await ServerManager.BroadcastPacketbyWorldID(WorldID, counter);
                                                        }
                                                    }
                                                }
                                                else
                                                {
                                                    var Create = new SCreatedKillCounterKillList();
                                                    Create.WorldID = WorldID;
                                                    Create.CharName16 = Charname;
                                                    Create.Kill = Kill;
                                                    ActionManager.KillCounterKillList.TryAdd(Charname, Create);
                                                    var topKillers = ActionManager.KillCounterKillList.Where(x => x.Value.WorldID == WorldID).OrderByDescending(x => x.Value.Kill).Take(5).ToList();

                                                    if (topKillers.Count() > 0)
                                                    {
                                                        Packet counter = new Packet(0x207C);
                                                        counter.WriteUInt8(topKillers.Count());
                                                        foreach (var line in topKillers)
                                                        {
                                                            counter.WriteAscii(line.Value.CharName16);
                                                            counter.WriteInt32(line.Value.Kill);
                                                        }
                                                        await ServerManager.BroadcastPacketbyWorldID(WorldID, counter);
                                                    }
                                                }
                                            }
                                        }
                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                }
                                else if (CommandID == 27)
                                {

                                    if (command.Data1 != null && command.Data2 != null && command.Data3 != null && command.Data4 != null)
                                    {

                                        if (int.TryParse(command.Data1, out int CharID) && int.TryParse(command.Data2, out int JID) && int.TryParse(command.Data3, out int Silk) && int.TryParse(command.Data4, out int SilkRank))
                                        {
                                            if (RankManager.m_SilkRank.ContainsKey(CharID))
                                            {
                                                RankManager.m_SilkRank[CharID].SilkHistory += Silk;
                                                RankManager.m_SilkRank[CharID].SilkRank = SilkRank;
                                            }
                                            else
                                            {
                                                var srank = new _SilkRank();
                                                srank.CharID = CharID;
                                                srank.JID = JID;
                                                srank.SilkHistory = Silk;
                                                srank.SilkRank = SilkRank;
                                                RankManager.m_SilkRank.TryAdd(CharID, srank);
                                            }

                                            var session = ServerManager.AgentSessions?.FirstOrDefault(x => x.SessionData.Charid == CharID);
                                            if (session != null)
                                            {
                                                Packet packet = new Packet(0x209C);
                                                packet.WriteInt32(RankManager.m_SilkRank[CharID].SilkHistory);
                                                packet.WriteInt32(RankManager.m_SilkRank[CharID].SilkRank);
                                                await session.SendToClient(packet);
                                            }
                                        }
                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                }
                                else if (CommandID == 28)
                                {
                                    if (command.Data1 != null && command.Data2 != null && command.Data3 != null)
                                    {
                                        if (int.TryParse(command.Data1, out int CharID) && byte.TryParse(command.Data3, out byte Type))
                                        {
                                            var session = ServerManager.AgentSessions?.FirstOrDefault(x => x.SessionData.Charid == CharID);

                                            if (session != null)
                                            {
                                                Packet Notice = new Packet(0x168A, false, false);
                                                Notice.WriteUInt8(Type);
                                                Notice.WriteUnicode(command.Data2); // Message
                                                await session.SendToClient(Notice);
                                            }
                                        }
                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                }
                                else if (CommandID == 29)
                                {
                                    if (command.Data1 != null && command.Data2 != null && command.Data3 != null && command.Data4 != null && command.Data5 != null)
                                    {
                                        if (int.TryParse(command.Data1, out int CharID) && int.TryParse(command.Data2, out int RefAchievementID)
                                            && int.TryParse(command.Data3, out int RefAchievementConditionID) && Int64.TryParse(command.Data4, out Int64 Progress)
                                            && byte.TryParse(command.Data5, out byte State))
                                        {
                                            var session = ServerManager.AgentSessions?.FirstOrDefault(x => x.SessionData.Charid == CharID);

                                            if (session != null)
                                            {
                                                if (session.SessionData.CharacterAchievement.ContainsKey(RefAchievementID))
                                                {
                                                    session.SessionData.CharacterAchievement[RefAchievementID].State = State;
                                                    if (session.SessionData.CharacterAchievementCondition.ContainsKey(RefAchievementConditionID))
                                                    {
                                                        int CompleteCount = 0;
                                                        /*if (g_RefDataMgr.m_RefAchiemeventsCondition.find(RefAchievementConditionID) != g_RefDataMgr.m_RefAchiemeventsCondition.end())
                                                        {
                                                            CompleteCount = g_RefDataMgr.m_RefAchiemeventsCondition[RefAchievementConditionID].CompleteCount;
                                                        }
                                                        if (Progress >= CompleteCount)
                                                        {

                                                        }*/
                                                        session.SessionData.CharacterAchievementCondition[RefAchievementConditionID].ProgressCount = Progress;
                                                        Packet pck = new Packet(0x177E);
                                                        pck.WriteInt32(RefAchievementID);
                                                        pck.WriteInt32(RefAchievementConditionID);
                                                        pck.WriteInt64(Progress);
                                                        pck.WriteUInt8(State);
                                                        await session.SendToClient(pck);
                                                    }
                                                }
                                            }
                                        }
                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");

                                }
                                else if (CommandID == 30)
                                {
                                    if (command.Data1 != null)
                                    {
                                        if (int.TryParse(command.Data1, out int WorldID))
                                        {
                                            if (ActionManager.CreatedTeamKillCounterWorldID.ContainsKey(WorldID))
                                            {
                                                Packet pck = new Packet(0x189A);
                                                pck.WriteUInt8(0);
                                                await ServerManager.BroadcastPacketbyWorldID(WorldID, pck);
                                                if (ActionManager.TeamKillCounterKillList.Count() > 0)
                                                {
                                                    foreach (var line in ActionManager.TeamKillCounterKillList)
                                                    {
                                                        if (line.Value.WorldID == WorldID)
                                                        {
                                                            ActionManager.TeamKillCounterKillList.TryRemove(line.Value.CharName16, out SCreatedTeamKillCounterKillList a);
                                                        }
                                                    }
                                                }
                                            }
                                            else
                                            {
                                                ActionManager.CreatedTeamKillCounterWorldID.TryAdd(WorldID, command.Data1);
                                                Packet pck = new Packet(0x189A);
                                                pck.WriteUInt8(1);
                                                await ServerManager.BroadcastPacketbyWorldID(WorldID, pck);

                                            }
                                        }
                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                }
                                else if (CommandID == 31)
                                {
                                    if (command.Data1 != null && command.Data2 != null && command.Data3 != null && command.Data4 != null)
                                    {
                                        if (int.TryParse(command.Data1, out int WorldID) && int.TryParse(command.Data3, out int Kill) && int.TryParse(command.Data4, out int Team))
                                        {
                                            if (ActionManager.CreatedTeamKillCounterWorldID.ContainsKey(WorldID))
                                            {
                                                string Charname = command.Data2;
                                                if (ActionManager.TeamKillCounterKillList.ContainsKey(Charname))
                                                {
                                                    if (ActionManager.TeamKillCounterKillList[Charname].WorldID == WorldID)
                                                    {
                                                        ActionManager.TeamKillCounterKillList[Charname].Kill += Kill;
                                                        // update counter
                                                        var topKillers = ActionManager.TeamKillCounterKillList.Where(x => x.Value.WorldID == WorldID).OrderByDescending(x => x.Value.Kill).Take(5).ToList();


                                                        int redteamkillss = 0;
                                                        int blueteamkillss = 0;
                                                        foreach (var x in topKillers)
                                                        {

                                                            if (x.Value.Team == 1)
                                                            {
                                                                redteamkillss += x.Value.Kill;
                                                            }
                                                            else if (x.Value.Team == 3)
                                                            {
                                                                blueteamkillss += x.Value.Kill;
                                                            }
                                                        }

                                                        if (topKillers.Count() > 0)
                                                        {
                                                            Packet counter = new Packet(0x189B);
                                                            counter.WriteUInt8(topKillers.Count());
                                                            foreach (var line in topKillers)
                                                            {
                                                                counter.WriteAscii(line.Value.CharName16);
                                                                counter.WriteUInt8(line.Value.Team);
                                                                counter.WriteInt32(line.Value.Kill);
                                                                counter.WriteInt32(redteamkillss);
                                                                counter.WriteInt32(blueteamkillss);
                                                            }
                                                            await ServerManager.BroadcastPacketbyWorldID(WorldID, counter);
                                                        }
                                                    }
                                                    else
                                                    {
                                                        ActionManager.TeamKillCounterKillList[Charname].WorldID = WorldID;
                                                        ActionManager.TeamKillCounterKillList[Charname].Kill = Kill;
                                                        // update counter
                                                        var topKillers = ActionManager.TeamKillCounterKillList.Where(x => x.Value.WorldID == WorldID).OrderByDescending(x => x.Value.Kill).Take(5).ToList();


                                                        int redteamkillss = 0;
                                                        int blueteamkillss = 0;
                                                        foreach (var x in topKillers)
                                                        {

                                                            if (x.Value.Team == 1)
                                                            {
                                                                redteamkillss += x.Value.Kill;
                                                            }
                                                            else if (x.Value.Team == 3)
                                                            {
                                                                blueteamkillss += x.Value.Kill;
                                                            }
                                                        }

                                                        if (topKillers.Count() > 0)
                                                        {
                                                            Packet counter = new Packet(0x189B);
                                                            counter.WriteUInt8(topKillers.Count());
                                                            foreach (var line in topKillers)
                                                            {
                                                                counter.WriteAscii(line.Value.CharName16);
                                                                counter.WriteUInt8(line.Value.Team);
                                                                counter.WriteInt32(line.Value.Kill);
                                                                counter.WriteInt32(redteamkillss);
                                                                counter.WriteInt32(blueteamkillss);
                                                            }
                                                            await ServerManager.BroadcastPacketbyWorldID(WorldID, counter);
                                                        }
                                                    }
                                                }
                                                else
                                                {
                                                    var Create = new SCreatedTeamKillCounterKillList();
                                                    Create.WorldID = WorldID;
                                                    Create.CharName16 = Charname;
                                                    Create.Kill = Kill;
                                                    Create.Team = Team;
                                                    ActionManager.TeamKillCounterKillList.TryAdd(Charname, Create);

                                                    var topKillers = ActionManager.TeamKillCounterKillList.Where(x => x.Value.WorldID == WorldID).OrderByDescending(x => x.Value.Kill).Take(5).ToList();

                                                    int redteamkillss = 0;
                                                    int blueteamkillss = 0;
                                                    foreach (var x in topKillers)
                                                    {

                                                        if (x.Value.Team == 1)
                                                        {
                                                            redteamkillss += x.Value.Kill;
                                                        }
                                                        else if (x.Value.Team == 3)
                                                        {
                                                            blueteamkillss += x.Value.Kill;
                                                        }
                                                    }

                                                    if (topKillers.Count() > 0)
                                                    {
                                                        Packet counter = new Packet(0x189B);
                                                        counter.WriteUInt8(topKillers.Count());
                                                        foreach (var line in topKillers)
                                                        {
                                                            counter.WriteAscii(line.Value.CharName16);
                                                            counter.WriteUInt8(line.Value.Team);
                                                            counter.WriteInt32(line.Value.Kill);
                                                            counter.WriteInt32(redteamkillss);
                                                            counter.WriteInt32(blueteamkillss);
                                                        }
                                                        await ServerManager.BroadcastPacketbyWorldID(WorldID, counter);
                                                    }
                                                }
                                            }
                                        }
                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                }
                                else if (CommandID == 32)
                                {
                                    if (command.Data1 != null)
                                    {
                                        if (int.TryParse(command.Data1, out int WorldID))
                                        {
                                            if (ActionManager.CreatedJobKillCounterWorldID.ContainsKey(WorldID))
                                            {
                                                Packet pck = new Packet(0x189C);
                                                pck.WriteUInt8(0);
                                                await ServerManager.BroadcastPacketbyWorldID(WorldID, pck);
                                                if (ActionManager.CreatedJobKillCounterWorldID.Count() > 0)
                                                {
                                                    foreach (var line in ActionManager.JobKillCounterWorldID)
                                                    {
                                                        if (line.Value.WorldID == WorldID)
                                                        {
                                                            ActionManager.JobKillCounterWorldID.TryRemove(line.Value.CharName16, out SCreatedJobKillCounterKillList a);
                                                        }
                                                    }
                                                }
                                            }
                                            else
                                            {
                                                ActionManager.CreatedJobKillCounterWorldID.TryAdd(WorldID, command.Data1);
                                                Packet pck = new Packet(0x189C);
                                                pck.WriteUInt8(1);
                                                await ServerManager.BroadcastPacketbyWorldID(WorldID, pck);

                                            }
                                        }
                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                }
                                else if (CommandID == 33)
                                {
                                    if (command.Data1 != null && command.Data2 != null && command.Data3 != null && command.Data4 != null)
                                    {
                                        if (int.TryParse(command.Data1, out int WorldID) && int.TryParse(command.Data3, out int Kill) && int.TryParse(command.Data4, out int Team))
                                        {
                                            if (ActionManager.CreatedJobKillCounterWorldID.ContainsKey(WorldID))
                                            {
                                                string Charname = command.Data2;
                                                if (ActionManager.JobKillCounterWorldID.ContainsKey(Charname))
                                                {
                                                    if (ActionManager.JobKillCounterWorldID[Charname].WorldID == WorldID)
                                                    {
                                                        ActionManager.JobKillCounterWorldID[Charname].Kill += Kill;
                                                        // update counter
                                                        var topKillers = ActionManager.JobKillCounterWorldID.Where(x => x.Value.WorldID == WorldID).OrderByDescending(x => x.Value.Kill).Take(5).ToList();


                                                        int redteamkillss = 0;
                                                        int blueteamkillss = 0;
                                                        foreach (var x in topKillers)
                                                        {

                                                            if (x.Value.Team == 1)
                                                            {
                                                                redteamkillss += x.Value.Kill;
                                                            }
                                                            else if (x.Value.Team == 3)
                                                            {
                                                                blueteamkillss += x.Value.Kill;
                                                            }
                                                        }

                                                        if (topKillers.Count() > 0)
                                                        {
                                                            Packet counter = new Packet(0x189D);
                                                            counter.WriteUInt8(topKillers.Count());
                                                            foreach (var line in topKillers)
                                                            {
                                                                counter.WriteAscii(line.Value.CharName16);
                                                                counter.WriteUInt8(line.Value.Team);
                                                                counter.WriteInt32(line.Value.Kill);
                                                                counter.WriteInt32(redteamkillss);
                                                                counter.WriteInt32(blueteamkillss);
                                                            }
                                                            await ServerManager.BroadcastPacketbyWorldID(WorldID, counter);
                                                        }
                                                    }
                                                    else
                                                    {
                                                        ActionManager.JobKillCounterWorldID[Charname].WorldID = WorldID;
                                                        ActionManager.JobKillCounterWorldID[Charname].Kill = Kill;
                                                        // update counter
                                                        var topKillers = ActionManager.JobKillCounterWorldID.Where(x => x.Value.WorldID == WorldID).OrderByDescending(x => x.Value.Kill).Take(5).ToList();


                                                        int redteamkillss = 0;
                                                        int blueteamkillss = 0;
                                                        foreach (var x in topKillers)
                                                        {

                                                            if (x.Value.Team == 1)
                                                            {
                                                                redteamkillss += x.Value.Kill;
                                                            }
                                                            else if (x.Value.Team == 3)
                                                            {
                                                                blueteamkillss += x.Value.Kill;
                                                            }
                                                        }

                                                        if (topKillers.Count() > 0)
                                                        {
                                                            Packet counter = new Packet(0x189D);
                                                            counter.WriteUInt8(topKillers.Count());
                                                            foreach (var line in topKillers)
                                                            {
                                                                counter.WriteAscii(line.Value.CharName16);
                                                                counter.WriteUInt8(line.Value.Team);
                                                                counter.WriteInt32(line.Value.Kill);
                                                                counter.WriteInt32(redteamkillss);
                                                                counter.WriteInt32(blueteamkillss);
                                                            }
                                                            await ServerManager.BroadcastPacketbyWorldID(WorldID, counter);
                                                        }
                                                    }
                                                }
                                                else
                                                {
                                                    var Create = new SCreatedJobKillCounterKillList();
                                                    Create.WorldID = WorldID;
                                                    Create.CharName16 = Charname;
                                                    Create.Kill = Kill;
                                                    Create.Team = Team;
                                                    ActionManager.JobKillCounterWorldID.TryAdd(Charname, Create);

                                                    var topKillers = ActionManager.JobKillCounterWorldID.Where(x => x.Value.WorldID == WorldID).OrderByDescending(x => x.Value.Kill).Take(5).ToList();

                                                    int redteamkillss = 0;
                                                    int blueteamkillss = 0;
                                                    foreach (var x in topKillers)
                                                    {

                                                        if (x.Value.Team == 1)
                                                        {
                                                            redteamkillss += x.Value.Kill;
                                                        }
                                                        else if (x.Value.Team == 3)
                                                        {
                                                            blueteamkillss += x.Value.Kill;
                                                        }
                                                    }

                                                    if (topKillers.Count() > 0)
                                                    {
                                                        Packet counter = new Packet(0x189D);
                                                        counter.WriteUInt8(topKillers.Count());
                                                        foreach (var line in topKillers)
                                                        {
                                                            counter.WriteAscii(line.Value.CharName16);
                                                            counter.WriteUInt8(line.Value.Team);
                                                            counter.WriteInt32(line.Value.Kill);
                                                            counter.WriteInt32(redteamkillss);
                                                            counter.WriteInt32(blueteamkillss);
                                                        }
                                                        await ServerManager.BroadcastPacketbyWorldID(WorldID, counter);
                                                    }
                                                }
                                            }
                                        }
                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                }
                                else if (CommandID == 34)
                                {
                                    if (command.Data1 != null)
                                    {
                                        if (int.TryParse(command.Data1, out int CharID))
                                        {
                                            var session = ServerManager.AgentSessions?.FirstOrDefault(x => x.SessionData.Charid == CharID);
                                            if (session != null)
                                            {
                                                session.Stop();
                                                ServerManager.AgentSessions?.Remove(session);
                                            }
                                        }
                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                }
                                else if (CommandID == 35)
                                {
                                    if (command.Data1 != null && command.Data2 != null && command.Data3 != null && command.Data4 != null)
                                    {
                                        if (int.TryParse(command.Data4, out int WorldID))
                                        {
                                            string CharnameKiller = command.Data1;
                                            string GuildName = command.Data2;
                                            string UnionName = command.Data3;
                                            //if (ServerManager.eventManager.FtwKillCounterList.ContainsKey(CharnameKiller))
                                            //{
                                            //    if (ServerManager.eventManager.FtwKillCounterList[CharnameKiller].WorldID == WorldID)
                                            //    {
                                            //        ServerManager.eventManager.FtwKillCounterList[CharnameKiller].Kill += 1;
                                            //    }
                                            //}
                                            //else
                                            //{
                                            //    var SFtwCounter = new SFortressWarCounter();
                                            //    SFtwCounter.CharName = CharnameKiller;
                                            //    SFtwCounter.GuildName = GuildName;
                                            //    SFtwCounter.UnionName = UnionName;
                                            //    SFtwCounter.WorldID = WorldID;
                                            //    SFtwCounter.Kill = 1;

                                            //    ServerManager.eventManager.FtwKillCounterList.TryAdd(CharnameKiller, SFtwCounter);
                                            //}

                                            //var topPlayerKillers = ServerManager.eventManager.FtwKillCounterList.Where(x => x.Value.WorldID == WorldID).OrderByDescending(x => x.Value.Kill).Take(5).ToList();

                                            //if (topPlayerKillers.Count() > 0)
                                            //{
                                            //    Packet counter = new Packet(0x193F);
                                            //    counter.WriteUInt8(0);
                                            //    counter.WriteUInt8(topPlayerKillers.Count());
                                            //    foreach (var line in topPlayerKillers)
                                            //    {
                                            //        counter.WriteAscii(line.Value.CharName);
                                            //        counter.WriteInt32(line.Value.Kill);
                                            //    }
                                            //    await ServerManager.BroadcastPacketbyWorldID(WorldID, counter);
                                            //}

                                            //var topGuildKillers = ServerManager.eventManager.FtwKillCounterList.Where(x => x.Value.WorldID == WorldID).GroupBy(x => x.Value.GuildName).Select(g => new { GuildName = g.Key, TotalKills = g.Sum(x => x.Value.Kill) }).OrderByDescending(x => x.TotalKills).Take(5).ToList();

                                            //if (topGuildKillers.Count() > 0)
                                            //{
                                            //    Packet counter = new Packet(0x193F);
                                            //    counter.WriteUInt8(1);
                                            //    counter.WriteUInt8(topGuildKillers.Count());
                                            //    foreach (var line in topGuildKillers)
                                            //    {
                                            //        counter.WriteAscii(line.GuildName); // GuildName
                                            //        counter.WriteInt32(line.TotalKills); // Total Kills
                                            //    }
                                            //    await ServerManager.BroadcastPacketbyWorldID(WorldID, counter);
                                            //}

                                            //// Union Kill Counter (top 5)
                                            //var topUnionKillers = ServerManager.eventManager.FtwKillCounterList.Where(x => x.Value.WorldID == WorldID).GroupBy(x => x.Value.UnionName).Select(g => new { UnionName = g.Key, TotalKills = g.Sum(x => x.Value.Kill) }).OrderByDescending(x => x.TotalKills).Take(5).ToList();

                                            //if (topUnionKillers.Count() > 0)
                                            //{
                                            //    Packet counter = new Packet(0x193F);
                                            //    counter.WriteUInt8(2);
                                            //    counter.WriteUInt8(topUnionKillers.Count());
                                            //    foreach (var line in topUnionKillers)
                                            //    {
                                            //        counter.WriteAscii(line.UnionName); // GuildName
                                            //        counter.WriteInt32(line.TotalKills); // Total Kills
                                            //    }
                                            //    await ServerManager.BroadcastPacketbyWorldID(WorldID, counter);
                                            //}
                                        }
                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");

                                }
                                else if (CommandID == 36)
                                {
                                    if (command.Data1 != null && command.Data2 != null && command.Data3 != null && command.Data4 != null && command.Data5 != null && command.Data6 != null)
                                    {
                                        if (int.TryParse(command.Data1, out int CharID) && int.TryParse(command.Data2, out int RegionID)
                                            && int.TryParse(command.Data3, out int PosX) && int.TryParse(command.Data4, out int PosY) &&
                                            int.TryParse(command.Data5, out int PosZ) && int.TryParse(command.Data6, out int Second))
                                        {
                                            var session = ServerManager.AgentSessions.FirstOrDefault(x => x.SessionData.Charid == CharID);
                                            if (session != null)
                                            {
                                                Packet packet = new Packet(0x193E);
                                                packet.WriteUInt8(0);
                                                packet.WriteInt32(RegionID);
                                                packet.WriteInt32(PosX);
                                                packet.WriteInt32(PosY);
                                                packet.WriteInt32(PosZ);
                                                packet.WriteInt32(Second);
                                                await session.SendToClient(packet);
                                            }
                                        }
                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                }
                                else if (CommandID == 37)
                                {
                                    if (command.Data1 != null && command.Data2 != null)
                                    {
                                        if (RefManager.m_ActiveNameColors.ContainsKey(command.Data1))
                                        {
                                            RefManager.m_ActiveNameColors[command.Data1] = command.Data2;
                                        }
                                        else
                                        {
                                            RefManager.m_ActiveNameColors.TryAdd(command.Data1, command.Data2);
                                        }

                                        int argbInputColor = Int32.Parse(command.Data2.Replace("#", ""), NumberStyles.HexNumber);

                                        Packet stAckMsg = new Packet(0xA405);
                                        stAckMsg.WriteAscii(command.Data1);
                                        stAckMsg.WriteUInt32(argbInputColor);
                                        await ServerManager.BroadcastPacket(stAckMsg);
                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                } // tested UPDATE TITLE COLOR
                                else if (CommandID == 38) /// REMOVE TITLE COLOR
                                {
                                    if (command.Data1 != null)
                                    {
                                        if (RefManager.m_ActiveNameColors.ContainsKey(command.Data1))
                                        {
                                            RefManager.m_ActiveNameColors.Remove(command.Data1);
                                        }
                                        Packet stAckMsg = new Packet(0xA406);
                                        stAckMsg.WriteAscii(command.Data1);
                                        await ServerManager.BroadcastPacket(stAckMsg);
                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                }

                                else if (CommandID == 39) /// REMOVE TITLE COLOR
                                {
                                    if (command.Data1 != null)
                                    {
                                        if (int.TryParse(command.Data1, out int CharID))
                                        {
                                            var session = ServerManager.AgentSessions.FirstOrDefault(x => x.SessionData.Charid == CharID);
                                            if (session != null)
                                            {
                                                var job = new DelayedJobItem(
                                                     250, session, null,
                                                     (s, p) =>
                                                     {
                                                         Packet pck = new Packet(0x7061);
                                                         session.SendToServer(pck);
                                                     });

                                                ServerManager.g_DelayedJobMgr.CreateJob(job);
                                            }
                                        }
                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                }
                                else if (CommandID == 1000)
                                {
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                    await RefManager.InitNPCUniqueIds();
                                    await RefManager.InitRefObjCommon();
                                    await RefManager.InitRefObjChar();
                                }
                                else if (CommandID == 9999)
                                {
                                    if (command.Data1 != null)
                                    {
                                        if (int.TryParse(command.Data1, out int MobID))
                                        {
                                            DateTime now = DateTime.UtcNow;
                                            long unixTimestamp = (long)(now - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;

                                            if (RefManager.UniqueLog.ContainsKey(MobID))
                                            {
                                                // Orijinal veri tipleriyle işlem yapıyoruz, sonradan dönüşüm olacak
                                                RefManager.UniqueLog[MobID].State = 1;
                                                RefManager.UniqueLog[MobID].KillerName = "<None>";
                                                RefManager.UniqueLog[MobID].Time = unixTimestamp;

                                                // Dönüşümler sadece burada, kayıt yaparken yapılıyor
                                                RefManager.UniqueLog[MobID].KilledRegionID = 0;
                                                RefManager.UniqueLog[MobID].KilledX = 0;
                                                RefManager.UniqueLog[MobID].KilledY = 0;
                                                RefManager.UniqueLog[MobID].KilledZ = 0;
                                                RefManager.UniqueLog[MobID].DMGMETER.Clear();
                                            }
                                            else
                                            {
                                                // Yeni log oluştururken de yine aynı dönüşümleri sonradan yapıyoruz
                                                var newlog = new _UniqueHistory();
                                                newlog.UniqueID = MobID;
                                                newlog.State = 1;
                                                newlog.KillerName = "<None>";
                                                newlog.Time = unixTimestamp;
                                                newlog.KilledRegionID = 0;
                                                newlog.KilledX = 0;
                                                newlog.KilledY = 0;
                                                newlog.KilledZ = 0;
                                                newlog.DMGMETER = new();
                                                RefManager.UniqueLog.TryAdd(MobID, newlog);
                                            }

                                            Packet pck = new Packet(0x208A);

                                            // Paket yazımı sırasında da değerleri int tipine çevirerek yazıyoruz
                                            pck.WriteUInt32(RefManager.UniqueLog[MobID].UniqueID);
                                            pck.WriteUnicode(RefManager.UniqueLog[MobID].KillerName);
                                            pck.WriteUInt8(RefManager.UniqueLog[MobID].State);
                                            pck.WriteInt64(RefManager.UniqueLog[MobID].Time);
                                            pck.WriteInt32(RefManager.UniqueLog[MobID].KilledRegionID);
                                            pck.WriteInt32(RefManager.UniqueLog[MobID].KilledX);
                                            pck.WriteInt32(RefManager.UniqueLog[MobID].KilledY);
                                            pck.WriteInt32(RefManager.UniqueLog[MobID].KilledZ);
                                            pck.WriteUInt8(0);
                                            await ServerManager.BroadcastPacket(pck);
                                        }
                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");

                                }
                                else if (CommandID == 10000)
                                {
                                    if (command.Data1 != null && command.Data2 != null)
                                    {
                                        if (int.TryParse(command.Data1, out int MobID))
                                        {
                                            DateTime now = DateTime.UtcNow;
                                            long unixTimestamp = (long)(now - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;

                                            if (RefManager.UniqueLog.ContainsKey(MobID))
                                            {
                                                RefManager.UniqueLog[MobID].KillerName = command.Data2;

                                                Packet pck = new Packet(0x208A);
                                                pck.WriteUInt32(RefManager.UniqueLog[MobID].UniqueID);
                                                pck.WriteUnicode(RefManager.UniqueLog[MobID].KillerName);
                                                pck.WriteUInt8(RefManager.UniqueLog[MobID].State);
                                                pck.WriteInt64(RefManager.UniqueLog[MobID].Time);
                                                pck.WriteInt32(RefManager.UniqueLog[MobID].KilledRegionID);
                                                pck.WriteInt32(RefManager.UniqueLog[MobID].KilledX);
                                                pck.WriteInt32(RefManager.UniqueLog[MobID].KilledY);
                                                pck.WriteInt32(RefManager.UniqueLog[MobID].KilledZ);

                                                if (RefManager.UniqueLog[MobID] != null && RefManager.UniqueLog[MobID].DMGMETER.Count != 0)
                                                {
                                                    pck.WriteUInt8((byte)RefManager.UniqueLog[MobID].DMGMETER.Count);
                                                    foreach (var dps in RefManager.UniqueLog[MobID].DMGMETER.OrderByDescending(o => o.Value).Take(8))
                                                    {
                                                        pck.WriteAscii(dps.Key);
                                                        pck.WriteAscii(FormatNumber(dps.Value));
                                                    }
                                                }
                                                else
                                                {
                                                    pck.WriteUInt8(0); // Boş bir liste olduğunu belirtir
                                                }

                                                await ServerManager.BroadcastPacket(pck);
                                            }

                                        }
                                    }
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");

                                }
                                else
                                {
                                    await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommands set Status = 0 Where ID = {ID}");
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            // Her bir komut işleme sırasında oluşan hataları yakalayın ve loglayın
                            Log.Warning($"Error processing command {command.CommandID}: {ex.Message}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Genel hataları yakalayın ve loglayın, bağlantıyı kapatmadan devam edin
                Log.Warning($"Error during OnTimerTick: {ex.Message}");
            }
        }

        private static Timer _plannedCommandTimer;

        public static void InitializePlannedTimer()
        {
            _plannedCommandTimer = new Timer(1000); // 1 saniye aralıklarla çalıştır
            _plannedCommandTimer.Elapsed += OnPlannedTimerTick;
            _plannedCommandTimer.AutoReset = true;
            _plannedCommandTimer.Enabled = true;
        }

        public static async void OnPlannedTimerTick(object sender, ElapsedEventArgs e)
        {
            await ProcessPlannedCommands(); // Planlanmış komutları çalıştır
        }
        public static async Task ProcessPlannedCommands()
        {
            try
            {
                DateTime currentTime = DateTime.Now;

                using (SqlConnection sharedConnection = new SqlConnection(Program.Connectionstring))
                {
                    await sharedConnection.OpenAsync();
                    // Planlanmış komutları çek
                    var pendingCommands = await sharedConnection.QueryAsync<_AsyncFilterCommandsPlanned>(
                    "SELECT * FROM _AsyncFilterCommandsPlanned WHERE DateToExecute <= @CurrentTime AND Status = 1",
                    new { CurrentTime = currentTime });

                    // Komutları paralel çalıştır
                    var commandTasks = pendingCommands.Select(async command =>
                    {
                        try
                        {
                            int CommandID = command.CommandID;
                            int ID = command.ID;

                            if (command.Status == 1)
                            {
                                // Komut türüne göre işlem yap
                                switch (CommandID)
                                {
                                    case 1:
                                        if (command.Data1 != null)
                                        {
                                            if (ServerManager.AgentSessions != null)
                                            {
                                                var session = ServerManager.AgentSessions.FirstOrDefault(x => x.SessionData.Charname == command.Data1);
                                                if (session != null)
                                                {
                                                    session.Stop();
                                                    ServerManager.AgentSessions.Remove(session);
                                                }
                                            }
                                        }
                                        break;

                                    case 2:
                                        if (ServerManager.AgentSessions != null)
                                        {
                                            foreach (var line in ServerManager.AgentSessions.ToList())
                                            {
                                                line.Stop();
                                                ServerManager.AgentSessions.Remove(line);
                                            }
                                        }
                                        break;

                                    case 3:
                                        if (command.Data1 != null && command.Data2 != null && command.Data3 != null)
                                        {
                                            if (byte.TryParse(command.Data2, out byte type))
                                            {
                                                if (command.Data1.ToLower().Contains("sendall"))
                                                {
                                                    Packet Notice = new Packet(0x168A);
                                                    Notice.WriteUInt8(type);
                                                    Notice.WriteUnicode(command.Data3); // Message
                                                    await ServerManager.BroadcastPacket(Notice);
                                                }
                                                else if (command.Data1.ToLower().Contains("sendchar") && command.Data4 != null)
                                                {
                                                    if (command.Data4.Length > 0)
                                                    {
                                                        Packet Notice = new Packet(0x168A);
                                                        Notice.WriteUInt8(type);
                                                        Notice.WriteUnicode(command.Data3); // Message
                                                        await ServerManager.BroadcastPacketToCharName(command.Data4, Notice);
                                                    }
                                                }
                                            }
                                        }
                                        break;

                                    case 100:
                                        if (!string.IsNullOrWhiteSpace(command.Data1))
                                        {
                                            await sharedConnection.ExecuteAsync(
                                                "UPDATE _AsyncFilterCommandsPlanned SET Status = 0 WHERE ID = @ID",
                                                new { command.ID });

                                            _ = Task.Run(() =>
                                            {
                                                try
                                                {
                                                    using var newConnection = new SqlConnection(Program.Connectionstring);
                                                    newConnection.Open();

                                                    var sqlCommand = new SqlCommand(command.Data1, newConnection)
                                                    {
                                                        CommandTimeout = 600 // 600 saniye (10 dakika)
                                                    };

                                                    sqlCommand.ExecuteNonQuery();

                                                    Log.Warning($"[CommandID {command.ID}] Procedure gönderildi: {command.Data1}");
                                                }
                                                catch (Exception ex)
                                                {
                                                    // Hata loglama, durumu değiştirme
                                                    Log.Warning($"[CommandID {command.ID}] Prosedür çalıştırılırken hata: {ex.Message}");
                                                }
                                            });
                                        }
                                        else
                                        {
                                            Log.Warning($"[CommandID {command.ID}] Data1 boş, geçildi.");
                                        }
                                        break;
                                }

                                // Status güncelle
                                await sharedConnection.ExecuteAsync($"UPDATE _AsyncFilterCommandsPlanned SET Status = 0 WHERE ID = {ID}");
                            }
                        }
                        catch (Exception ex)
                        {
                            Log.Warning($"Error processing Planned command {command.CommandID}: {ex.Message}");
                        }
                    });

                    // Tüm işlemleri paralel tamamla
                    await Task.WhenAll(commandTasks);
                }

            }
            catch (Exception ex)
            {
                Log.Warning($"Error in ProcessPlannedCommands: {ex.Message}");
            }
        }
        
        public static async Task<AlchemyTypeInfo> ReturnType3AndOptlevel2(int CharID, int Slot)
        {
            try
            {
                AlchemyTypeInfo info = new AlchemyTypeInfo();
                using (SqlConnection con = new SqlConnection(Program.Connectionstring))
                {
                    using (SqlCommand cmd = new SqlCommand($"SELECT a.TypeID3, b.OptLevel FROM SRO_VT_SHARD.._RefObjCommon a JOIN SRO_VT_SHARD.._Items b ON a.ID = b.RefItemID JOIN SRO_VT_SHARD.._Inventory c ON b.ID64 = c.ItemID WHERE c.CharID = {CharID} AND c.Slot = {Slot}", con))
                    {
                        await con.OpenAsync();
                        using (SqlDataReader Utils = await cmd.ExecuteReaderAsync())
                        {
                            while (await Utils.ReadAsync())
                            {
                                info.TypeID3 = Convert.ToInt32(Utils[0]);
                                info.Plus = Convert.ToInt32(Utils[1]);
                            }
                            Utils.Close();
                        }
                        con.Close();
                    }
                }

                return info;
            }
            catch (Exception EX) 
            { 
                Log.Warning($"ReturnType3AndOptlevel returned 0 and failed: {EX}"); 
                return new AlchemyTypeInfo(); 
            }
        }
    }
}
