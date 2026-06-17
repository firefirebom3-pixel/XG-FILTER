using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading.Tasks;
using Dapper;
using JTGuard.Database;
using JTGuard.Database.Models;
using JTGuard.Database.ModelsEvents;
using JTGuard.Helpers;
using JTGuard.PacketHandlerManager;
using JTGuard.ServerManagers;
using JTGuard.SessionManager;
using Microsoft.Data.SqlClient;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using SilkroadSecurityAPI;
using static System.Net.Mime.MediaTypeNames;

namespace JTGuard.Server.AgentPacketHandler
{
    public partial class CustomGameServerPacketHandler
    {
        private AgentServer AgentServer { get; set; }
        public CustomGameServerPacketHandler(AgentServer agentServer, IPacketHandler packetHandler)
        {
            AgentServer = agentServer;            
            packetHandler.RegisterModuleHandler(0x5038, TARGET_PLAYER_ITEM_INFO);
            packetHandler.RegisterModuleHandler(0xB034, SERVER_ITEM_MOVE);
            packetHandler.RegisterModuleHandler(0x30BF, SERVER_ENTITY_STATE_UPDATE);
            packetHandler.RegisterModuleHandler(0x5013, SERVER_KILL_LOGGER);
            packetHandler.RegisterModuleHandler(0x5010, UNIQUE_DPS); 
            packetHandler.RegisterModuleHandler(0x5014, SERVER_MOB_KILL_LOGGER);
            packetHandler.RegisterModuleHandler(0x5030, SERVER_ITEM_LOCK_INFO_LOCKED);
            packetHandler.RegisterModuleHandler(0x5031, SERVER_ITEM_LOCK_INFO_UNLOCKED);
            packetHandler.RegisterModuleHandler(0x5035, GET_POS_INFO_FROM_GS_EVERY_TELEPORT);
            packetHandler.RegisterModuleHandler(0x3571, SERVER_REGION_HAS_CHANGED);

        }
        private async Task<PacketResult> SERVER_REGION_HAS_CHANGED(Packet packet, ISession session, object obj)
        {
            try
            {
                session.SessionData.LatestRegion = packet.ReadUInt16();

                #region extended Hwid Feature
                session.SessionData.IsInSafeRegion = false;


                if (RefManager.m_SafeRegions.Contains(session.SessionData.LatestRegion))
                {
                    session.SessionData.IsInSafeRegion = true;
                }
                if (!session.SessionData.IsInSafeRegion)
                {
                    if (_serverSettings.IP_LIMIT > 0)
                    {
                        if (!session.ClientIp.IsNullOrEmpty())
                        {
                            if (RefManager.m_bypassHwidbyIP.ContainsKey(session.ClientIp))
                            {
                                int PC_CNT = await ServerManager.GetIPCount(session.ClientIp);
                                if (PC_CNT > RefManager.m_bypassHwidbyIP[session.ClientIp])
                                {
                                    string noticeMessage = RefManager.GetNoticeMessage("IP_LIMIT_REACHED");
                                    Packet stMsg = new Packet(0x168A);
                                    stMsg.WriteUInt8(NoticeType.WARNING);
                                    stMsg.WriteUnicode(noticeMessage);
                                    await session.SendToClient(stMsg);
                                    return new PacketResult(PacketResultType.Disconnect);
                                }
                            }
                            else
                            {
                                int PC_CNT = await ServerManager.GetIPCount(session.ClientIp);
                                if (PC_CNT > _serverSettings.IP_LIMIT)
                                {
                                    string noticeMessage = RefManager.GetNoticeMessage("IP_LIMIT_REACHED");
                                    Packet stMsg = new Packet(0x168A);
                                    stMsg.WriteUInt8(NoticeType.WARNING);
                                    stMsg.WriteUnicode(noticeMessage);
                                    await session.SendToClient(stMsg);
                                    return new PacketResult(PacketResultType.Disconnect);
                                }
                            }
                        }
                        else
                        {
                            return new PacketResult(PacketResultType.Disconnect);
                        }
                    }
                    if (_serverSettings.HWID_LIMIT > 0)
                    {
                        if (!session.ClientIp.IsNullOrEmpty() && !session.SessionData.Hwid.IsNullOrEmpty())
                        {
                            if (RefManager.m_bypassHwidbyIP.ContainsKey(session.ClientIp))
                            {
                                int PC_CNT = await ServerManager.GetHWIDCount(session.SessionData.Hwid);
                                if (PC_CNT > RefManager.m_bypassHwidbyIP[session.ClientIp])
                                {
                                    string noticeMessage = RefManager.GetNoticeMessage("HWID_LIMIT_REACHED");
                                    Packet stMsg = new Packet(0x168A);
                                    stMsg.WriteUInt8(NoticeType.WARNING);
                                    stMsg.WriteUnicode(noticeMessage);
                                    await session.SendToClient(stMsg);
                                    return new PacketResult(PacketResultType.Disconnect);
                                }
                            }
                            else
                            {
                                int PC_CNT = await ServerManager.GetHWIDCount(session.SessionData.Hwid);
                                if (PC_CNT > _serverSettings.HWID_LIMIT)
                                {
                                    string noticeMessage = RefManager.GetNoticeMessage("HWID_LIMIT_REACHED");
                                    Packet stMsg = new Packet(0x168A);
                                    stMsg.WriteUInt8(NoticeType.WARNING);
                                    stMsg.WriteUnicode(noticeMessage);
                                    await session.SendToClient(stMsg);
                                    return new PacketResult(PacketResultType.Disconnect);
                                }
                            }
                        }
                        else
                        {
                            return new PacketResult(PacketResultType.Disconnect);
                        }
                    }
                    if (_serverSettings.HWID_JOB_LIMIT > 0)
                    {
                        if (!session.ClientIp.IsNullOrEmpty() && !session.SessionData.Hwid.IsNullOrEmpty())
                        {
                            int PC_CNT = await ServerManager.GetJobHWIDCount(session.SessionData.Hwid);
                            if (PC_CNT > _serverSettings.HWID_JOB_LIMIT)
                            {
                                string noticeMessage = RefManager.GetNoticeMessage("HWID_LIMIT_REACHED_JOB");
                                Packet stMsg = new Packet(0x168A);
                                stMsg.WriteUInt8(NoticeType.WARNING);
                                stMsg.WriteUnicode(noticeMessage);
                                await session.SendToClient(stMsg);
                                return new PacketResult(PacketResultType.Disconnect);
                            }
                        }
                        else
                        {
                            return new PacketResult(PacketResultType.Disconnect);
                        }
                    }
                    // Bổ sung kiểm tra IP_JOB_LIMIT
                    if (_serverSettings.IP_JOB_LIMIT > 0)
                    {
                        if (!session.ClientIp.IsNullOrEmpty())
                        {
                            int jobIpCount = await ServerManager.GetJobIPCount(session.ClientIp);
                            if (jobIpCount > _serverSettings.IP_JOB_LIMIT)
                            {
                                string noticeMessage = RefManager.GetNoticeMessage("IP_LIMIT_REACHED_JOB");
                                Packet stMsg = new Packet(0x168A);
                                stMsg.WriteUInt8(NoticeType.WARNING);
                                stMsg.WriteUnicode(noticeMessage);
                                await session.SendToClient(stMsg);
                                return new PacketResult(PacketResultType.Disconnect);
                            }
                        }
                        else
                        {
                            return new PacketResult(PacketResultType.Disconnect);
                        }
                    }
                }
                #endregion

            }
            catch (Exception EX)
            {
                Log.Fatal(EX.Message.ToString() + $"SERVER_REGION_HAS_CHANGED");
            }

            return new PacketResult(packet, PacketResultType.Block);
        }
        private async Task<PacketResult> GET_POS_INFO_FROM_GS_EVERY_TELEPORT(Packet packet, ISession session, object obj) 
        {
            try
            {

                session.SessionData.WorldID = packet.ReadUInt16();
                session.SessionData.WorldLayerID = packet.ReadUInt16();
                session.SessionData.JobType = packet.ReadUInt8();
                session.SessionData.LatestRegion = packet.ReadInt32();
             
                if (session.SessionData.JobType != 4)
                {
                    session.SessionData.JobName = packet.ReadAscii();
                }

                _ = Task.Run(() =>
                {
                    try
                    {
                        using (var connection = new SqlConnection(Program.Connectionstring))
                        {
                            connection.Open(); // OpenAsync() yerine senkron açma daha güvenli

                            string query = $"EXEC _HandleHwidList 1, {session.SessionData.Charid}, '{session.SessionData.Charname}', '{session.ClientIp}', " +
                                           $"'{session.SessionData.Hwid}', {session.SessionData.JobType}, {session.SessionData.LatestRegion}, " +
                                           $"{session.SessionData.WorldID}, {session.SessionData.CurLevel}";

                            using (var command = new SqlCommand(query, connection))
                            {
                                command.CommandTimeout = 600;
                                command.ExecuteNonQuery();
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Log.Error($"HandleHwidList hata: {ex.Message}");
                    }
                });
                session.SessionData.IsInSafeRegion = false;


                if(RefManager.m_SafeRegions.Contains(session.SessionData.LatestRegion))
                {
                    session.SessionData.IsInSafeRegion = true;
                }

                // Sửa logic kiểm tra job, HWID_JOB_LIMIT và IP_JOB_LIMIT
                if (session.SessionData.JobType != 4)
                {
                    // Nếu mặc job, kiểm tra HWID_JOB_LIMIT
                    if (_serverSettings.HWID_JOB_LIMIT > 0)
                    {
                        int jobCount = await ServerManager.GetJobHWIDCount(session.SessionData.Hwid);
                        if (jobCount > _serverSettings.HWID_JOB_LIMIT)
                        {
                            string noticeMessage = RefManager.GetNoticeMessage("HWID_LIMIT_REACHED_JOB");
                            Packet stMsg = new Packet(0x168A);
                            stMsg.WriteUInt8(NoticeType.WARNING);
                            stMsg.WriteUnicode(noticeMessage);
                            await session.SendToClient(stMsg);
                            return new PacketResult(PacketResultType.Disconnect);
                        }
                    }
                    // Bổ sung kiểm tra IP_JOB_LIMIT
                    if (_serverSettings.IP_JOB_LIMIT > 0)
                    {
                        int jobIpCount = await ServerManager.GetJobIPCount(session.ClientIp);
                        if (jobIpCount > _serverSettings.IP_JOB_LIMIT)
                        {
                            string noticeMessage = RefManager.GetNoticeMessage("IP_LIMIT_REACHED_JOB");
                            Packet stMsg = new Packet(0x168A);
                            stMsg.WriteUInt8(NoticeType.WARNING);
                            stMsg.WriteUnicode(noticeMessage);
                            await session.SendToClient(stMsg);
                            return new PacketResult(PacketResultType.Disconnect);
                        }
                    }
                }
                else if (_serverSettings.HWID_TOWN_ON_OFF && _serverSettings.HWID_TOWN_LIMIT > 0)
                {
                    if (!session.ClientIp.IsNullOrEmpty() && !session.SessionData.Hwid.IsNullOrEmpty())
                    {
                        int PC_CNT = await ServerManager.GetHWIDCountTown(session.SessionData.Hwid);
                        if (PC_CNT > _serverSettings.HWID_TOWN_LIMIT)
                        {
                            string noticeMessage = RefManager.GetNoticeMessage("HWID_LIMIT_TOWN");
                            Packet stMsg = new Packet(0x168A);
                            stMsg.WriteUInt8(NoticeType.WARNING);
                            stMsg.WriteUnicode(noticeMessage);
                            await session.SendToClient(stMsg);
                            return new PacketResult(PacketResultType.Disconnect);
                        }
                    }
                    else
                    {
                        return new PacketResult(PacketResultType.Disconnect);
                    }
                }


                if (_serverSettings.HWID_FTW_LIMIT > 0)
                {
                    if (!session.ClientIp.IsNullOrEmpty() && !session.SessionData.Hwid.IsNullOrEmpty())
                    {
                        if(session.SessionData.WorldID >= 2 && session.SessionData.WorldID <= 9)
                        {
                            int PC_CNT = await ServerManager.GetHWIDCountFtw(session.SessionData.Hwid);
                            if (PC_CNT > _serverSettings.HWID_FTW_LIMIT)
                            {
                                string noticeMessage = RefManager.GetNoticeMessage("HWID_LIMIT_FTW");
                                Packet stMsg = new Packet(0x168A);
                                stMsg.WriteUInt8(NoticeType.WARNING);
                                stMsg.WriteUnicode(noticeMessage);
                                await session.SendToClient(stMsg);
                                return new PacketResult(PacketResultType.Disconnect);
                            }
                        }
                      

                    }
                    else
                    {
                        return new PacketResult(PacketResultType.Disconnect);
                    }
                }
                if (!session.SessionData.IsInSafeRegion)
                {
                    if (_serverSettings.IP_LIMIT > 0)
                    {
                        if (!session.ClientIp.IsNullOrEmpty())
                        {
                            if (RefManager.m_bypassHwidbyIP.ContainsKey(session.ClientIp))
                            {
                                int PC_CNT = await ServerManager.GetIPCount(session.ClientIp);
                                if (PC_CNT > RefManager.m_bypassHwidbyIP[session.ClientIp])
                                {
                                    string noticeMessage = RefManager.GetNoticeMessage("IP_LIMIT_REACHED");
                                    Packet stMsg = new Packet(0x168A);
                                    stMsg.WriteUInt8(NoticeType.WARNING);
                                    stMsg.WriteUnicode(noticeMessage);
                                    await session.SendToClient(stMsg);
                                    return new PacketResult(PacketResultType.Disconnect);
                                }
                            }
                            else
                            {
                                int PC_CNT = await ServerManager.GetIPCount(session.ClientIp);
                                if (PC_CNT > _serverSettings.IP_LIMIT)
                                {
                                    string noticeMessage = RefManager.GetNoticeMessage("IP_LIMIT_REACHED");
                                    Packet stMsg = new Packet(0x168A);
                                    stMsg.WriteUInt8(NoticeType.WARNING);
                                    stMsg.WriteUnicode(noticeMessage);
                                    await session.SendToClient(stMsg);
                                    return new PacketResult(PacketResultType.Disconnect);
                                }
                            }
                        }
                        else
                        {
                            return new PacketResult(PacketResultType.Disconnect);
                        }
                    }
                    if (_serverSettings.HWID_LIMIT > 0)
                    {
                        if (!session.ClientIp.IsNullOrEmpty() && !session.SessionData.Hwid.IsNullOrEmpty())
                        {
                            if (RefManager.m_bypassHwidbyIP.ContainsKey(session.ClientIp))
                            {
                                int PC_CNT = await ServerManager.GetHWIDCount(session.SessionData.Hwid);
                                if (PC_CNT > RefManager.m_bypassHwidbyIP[session.ClientIp])
                                {
                                    string noticeMessage = RefManager.GetNoticeMessage("HWID_LIMIT_REACHED");
                                    Packet stMsg = new Packet(0x168A);
                                    stMsg.WriteUInt8(NoticeType.WARNING);
                                    stMsg.WriteUnicode(noticeMessage);
                                    await session.SendToClient(stMsg);
                                    return new PacketResult(PacketResultType.Disconnect);
                                }
                            }
                            else
                            {
                                int PC_CNT = await ServerManager.GetHWIDCount(session.SessionData.Hwid);
                                if (PC_CNT > _serverSettings.HWID_LIMIT)
                                {
                                    string noticeMessage = RefManager.GetNoticeMessage("HWID_LIMIT_REACHED");
                                    Packet stMsg = new Packet(0x168A);
                                    stMsg.WriteUInt8(NoticeType.WARNING);
                                    stMsg.WriteUnicode(noticeMessage);
                                    await session.SendToClient(stMsg);
                                    return new PacketResult(PacketResultType.Disconnect);
                                }
                            }
                        }
                        else
                        {
                            return new PacketResult(PacketResultType.Disconnect);
                        }
                    }
                    if (_serverSettings.HWID_JOB_LIMIT > 0)
                    {
                        if (!session.ClientIp.IsNullOrEmpty() && !session.SessionData.Hwid.IsNullOrEmpty())
                        {
                            int PC_CNT = await ServerManager.GetJobHWIDCount(session.SessionData.Hwid);
                            if (PC_CNT > _serverSettings.HWID_JOB_LIMIT)
                            {
                                string noticeMessage = RefManager.GetNoticeMessage("HWID_LIMIT_REACHED_JOB");
                                Packet stMsg = new Packet(0x168A);
                                stMsg.WriteUInt8(NoticeType.WARNING);
                                stMsg.WriteUnicode(noticeMessage);
                                await session.SendToClient(stMsg);
                                return new PacketResult(PacketResultType.Disconnect);
                            }
                        }
                        else
                        {
                            return new PacketResult(PacketResultType.Disconnect);
                        }
                    }
                    // Bổ sung kiểm tra IP_JOB_LIMIT
                    if (_serverSettings.IP_JOB_LIMIT > 0)
                    {
                        if (!session.ClientIp.IsNullOrEmpty())
                        {
                            int jobIpCount = await ServerManager.GetJobIPCount(session.ClientIp);
                            if (jobIpCount > _serverSettings.IP_JOB_LIMIT)
                            {
                                string noticeMessage = RefManager.GetNoticeMessage("IP_LIMIT_REACHED_JOB");
                                Packet stMsg = new Packet(0x168A);
                                stMsg.WriteUInt8(NoticeType.WARNING);
                                stMsg.WriteUnicode(noticeMessage);
                                await session.SendToClient(stMsg);
                                return new PacketResult(PacketResultType.Disconnect);
                            }
                        }
                        else
                        {
                            return new PacketResult(PacketResultType.Disconnect);
                        }
                    }
                }

                #region MapSettings
                if (RefManager.m_RefEventMapSettings.ContainsKey(session.SessionData.LatestRegion))
                {
                    if ((RefManager.m_RefEventMapSettings[session.SessionData.LatestRegion].HideName ||
                        RefManager.m_RefEventMapSettings[session.SessionData.LatestRegion].DisableParty))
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


                    if (RefManager.m_RefEventMapSettings[session.SessionData.LatestRegion].AutoCape && session.SessionData.JobType == 4 && RefManager.m_RefEventMapSettings[session.SessionData.LatestRegion].RegionType == 0)
                    {
                        var job = new DelayedJobItem(
                             1000, session, null,
                             (s, p) =>
                             {
                                 Packet pck = new Packet(0x3502);
                                 pck.WriteAscii(Program.GSPacketKey);
                                 pck.WriteUInt8(5);
                                 session.SendToServer(pck);
                             });

                        ServerManager.g_DelayedJobMgr.CreateJob(job);
                    }
                    else if (RefManager.m_RefEventMapSettings[session.SessionData.LatestRegion].AutoCape && session.SessionData.JobType == 4 && RefManager.m_RefEventMapSettings[session.SessionData.LatestRegion].RegionType == 1)
                    {
                        using (var connection = new SqlConnection(Program.Connectionstring))
                        {
                            await connection.OpenAsync();
                            var data = await connection.QueryFirstOrDefaultAsync<int>($"select Team from _CurrentEventTeamList with (nolock) where CharID = {session.SessionData.Charid}");
                            if (data > 0 && data < 5)
                            {
                                var job = new DelayedJobItem(
                                 1000, session, null,
                                 (s, p) =>
                                 {
                                     Packet pck = new Packet(0x3502);
                                     pck.WriteAscii(Program.GSPacketKey);
                                     pck.WriteUInt8(data);
                                     session.SendToServer(pck);
                                 });

                                ServerManager.g_DelayedJobMgr.CreateJob(job);
                            }
                        }
                    }
                }
                else if (RefManager.m_RefEventMapSettings.ContainsKey(session.SessionData.WorldID))
                {
                    if ((RefManager.m_RefEventMapSettings[session.SessionData.WorldID].HideName || RefManager.m_RefEventMapSettings[session.SessionData.WorldID].DisableParty))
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
                    if (RefManager.m_RefEventMapSettings[session.SessionData.WorldID].AutoCape && session.SessionData.JobType == 4 && RefManager.m_RefEventMapSettings[session.SessionData.WorldID].RegionType == 0)
                    {
                        var job = new DelayedJobItem(
                             1000, session, null,
                             (s, p) =>
                             {
                                 Packet pck = new Packet(0x3502);
                                 pck.WriteAscii(Program.GSPacketKey);
                                 pck.WriteUInt8(5);
                                 session.SendToServer(pck);
                             });

                        ServerManager.g_DelayedJobMgr.CreateJob(job);
                    }
                    else if (RefManager.m_RefEventMapSettings[session.SessionData.WorldID].AutoCape && session.SessionData.JobType == 4 && RefManager.m_RefEventMapSettings[session.SessionData.WorldID].RegionType == 1)
                    {
                        using (var connection = new SqlConnection(Program.Connectionstring))
                        {
                            await connection.OpenAsync();
                            var data = await connection.QueryFirstOrDefaultAsync<int>($"select Team from _CurrentEventTeamList with (nolock) where CharID = {session.SessionData.Charid}");
                            if (data > 0 && data < 5)
                            {
                                var job = new DelayedJobItem(
                                 1000, session, null,
                                 (s, p) =>
                                 {
                                     Packet pck = new Packet(0x3502);
                                     pck.WriteAscii(Program.GSPacketKey);
                                     pck.WriteUInt8(data);
                                     session.SendToServer(pck);
                                 });

                                ServerManager.g_DelayedJobMgr.CreateJob(job);
                            }
                        }
                    }
                }
                #endregion

                #region Counters and timers
                if (ActionManager.CreatedTimerListWorldID.ContainsKey(session.SessionData.WorldID))
                {

                    Packet timer = new Packet(0x220A);
                    timer.WriteUInt8(0);
                    timer.WriteInt32(ActionManager.CreatedTimerListWorldID[session.SessionData.WorldID]);
                    await session.SendToClient(timer);
                }
                if (ActionManager.CreatedKillCounterWorldID.ContainsKey(session.SessionData.WorldID))
                {
                    Packet timer = new Packet(0x207A);
                    timer.WriteUInt8(1);
                    timer.WriteAscii(ActionManager.CreatedKillCounterWorldID[session.SessionData.WorldID]);
                    await session.SendToClient(timer);

                    int WorldID = session.SessionData.WorldID;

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
                        await session.SendToClient(counter);
                    }
                }

                if (ActionManager.CreatedTeamKillCounterWorldID.ContainsKey(session.SessionData.WorldID))
                {
                    Packet timer = new Packet(0x189A, false, false);
                    timer.WriteUInt8(1);
                    timer.WriteAscii(ActionManager.CreatedTeamKillCounterWorldID[session.SessionData.WorldID]);
                    await session.SendToClient(timer);

                    int WorldID = session.SessionData.WorldID;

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
                        await session.SendToClient(counter);
                    }
                }

                if (ActionManager.CreatedJobKillCounterWorldID.ContainsKey(session.SessionData.WorldID))
                {
                    Packet timer = new Packet(0x189A, false, false);
                    timer.WriteUInt8(1);
                    timer.WriteAscii(ActionManager.CreatedJobKillCounterWorldID[session.SessionData.WorldID]);
                    await session.SendToClient(timer);

                    int WorldID = session.SessionData.WorldID;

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
                        await session.SendToClient(counter);
                    }
                }
                #endregion
            }
            catch (Exception EX)
            {
                Log.Error($"{EX.Message.ToString()}, GET_POS_INFO_FROM_GS", ConsoleColor.Red);
                return new PacketResult(packet, PacketResultType.Block);
            }
            return new PacketResult(packet, PacketResultType.Block);
        }

        #region ITEM LOCK AND PLAYER INFO
        private async Task<PacketResult> TARGET_PLAYER_ITEM_INFO(Packet packet, ISession session, object obj) 
        {
            try
            {
                byte ItemSlot = packet.ReadUInt8();

                int Len = packet.ReadInt32();
                List<byte> Bytes = new();
                for (int i = 0; i < Len; i++)
                {
                    byte p = packet.ReadUInt8();
                    Bytes.Add(p);
                }

                int ItemID = packet.ReadInt32();
                string SenderName = packet.ReadAscii();
                var pSession = ServerManager.AgentSessions?.FirstOrDefault(x => x.SessionData.Charname == SenderName);
                if (pSession != null)
                {
                    Packet itemlink = new Packet(0x5039);
                    itemlink.WriteUInt8(ItemSlot);
                    itemlink.WriteInt32(Len);
                    foreach (var data in Bytes)
                    {
                        itemlink.WriteUInt8(data);
                    }
                    itemlink.WriteInt32(ItemID);
                    itemlink.WriteAscii(session.SessionData.Charname); /// its my charname to sender
                    await pSession.SendToClient(itemlink);
                }
            }
            catch (Exception EX)
            {
                Log.Error($"{EX.Message.ToString()}, TARGET_PLAYER_ITEM_INFO", ConsoleColor.Red);
                return new PacketResult(packet, PacketResultType.Block);
            }
            return new PacketResult(packet, PacketResultType.Block);
        }
   
        private async Task<PacketResult> SERVER_ITEM_LOCK_INFO_LOCKED(Packet packet, ISession session, object obj) 
        {
            try
            {

                int LockedItemSlot = packet.ReadInt32();
                Int64 id64 = packet.ReadInt64();

                Packet p = new Packet(0xF200);
                p.WriteUInt8(0);
                p.WriteUInt8(LockedItemSlot);
                await session.SendToClient(p);




                string noticeMessage = RefManager.GetNoticeMessage("MSG_LOCK_SUCCESS");
                Packet stMsg = new Packet(0xF201);
                stMsg.WriteUnicode(noticeMessage);
                stMsg.WriteUInt8(LockedItemSlot);
                await session.SendToClient(stMsg);

                _ = Task.Run(() =>
                {
                    try
                    {
                        using (var connection = new SqlConnection(Program.Connectionstring))
                        {
                            connection.Open(); // OpenAsync() yerine senkron açma daha güvenli

                            string query = $"INSERT INTO _LockedItemList (ItemID64) VALUES({id64})";
                            using (var command = new SqlCommand(query, connection))
                            {
                                command.CommandTimeout = 600;
                                command.ExecuteNonQuery();
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Log.Error($"HandleHwidList hata: {ex.Message}");
                    }
                });


                //using (var connection = new SqlConnection(Program.Connectionstring))
                //{
                //    await connection.OpenAsync();
                   
                //    using (var command = new SqlCommand(query, connection))
                //    {
                //        await command.ExecuteNonQueryAsync();

                //    }
                //}
            }
            catch (Exception EX)
            {
                Log.Error($"{EX.Message.ToString()}, SERVER_LOCK_ITEM", ConsoleColor.Red);
                return new PacketResult(packet, PacketResultType.Block);
            }
            return new PacketResult(packet, PacketResultType.Block);
        }
        private async Task<PacketResult> SERVER_ITEM_LOCK_INFO_UNLOCKED(Packet packet, ISession session, object obj) 
        {
            try
            {
                int UnlockedItemSlot = packet.ReadInt32();
                Int64 id64 = packet.ReadInt64();


                Packet p = new Packet(0x5028);
                p.WriteUInt8(UnlockedItemSlot);
                await session.SendToClient(p);

                string noticeMessage = RefManager.GetNoticeMessage("MSG_ITEM_UNLOCKED");
                Packet stMsg = new Packet(0xF201);
                stMsg.WriteUnicode(noticeMessage);
                stMsg.WriteUInt8(UnlockedItemSlot);
                await session.SendToClient(stMsg);

                _ = Task.Run(() =>
                {
                    try
                    {
                        using (var connection = new SqlConnection(Program.Connectionstring))
                        {
                            connection.Open(); // OpenAsync() yerine senkron açma daha güvenli

                            string query = $"DELETE FROM _LockedItemList where ItemID64  = {id64}";
                            using (var command = new SqlCommand(query, connection))
                            {
                                command.CommandTimeout = 600;
                                command.ExecuteNonQuery();
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Log.Error($"HandleHwidList hata: {ex.Message}");
                    }
                });


                //using (var connection = new SqlConnection(Program.Connectionstring))
                //{
                //    await connection.OpenAsync();
                  
                //    using (var command = new SqlCommand(query, connection))
                //    {
                //        await command.ExecuteNonQueryAsync();

                //    }
                //}

            }
            catch (Exception EX)
            {
                Log.Error($"{EX.Message.ToString()}, SERVER_ITEM_LOCK_INFO_UNLOCKED", ConsoleColor.Red);
                return new PacketResult(packet, PacketResultType.Block);
            }
            return new PacketResult(packet, PacketResultType.Block);
        }
        #endregion

        private async Task<PacketResult> SERVER_ITEM_MOVE(Packet packet, ISession session, object obj) 
        {
            try
            {
                //byte successflag = packet.ReadUInt8();
                //if (successflag == 1)
                //{
                //    byte movementtype = packet.ReadUInt8();
                //    if (movementtype == 8)
                //    {
                //        byte itemTab = packet.ReadUInt8();
                //        byte itemSlot = packet.ReadUInt8();
                //        byte  numberOfslotsUsed = packet.ReadUInt8();
                //        byte toSlot = packet.ReadUInt8();
                //        byte toSlot2 = packet.ReadUInt8();
                //        ushort stackAmount = packet.ReadUInt16();
                //        using (var connection = new SqlConnection(Program.Connectionstring))
                //        {
                //            await connection.OpenAsync();
                //            string query = $"EXEC _OnItemPurchasedFromNPC_EDIT {session.SessionData.Charid}, {itemTab}, {itemSlot}, {numberOfslotsUsed}, {toSlot}";
                //            using (var command = new SqlCommand(query, connection))
                //            {
                //                await command.ExecuteNonQueryAsync();

                //            }
                //        }
                //        /// item tab 2
                //        /// item slot 0 
                //        /// ?? 1 
                //        /// ToSlot = 53  ?
                //        /// ToSlot2 = 196 ? 
                //        return new PacketResult();


                //    }
                //}
            }
            catch (Exception EX)
            {
                Log.Error($"{EX.Message.ToString()}, SERVER_ITEM_MOVE", ConsoleColor.Red);
            }
            return new PacketResult(packet, PacketResultType.Nothing);
        }
        private async Task<PacketResult> SERVER_ENTITY_STATE_UPDATE(Packet packet, ISession session, object obj) 
        {
            try
            {
                uint uniqueId = packet.ReadUInt32();
                if (session.SessionData.UniqueCharId != uniqueId)
                    return new PacketResult(packet, PacketResultType.Nothing);

                byte updateType = packet.ReadUInt8();
                byte updateState = packet.ReadUInt8();

                if (updateType == 4)
                {
                    session.SessionData.State.BodyState = (BodyState)updateState;
                }
            }
            catch (Exception EX)
            {
                Log.Error($"{EX.Message.ToString()}, SERVER_ENTITY_STATE_UPDATE", ConsoleColor.Red);
                return new PacketResult(packet, PacketResultType.Nothing);
            }
            return new PacketResult(packet, PacketResultType.Nothing);
        }

        #region Mob And Player Kill
        private async Task<PacketResult> SERVER_KILL_LOGGER(Packet packet, ISession session, object obj) 
        {
            try
            {
                int WorldID = packet.ReadInt32();
                int SettedWorld = WorldID % 65536;
                int RegionID = packet.ReadInt32();
                int KillerCharID = packet.ReadInt32();
                string KillerCharName = packet.ReadAscii();
                byte KillerPvpCape = packet.ReadUInt8();
                byte KillerJobState = packet.ReadUInt8();
                int KillerGuildID = packet.ReadInt32();
                string KillerGuildName = packet.ReadAscii();
                int DeadCharID = packet.ReadInt32();
                string DeadCharName = packet.ReadAscii();
                byte DeadPvpCape = packet.ReadUInt8();
                byte DeadJobState = packet.ReadUInt8();
                int DeadGuildID = packet.ReadInt32();
                string DeadGuildName = packet.ReadAscii();
                _ = Task.Run(() =>
                {
                    try
                    {
                        using var newConnection = new SqlConnection(Program.Connectionstring);
                        newConnection.Open();

                        var parameters = new DynamicParameters();
                        parameters.Add("@SettedWorld", SettedWorld);
                        parameters.Add("@RegionID", RegionID);
                        parameters.Add("@KillerCharID", KillerCharID);
                        parameters.Add("@KillerCharName", KillerCharName);
                        parameters.Add("@KillerPvpCape", KillerPvpCape);
                        parameters.Add("@KillerJobState", KillerJobState);
                        parameters.Add("@KillerGuildID", KillerGuildID);
                        parameters.Add("@KillerGuildName", KillerGuildName);
                        parameters.Add("@DeadCharID", DeadCharID);
                        parameters.Add("@DeadCharName", DeadCharName);
                        parameters.Add("@DeadPvpCape", DeadPvpCape);
                        parameters.Add("@DeadJobState", DeadJobState);
                        parameters.Add("@DeadGuildID", DeadGuildID);
                        parameters.Add("@DeadGuildName", DeadGuildName);

                        string sqlQuery = "EXEC sp_executesql N'_OnCharKillLog_EDIT @SettedWorld, @RegionID, @KillerCharID, @KillerCharName, @KillerPvpCape, " +
                                          "@KillerJobState, @KillerGuildID, @KillerGuildName, @DeadCharID, @DeadCharName, @DeadPvpCape, @DeadJobState, " +
                                          "@DeadGuildID, @DeadGuildName', N'@SettedWorld INT, @RegionID INT, @KillerCharID INT, @KillerCharName NVARCHAR(50), " +
                                          "@KillerPvpCape INT, @KillerJobState INT, @KillerGuildID INT, @KillerGuildName NVARCHAR(50), @DeadCharID INT, " +
                                          "@DeadCharName NVARCHAR(50), @DeadPvpCape INT, @DeadJobState INT, @DeadGuildID INT, @DeadGuildName NVARCHAR(50)', " +
                                          "@SettedWorld, @RegionID, @KillerCharID, @KillerCharName, @KillerPvpCape, @KillerJobState, " +
                                          "@KillerGuildID, @KillerGuildName, @DeadCharID, @DeadCharName, @DeadPvpCape, @DeadJobState, @DeadGuildID, @DeadGuildName";

                        newConnection.Execute(sqlQuery, parameters); // Parametreleri güvenli bir şekilde geçiriyoruz.

                        //Log.Warning($"Procedure '_OnCharKillLog_EDIT' executed successfully.");
                    }
                    catch (Exception ex)
                    {
                        //Log.Warning($"[CommandID] Prosedür çalıştırılırken hata: {ex.Message}");
                    }
                });



            }
            catch (Exception EX)
            {
                Log.Error($"{EX.Message.ToString()}, SERVER_KILL_LOGGER", ConsoleColor.Red);
                return new PacketResult(packet, PacketResultType.Block);
            }
            return new PacketResult(packet, PacketResultType.Block);
        }
        private async Task<PacketResult> UNIQUE_DPS(Packet packet, ISession session, object obj)
        {
            try
            {
                ConcurrentDictionary<string, int> LiveDps = new ConcurrentDictionary<string, int>();
                int MobID = packet.ReadInt32();//mobID
                int cont = packet.ReadInt32();//atack yapan kişi sayısı
                for (int i = 1; i <= cont; i++)
                {
                    int PlayerGameID = packet.ReadInt32();
                    int Atackvalue = packet.ReadInt32();//atack value

                    string GuildNames = await ServerManager.GetCharnamebyUniqueId(PlayerGameID);

                    if (GuildNames != "")
                        LiveDps.TryAdd(GuildNames, Atackvalue);
                }
                if (LiveDps.Count != 0)
                {
                    Packet packets = new Packet(0x177F);

                    packets.WriteInt32(MobID);
                    packets.WriteUInt8(LiveDps.Count);
                    int i = 0;
                    var top5 = LiveDps.OrderByDescending(o => o.Value).ToList().Take(8);
                    foreach (var line in top5)
                    {
                        packets.WriteAscii(line.Key);
                        packets.WriteAscii(AgentServer.FormatNumber(line.Value));
                        i++;
                    }
                    await AgentServer.BroadcastPacket(packets);
                    
                }

                return new PacketResult(packet, PacketResultType.Block);
            }
            catch(Exception EX)
            {
                Log.Error($"{EX.Message.ToString()}, DPSMETER", ConsoleColor.Red);
                return new PacketResult(packet, PacketResultType.Block);
            }
        }
        private async Task<PacketResult> SERVER_MOB_KILL_LOGGER(Packet packet, ISession session, object obj)
        {
            try
            {
                int MonsterClass = packet.ReadInt32();
                int MobID = packet.ReadInt32();
                ushort RegionID = packet.ReadUInt16();
                float X = packet.ReadFloat();
                float Y = packet.ReadFloat();
                float Z = packet.ReadFloat();
                int WorldID = packet.ReadInt32();
                int SettedWorld = WorldID % 65536;
                //Log.Warning(MobID.ToString());
                if (MonsterClass == 3)
                {
                    ConcurrentDictionary<string, int> LiveDps = new ConcurrentDictionary<string, int>();
                    int cont = packet.ReadInt32();//atack yapan kişi sayısı
                    for (int i = 1; i <= cont; i++)
                    {
                        int PlayerGameID = packet.ReadInt32();
                        int Atackvalue = packet.ReadInt32();//atack value

                        string GuildNames = await ServerManager.GetCharnamebyUniqueId(PlayerGameID);

                        if (GuildNames != "")
                            LiveDps.TryAdd(GuildNames, Atackvalue);
                    }
                    DateTime now = DateTime.UtcNow;
                    long unixTimestamp = (long)(now - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;

                    if (RefManager.UniqueLog.ContainsKey(MobID))
                    {
                        RefManager.UniqueLog[MobID].State = 0;
                        RefManager.UniqueLog[MobID].KillerName = session.SessionData.Charname;
                        RefManager.UniqueLog[MobID].Time = unixTimestamp;

                        // Dönüşümler sadece burada, kayıt yaparken yapılıyor
                        RefManager.UniqueLog[MobID].KilledRegionID = RegionID;
                        RefManager.UniqueLog[MobID].KilledX = X;
                        RefManager.UniqueLog[MobID].KilledY = Y;
                        RefManager.UniqueLog[MobID].KilledZ = Z;
                        if (LiveDps.Count != 0)
                        {
                            foreach (var line in LiveDps)
                            {
                                if (!RefManager.UniqueLog[MobID].DMGMETER.ContainsKey(line.Key))
                                {
                                    RefManager.UniqueLog[MobID].DMGMETER.TryAdd(line.Key, line.Value);
                                }
                            }
                        }
                    }
                    else
                    {
                        var newlog = new _UniqueHistory();
                        newlog.UniqueID = MobID;
                        newlog.State = 0;
                        newlog.KillerName = "";
                        newlog.Time = unixTimestamp;
                        newlog.KilledRegionID = RegionID;
                        newlog.KilledX = X;
                        newlog.KilledY = Y;
                        newlog.KilledZ = Z;
                        newlog.DMGMETER = new();
                        if (LiveDps.Count != 0)
                        {
                            foreach (var line in LiveDps)
                            {

                                newlog.DMGMETER.TryAdd(line.Key, line.Value);
                            }
                        }
                        RefManager.UniqueLog.TryAdd(MobID, newlog);
                    }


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
                            pck.WriteAscii(AgentServer.FormatNumber(dps.Value));
                        }
                    }
                    else
                    {
                        pck.WriteUInt8(0); // Boş bir liste olduğunu belirtir
                    }

                    await ServerManager.BroadcastPacket(pck);
                }
                else
                {
                    if (RefManager.m_RefLoggerMobKill.Contains(MobID)) /// KONTROL
                    {
                        _ = Task.Run(() =>
                        {
                            try
                            {
                                using var newConnection = new SqlConnection(Program.Connectionstring);
                                newConnection.Open();
                                string query = $"EXEC _HandleMobKilled {MobID}, {SettedWorld}, " +
                                $"{RegionID}, {X.ToString(CultureInfo.InvariantCulture)}, " +
                                $"{Y.ToString(CultureInfo.InvariantCulture)}, " +
                                $"{Z.ToString(CultureInfo.InvariantCulture)}, " +
                                $"{session.SessionData.Charid}, '{session.SessionData.Charname}'";
                                // Zaman aşımını artırarak prosedürü çalıştır
                                var sqlCommand = new SqlCommand(query, newConnection)
                                {
                                    CommandTimeout = 600 // 600 saniye (10 dakika)
                                };

                                sqlCommand.ExecuteNonQuery();

                            }
                            catch (Exception ex)
                            {
                                Console.Write(ex.Message.ToString());
                            }
                        });
                    }
                }


                return new PacketResult(PacketResultType.Block);
            }
            catch (Exception ex)
            {

                Log.Warning(ex.Message.ToString());
                return new PacketResult(PacketResultType.Block);
            }
        }
        #endregion
    }
}
