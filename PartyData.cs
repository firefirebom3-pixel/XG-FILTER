using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Dapper;
using JTGuard.Database.Models;
using JTGuard.Helpers;
using JTGuard.PacketHandlerManager;
using JTGuard.ServerManagers;
using JTGuard.SessionManager;
using Microsoft.Data.SqlClient;
using Serilog;
using SilkroadSecurityAPI;
using XFilterV2.Helpers;

namespace JTGuard.Server.AgentPacketHandler
{
    public partial class PartyData
    {
        public PartyData(AgentServer AgentServer, IPacketHandler PacketHandler)
        {
            PacketHandler.RegisterModuleHandler(0xB067, SERVER_JOINED_PARTY);
            PacketHandler.RegisterModuleHandler(0xB060, SERVER_CREATED_PARTY);
            PacketHandler.RegisterModuleHandler(0xB069, SERVER_PARTY_MATCHING_CREATED);
            PacketHandler.RegisterModuleHandler(0x3065, HandlePartyInfoAck);

            PacketHandler.RegisterModuleHandler(0x3864, HandlePartyUpdate);

            PacketHandler.RegisterClientHandler(0x7069, CLIENT_AGENT_PARTY_MATCHING_FORM_REQUEST);
            PacketHandler.RegisterClientHandler(0x7060, CLIENT_AGENT_PARTY_CREATE_REQUEST);
            PacketHandler.RegisterClientHandler(0x706D, CLIENT_AGENT_PARTY_MATCHING_JOIN_REQUEST);
            PacketHandler.RegisterClientHandler(0x7062, CLIENT_AGENT_PARTY_INVITE_REQUEST);
            PacketHandler.RegisterClientHandler(0x7061, PARTY_LEAVE_REQUEST);
            PacketHandler.RegisterClientHandler(0x7063, PARTY_BAN_REQUEST);
        }

        private async Task<PacketResult> PARTY_LEAVE_REQUEST(Packet packet, ISession session, object obj)
        {
            try
            {

                if (session.SessionData.WorldID == 99)
                {
                    await ServerManager.sendNotice(session, NoticeType.WARNING, "You cannot withdraw from the party when inside the dungeon.");
                    return new PacketResult(PacketResultType.Block);
                }


            }
            catch (Exception EX)
            {
                Log.Warning(EX.Message.ToString() + "PARTY_LEAVE_REQUEST");
            }
            return new PacketResult(PacketResultType.Nothing);
        }
        private async Task<PacketResult> PARTY_BAN_REQUEST(Packet packet, ISession session, object obj)
        {
            try
            {
                uint memberjid = packet.ReadUInt32();
                if (session.SessionData.WorldID == 99)
                {
                    await ServerManager.sendNotice(session, NoticeType.WARNING, "You cannot disband the party not kick out party members when inside the dungeon.");
                    return new PacketResult(PacketResultType.Block);
                }


            }
            catch (Exception EX)//
            {
                Log.Warning(EX.Message.ToString() + "PARTY_BAN_REQUEST");
            }
            return new PacketResult(PacketResultType.Nothing);
        }

        private async Task<PacketResult> CLIENT_AGENT_PARTY_INVITE_REQUEST(Packet packet, ISession session, object obj)
        {
            try
            {
                uint Target = packet.ReadUInt32();
                if (_serverSettings.ASIA_PT_EU)
                {
                    var x3 = ServerManager.AgentSessions.FirstOrDefault(x => x.SessionData.UniqueCharId == Target);
                    if (x3 != null)
                    {
                        if ((x3.SessionData.EUChar && !session.SessionData.EUChar) || (!x3.SessionData.EUChar && session.SessionData.EUChar))
                        {
                            string noticeMessage = "Kh«ng ThÓ Vµo Chung Nhãm China/Eu Khi §ang §ua Top.!";
                            Packet stMsg = new Packet(0x168A);
                            stMsg.WriteUInt8(2); // 2 = xanh
                            stMsg.WriteUnicode(noticeMessage);
                            await session.SendToClient(stMsg);
                            return new PacketResult(PacketResultType.Block);
                        }
                    }
                }
                if (RefManager.m_RefEventMapSettings.ContainsKey(session.SessionData.LatestRegion))
                {
                    if (RefManager.m_RefEventMapSettings[session.SessionData.LatestRegion].DisableParty || RefManager.m_RefEventMapSettings[session.SessionData.LatestRegion].HideName)
                    {
                        string noticeMessage = RefManager.GetNoticeMessage("MSG_PARTY_DISABLED");
                        Packet stMsg = new Packet(0x168A);
                        stMsg.WriteUInt8(NoticeType.WARNING);
                        stMsg.WriteUnicode(noticeMessage);
                        await session.SendToClient(stMsg);
                        return new PacketResult(PacketResultType.Block);
                    }
                }
                else if (RefManager.m_RefEventMapSettings.ContainsKey(session.SessionData.WorldID))
                {
                    if (RefManager.m_RefEventMapSettings[session.SessionData.WorldID].DisableParty || RefManager.m_RefEventMapSettings[session.SessionData.WorldID].HideName)
                    {
                        string noticeMessage = RefManager.GetNoticeMessage("MSG_PARTY_DISABLED");
                        Packet stMsg = new Packet(0x168A);
                        stMsg.WriteUInt8(NoticeType.WARNING);
                        stMsg.WriteUnicode(noticeMessage);
                        await session.SendToClient(stMsg);
                        return new PacketResult(PacketResultType.Block);
                    }
                }
            }
            catch (Exception EX)
            {
                Log.Warning(EX.Message.ToString() + "CLIENT_AGENT_PARTY_MATCHING_FORM_REQUEST");
            }

            return new PacketResult();
        }
        private async Task<PacketResult> CLIENT_AGENT_PARTY_MATCHING_FORM_REQUEST(Packet packet, ISession session, object obj)
        {
            try
            {
                if (RefManager.m_RefEventMapSettings.ContainsKey(session.SessionData.LatestRegion))
                {
                    if (RefManager.m_RefEventMapSettings[session.SessionData.LatestRegion].DisableParty || RefManager.m_RefEventMapSettings[session.SessionData.LatestRegion].HideName)
                    {
                        string noticeMessage = RefManager.GetNoticeMessage("MSG_PARTY_DISABLED");
                        Packet stMsg = new Packet(0x168A);
                        stMsg.WriteUInt8(NoticeType.WARNING);
                        stMsg.WriteUnicode(noticeMessage);
                        await session.SendToClient(stMsg);
                        return new PacketResult(PacketResultType.Block);
                    }
                }
                else if (RefManager.m_RefEventMapSettings.ContainsKey(session.SessionData.WorldID))
                {
                    if (RefManager.m_RefEventMapSettings[session.SessionData.WorldID].DisableParty || RefManager.m_RefEventMapSettings[session.SessionData.WorldID].HideName)
                    {
                        string noticeMessage = RefManager.GetNoticeMessage("MSG_PARTY_DISABLED");
                        Packet stMsg = new Packet(0x168A);
                        stMsg.WriteUInt8(NoticeType.WARNING);
                        stMsg.WriteUnicode(noticeMessage);
                        await session.SendToClient(stMsg);
                        return new PacketResult(PacketResultType.Block);
                    }
                }
            }
            catch (Exception EX)
            {
                Log.Warning(EX.Message.ToString() + "CLIENT_AGENT_PARTY_MATCHING_FORM_REQUEST");
            }

            return new PacketResult();
        }
        private async Task<PacketResult> CLIENT_AGENT_PARTY_CREATE_REQUEST(Packet packet, ISession session, object obj)
        {
            uint Target = packet.ReadUInt32();
            if (_serverSettings.ASIA_PT_EU)
            {
                var x3 = ServerManager.AgentSessions.FirstOrDefault(x => x.SessionData.UniqueCharId == Target);
                if (x3 != null)
                {
                    if ((x3.SessionData.EUChar && !session.SessionData.EUChar) || (!x3.SessionData.EUChar && session.SessionData.EUChar))
                    {
                        string noticeMessage = "Kh«ng ThÓ Vµo Chung Nhãm China/Eu Khi §ang §ua Top.!";
                        Packet stMsg = new Packet(0x168A);
                        stMsg.WriteUInt8(2); // 2 = xanh
                        stMsg.WriteUnicode(noticeMessage);
                        await session.SendToClient(stMsg);
                        return new PacketResult(PacketResultType.Block);
                    }
                }
            }

            if (RefManager.m_RefEventMapSettings.ContainsKey(session.SessionData.LatestRegion))
            {
                if (RefManager.m_RefEventMapSettings[session.SessionData.LatestRegion].DisableParty || RefManager.m_RefEventMapSettings[session.SessionData.LatestRegion].HideName)
                {
                    string noticeMessage = RefManager.GetNoticeMessage("MSG_PARTY_DISABLED");
                    Packet stMsg = new Packet(0x168A);
                    stMsg.WriteUInt8(NoticeType.WARNING);
                    stMsg.WriteUnicode(noticeMessage);
                    await session.SendToClient(stMsg);
                    return new PacketResult(PacketResultType.Block);
                }
            }
            else if (RefManager.m_RefEventMapSettings.ContainsKey(session.SessionData.WorldID))
            {
                if (RefManager.m_RefEventMapSettings[session.SessionData.WorldID].DisableParty || RefManager.m_RefEventMapSettings[session.SessionData.WorldID].HideName)
                {
                    string noticeMessage = RefManager.GetNoticeMessage("MSG_PARTY_DISABLED");
                    Packet stMsg = new Packet(0x168A);
                    stMsg.WriteUInt8(NoticeType.WARNING);
                    stMsg.WriteUnicode(noticeMessage);
                    await session.SendToClient(stMsg);
                    return new PacketResult(PacketResultType.Block);
                }
            }

            return new PacketResult();
        }
        private async Task<PacketResult> CLIENT_AGENT_PARTY_MATCHING_JOIN_REQUEST(Packet packet, ISession session, object obj)
        {
            uint race = packet.ReadUInt32();
            if (_serverSettings.ASIA_PT_EU)
            {
                if ((!session.SessionData.EUChar && race > 1933) || (session.SessionData.EUChar && race < 1933))
                {
                    string noticeMessage = "Kh«ng ThÓ Vµo Chung Nhãm China/Eu Khi §ang §ua Top.!";
                    Packet stMsg = new Packet(0x168A);
                    stMsg.WriteUInt8(2); // 2 = xanh
                    stMsg.WriteUnicode(noticeMessage);
                    await session.SendToClient(stMsg);
                    return new PacketResult(PacketResultType.Block);
                }
            }
            if (RefManager.m_RefEventMapSettings.ContainsKey(session.SessionData.LatestRegion))
            {
                if (RefManager.m_RefEventMapSettings[session.SessionData.LatestRegion].DisableParty || RefManager.m_RefEventMapSettings[session.SessionData.LatestRegion].HideName)
                {
                    string noticeMessage = RefManager.GetNoticeMessage("MSG_PARTY_DISABLED");
                    Packet stMsg = new Packet(0x168A);
                    stMsg.WriteUInt8(NoticeType.WARNING);
                    stMsg.WriteUnicode(noticeMessage);
                    await session.SendToClient(stMsg);
                    return new PacketResult(PacketResultType.Block);
                }
            }
            else if (RefManager.m_RefEventMapSettings.ContainsKey(session.SessionData.WorldID))
            {
                if (RefManager.m_RefEventMapSettings[session.SessionData.WorldID].DisableParty || RefManager.m_RefEventMapSettings[session.SessionData.WorldID].HideName)
                {
                    string noticeMessage = RefManager.GetNoticeMessage("MSG_PARTY_DISABLED");
                    Packet stMsg = new Packet(0x168A);
                    stMsg.WriteUInt8(NoticeType.WARNING);
                    stMsg.WriteUnicode(noticeMessage);
                    await session.SendToClient(stMsg);
                    return new PacketResult(PacketResultType.Block);
                }
            }
            return new PacketResult();
        }
        private async Task<PacketResult> HandlePartyUpdate(Packet packet, ISession session, object obj)
        {
            try
            {
                var eUpdateType = (E_PARTY_UPDATE_TYPE)packet.ReadUInt8();

                if (eUpdateType == E_PARTY_UPDATE_TYPE.DISMISSED)
                {
                    //CPartyMgr.RemoveParty(nMyPartyID);

                    session.SessionData.IsInParty = false;
                    session.SessionData.IsPartyMaster = false;
                    _ = Task.Run(() =>
                    {
                        try
                        {
                            using (var connection = new SqlConnection(Program.Connectionstring))
                            {
                                connection.Open(); // OpenAsync() yerine senkron açma daha güvenli

                                string query = $"IF EXISTS (SELECT 1 FROM _PartyData WITH (NOLOCK) WHERE CharID = {session.SessionData.Charid}) " +
                                               $"BEGIN DELETE FROM _PartyData WHERE CharID = {session.SessionData.Charid} END";

                                using (var command = new SqlCommand(query, connection))
                                {
                                    command.CommandTimeout = 600;
                                    command.ExecuteNonQuery();
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            Log.Error($"_PartyData DELETE işleminde hata: {ex.Message}");
                        }
                    });
                    return new PacketResult(packet, PacketResultType.Nothing);
                }

                if (eUpdateType == E_PARTY_UPDATE_TYPE.MEMBER_LEFT)
                {
                    //NOTE: can get member by party id &member index but not needed atm actually needed ^ ^
                    var nMemberID = packet.ReadUInt32();
                    var eLeaveType = (E_PARTY_LEAVE_TYPE)packet.ReadUInt8();
                    //CPartyMgr.TryGetPartyMemberByMemberID(out SPartyMemberInfo res, nMyPartyID, nMemberID);
                    if (nMemberID == session.SessionData.JID)
                    {
                        session.SessionData.IsInParty = false;
                        session.SessionData.IsPartyMaster = false;
                        _ = Task.Run(() =>
                        {
                            try
                            {
                                using (var connection = new SqlConnection(Program.Connectionstring))
                                {
                                    connection.Open(); // OpenAsync() yerine senkron açma daha güvenli

                                    string query = $"IF EXISTS (SELECT 1 FROM _PartyData WITH (NOLOCK) WHERE CharID = {session.SessionData.Charid}) " +
                                                   $"BEGIN DELETE FROM _PartyData WHERE CharID = {session.SessionData.Charid} END";

                                    using (var command = new SqlCommand(query, connection))
                                    {
                                        command.CommandTimeout = 600;
                                        command.ExecuteNonQuery();
                                    }
                                }
                            }
                            catch (Exception ex)
                            {
                                Log.Error($"_PartyData DELETE işleminde hata: {ex.Message}");
                            }
                        });
                    }
                    return new PacketResult(packet, PacketResultType.Nothing);
                }

                if (eUpdateType == E_PARTY_UPDATE_TYPE.LEADER_CHANGE)
                {
                    var nLeaderJID = packet.ReadUInt32();
                    int isMaster = (session.SessionData.JID == nLeaderJID) ? 1 : 0;
                    session.SessionData.IsPartyMaster = isMaster == 1;
                    if (nLeaderJID == session.SessionData.JID)
                    {
                        try
                        {
                            using (var connection = new SqlConnection(Program.Connectionstring))
                            {
                                await connection.OpenAsync();

                                int PartyID = await connection.QueryFirstOrDefaultAsync<int>(
                                    "SELECT PartyID FROM _PartyData WITH (NOLOCK) WHERE CharID = @CharID",
                                    new { CharID = session.SessionData.Charid }); // Dapper ile parametre geçiliyor

                                if (PartyID > 0)
                                {
                                    string query = @"
                                    IF EXISTS (SELECT 1 FROM _PartyData WHERE PartyID = @PartyID)
                                    BEGIN
                                        UPDATE _PartyData SET IsMaster = 0 WHERE PartyID = @PartyID;
                                        UPDATE _PartyData SET IsMaster = 1 WHERE PartyID = @PartyID AND CharID = @NewLeaderID;
                                    END";

                                    await connection.ExecuteAsync(query, new
                                    {
                                        PartyID = PartyID,
                                        NewLeaderID = session.SessionData.Charid // Parametre değerleri
                                    });
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            Log.Error($"_PartyData UPDATE işleminde hata: {ex.Message}");
                        }
                    }

                    //CPartyMgr.UpdatePartyLeader(nMyPartyID, nLeaderID);
                    return new PacketResult(packet, PacketResultType.Nothing);
                }
                return new PacketResult(packet, PacketResultType.Nothing);
            }
            catch (Exception ex)
            {
                Log.Warning("HandlePartyUpdate Hata oluştu: " + ex.Message);
                return new PacketResult(packet, PacketResultType.Nothing);
            }
        }
        private async Task<PacketResult> HandlePartyInfoAck(Packet packet, ISession session, object obj)
        {
            try
            {
                SPartyMemberInfo stMemberInfo = new();
                packet.ReadUInt8(); //skip 0xFF
                var nPartyID = packet.ReadUInt32();
                var nLeaderJID = packet.ReadUInt32();
                var eSettingFlags = (E_PARTY_SETTINGS_FLAG)packet.ReadUInt8();

                int isMaster = (session.SessionData.JID == nLeaderJID) ? 1 : 0;
                session.SessionData.IsPartyMaster = isMaster == 1;

                if (!session.SessionData.IsInParty)
                {
                    _ = Task.Run(() =>
                    {
                        try
                        {
                            using (var connection = new SqlConnection(Program.Connectionstring))
                            {
                                connection.Open(); // OpenAsync() yerine senkron açma daha güvenli

                                string query = $"IF NOT EXISTS (SELECT 1 FROM _PartyData WITH (NOLOCK) WHERE CharID = {session.SessionData.Charid}) " +
                                               $"BEGIN INSERT INTO _PartyData (PartyID, CharID, CharName, PartyType, IsMaster, JobStatus, UpdatedAt) VALUES " +
                                               $"({nPartyID}, {session.SessionData.Charid}, '{session.SessionData.Charname}', {eSettingFlags}, {isMaster}, " +
                                               $"{session.SessionData.JobType}, '{DateTime.Now:yyyy-MM-dd HH:mm:ss}') END";

                                using (var command = new SqlCommand(query, connection))
                                {
                                    command.CommandTimeout = 600;
                                    command.ExecuteNonQuery();
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            Log.Error($"_PartyData INSERT işleminde hata: {ex.Message}");
                        }
                    });
                    session.SessionData.IsInParty = true;
                }


                //uint MyMemberID = 0;
                //var btMemberCount = packet.ReadUInt8();
                //for (int i = 0; i < btMemberCount; i++)
                //{
                //    packet.ReadUInt8(); // Skip 0xFF
                //    var nMemberID = packet.ReadUInt32(); // That seems to be account JID
                //    var strName = packet.ReadAscii();
                //    var nRefObjID = packet.ReadUInt32();
                //    var btLevel = packet.ReadUInt8();
                //    var btHpMana = packet.ReadUInt8(); // Union struct, 4 bits hp, 4 bits mp, 0 - 10 iirc
                //    stMemberInfo.stPos.ParseFromMsg(packet, true);
                //    var strGuildName = packet.ReadAscii();
                //    packet.ReadUInt8(); // Skip 0x04
                //    var nMasteryId1 = packet.ReadUInt32();
                //    var nMasteryId2 = packet.ReadUInt32();
                //    if (strName == session.SessionData.Charname)
                //    {
                //        MyMemberID = nMemberID;
                //    }
                //}

                //if(MyMemberID != 0)
                //{

                //}


                //session.SessionData.PartyMemberID = MyMemberID;
                return new PacketResult(packet, PacketResultType.Nothing);
            }
            catch (Exception ex)
            {
                Log.Warning("HandlePartyInfoAck Hata oluştu: " + ex.Message);
                return new PacketResult(packet, PacketResultType.Nothing);
            }
        }
        private async Task<PacketResult> SERVER_PARTY_MATCHING_CREATED(Packet packet, ISession session, PacketData data)
        {
            try
            {
                var btResult = packet.ReadUInt8(); // 1   byte    result
                if (btResult == 0x01)
                {
                    int nMatchingID = packet.ReadInt32();
                    _ = Task.Run(() =>
                    {
                        try
                        {
                            using (var connection = new SqlConnection(Program.Connectionstring))
                            {
                                connection.Open(); // OpenAsync() yerine senkron açma daha güvenli

                                using (var command = new SqlCommand(
                                    "EXEC _OnPartyMatchingCreated_EDIT @CharID, @CharName, @CurrentRegionId, @CurrentWorldId, @PartyNo", connection))
                                {
                                    command.Parameters.AddWithValue("@CharID", session.SessionData.Charid);
                                    command.Parameters.AddWithValue("@CharName", session.SessionData.Charname);
                                    command.Parameters.AddWithValue("@CurrentRegionId", Convert.ToInt16(session.SessionData.LatestRegion));
                                    command.Parameters.AddWithValue("@CurrentWorldId", session.SessionData.WorldID);
                                    command.Parameters.AddWithValue("@PartyNo", nMatchingID);
                                    command.CommandTimeout = 600;

                                    command.ExecuteNonQuery();
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            Log.Error($"_OnPartyMatchingCreated_EDIT işleminde hata: {ex.Message}");
                        }
                    });

                }
            }
            catch (Exception EX)
            {
                Log.Fatal(EX.Message.ToString() + "SERVER_PARTY_MATCHING_CREATED");
            }

            return new PacketResult();
        }
        private async Task<PacketResult> SERVER_CREATED_PARTY(Packet packet, ISession session, object obj)
        {
            try
            {
                byte successflag = packet.ReadUInt8();
                if (successflag == 1)
                {
                    _ = Task.Run(() =>
                    {
                        try
                        {
                            using (var connection = new SqlConnection(Program.Connectionstring))
                            {
                                connection.Open(); // OpenAsync() yerine senkron açma daha güvenli

                                using (var command = new SqlCommand(
                                    "EXEC _OnPartyJoined_EDIT @CharID, @CharName, @CurrentRegionId, @CurrentWorldId, @PVPState, @CurrentJobType", connection))
                                {
                                    command.Parameters.AddWithValue("@CharID", session.SessionData.Charid);
                                    command.Parameters.AddWithValue("@CharName", session.SessionData.Charname);
                                    command.Parameters.AddWithValue("@CurrentRegionId", Convert.ToInt16(session.SessionData.LatestRegion));
                                    command.Parameters.AddWithValue("@CurrentWorldId", session.SessionData.WorldID);
                                    command.Parameters.AddWithValue("@PVPState", Convert.ToByte(session.SessionData.State.PvpCape));
                                    command.Parameters.AddWithValue("@CurrentJobType", session.SessionData.JobType);
                                    command.CommandTimeout = 600;

                                    command.ExecuteNonQuery();
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            Log.Error($"_OnPartyJoined_EDIT işleminde hata: {ex.Message}");
                        }
                    });

                }

            }
            catch (Exception ex)
            {
                Log.Error(ex.Message.ToString() + "SERVER_CREATED_PARTY");
            }

            return new PacketResult();
        }
        private async Task<PacketResult> SERVER_JOINED_PARTY(Packet packet, ISession session, object obj)
        {
            try
            {
                byte successflag = packet.ReadUInt8();
                if (successflag == 1)
                {
                    _ = Task.Run(() =>
                    {
                        try
                        {
                            using (var connection = new SqlConnection(Program.Connectionstring))
                            {
                                connection.Open(); // OpenAsync() yerine senkron açma daha güvenli

                                using (var command = new SqlCommand(
                                    "EXEC _OnPartyJoined_EDIT @CharID, @CharName, @CurrentRegionId, @CurrentWorldId, @PVPState, @CurrentJobType", connection))
                                {
                                    command.Parameters.AddWithValue("@CharID", session.SessionData.Charid);
                                    command.Parameters.AddWithValue("@CharName", session.SessionData.Charname);
                                    command.Parameters.AddWithValue("@CurrentRegionId", Convert.ToInt16(session.SessionData.LatestRegion));
                                    command.Parameters.AddWithValue("@CurrentWorldId", session.SessionData.WorldID);
                                    command.Parameters.AddWithValue("@PVPState", Convert.ToByte(session.SessionData.State.PvpCape));
                                    command.Parameters.AddWithValue("@CurrentJobType", Convert.ToByte(session.SessionData.JobType));
                                    
                                    
                                    command.CommandTimeout = 600;

                                    command.ExecuteNonQuery();
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            Log.Error($"_OnPartyJoined_EDIT işleminde hata: {ex.Message}");
                        }
                    });
                }

            }
            catch (Exception ex)
            {
                Log.Error(ex.Message.ToString() + "SERVER_JOINED_PARTY");
            }

            return new PacketResult();
        }
    }
}