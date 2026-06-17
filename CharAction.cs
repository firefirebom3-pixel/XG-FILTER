using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using JTGuard.Database.Models;
using JTGuard.Helpers;
using JTGuard.PacketHandlerManager;
using JTGuard.Server;
using JTGuard.ServerManagers;
using JTGuard.SessionManager;
using Microsoft.Data.SqlClient;
using Serilog;
using SilkroadSecurityAPI;

namespace JTGuard.Servers.PacketHandler
{
    public partial class CharAction
    {
        public CharAction(AgentServer agentServer, IPacketHandler packetHandler)
        {
            packetHandler.RegisterClientHandler(0x7074, CLIENT_CHARACTER_ACTION_REQUEST); // Snow Shield fix
            packetHandler.RegisterClientHandler(0x3053, CHARACTER_GETUP_REQUEST);
            packetHandler.RegisterClientHandler(0x705A, AGENT_TELEPORT_USE);
            packetHandler.RegisterClientHandler(0x7081, AGENT_EXCHANGE_START);
            packetHandler.RegisterClientHandler(0x70A7, CLIENT_PLAYER_BERSERK); // Zerk Exploit - 0x70A7 - https://www.elitepvpers.com/forum/sro-pserver-guides-releases/3991992-release-invincible-avatar-magopt-exploit-3.html
            packetHandler.RegisterClientHandler(0x7021, CLIENT_MOVE_REQUEST); // Thêm handler cho move
            packetHandler.RegisterClientHandler(0x70c5, CLIENT_PET_MOVE_REQUEST); // Pet move
        }
        private async Task<PacketResult> CLIENT_PLAYER_BERSERK(Packet packet, ISession session, object obj)
        {
            var flag = packet.ReadUInt8();
            if (flag == 1)
            {
                if (RefManager.m_RefEventMapSettings.ContainsKey(session.SessionData.LatestRegion))
                {
                    if (RefManager.m_RefEventMapSettings[session.SessionData.LatestRegion].DisableZerk)
                    {
                        string noticeMessage = RefManager.GetNoticeMessage("MSG_ZERK_DISABLED");
                        Packet stMsg = new Packet(0x168A);
                        stMsg.WriteUInt8(NoticeType.WARNING);
                        stMsg.WriteUnicode(noticeMessage);
                        await session.SendToClient(stMsg);
                        return new PacketResult(PacketResultType.Block);
                    }
                }
                else if (RefManager.m_RefEventMapSettings.ContainsKey(session.SessionData.WorldID))
                {
                    if (RefManager.m_RefEventMapSettings[session.SessionData.WorldID].DisableZerk)
                    {
                        string noticeMessage = RefManager.GetNoticeMessage("MSG_ZERK_DISABLED");
                        Packet stMsg = new Packet(0x168A);
                        stMsg.WriteUInt8(NoticeType.WARNING);
                        stMsg.WriteUnicode(noticeMessage);
                        await session.SendToClient(stMsg);
                        return new PacketResult(PacketResultType.Block);
                    }
                }

                if (session.SessionData.WorldID >= 2 && session.SessionData.WorldID <= 9)
                {
                    int gecensaniye = Convert.ToInt32(DateTime.Now.Subtract(session.SessionData.LAST_ZERK_TIME).TotalSeconds);
                    if (gecensaniye < _serverSettings.FtwZerkDelay)
                    {
                        int kalanSaniye = _serverSettings.FtwZerkDelay - gecensaniye;
                        string noticeMessage = string.Format(RefManager.GetNoticeMessage("MSG_ZERK_DELAY"), kalanSaniye);
                        Packet stMsg = new Packet(0x168A);
                        stMsg.WriteUInt8(NoticeType.WARNING);
                        stMsg.WriteUnicode(noticeMessage);
                        await session.SendToClient(stMsg);
                        return new PacketResult(PacketResultType.Block);
                    }
                }
                if(session.SessionData.JobType != 4)
                {
                    int gecensaniye = Convert.ToInt32(DateTime.Now.Subtract(session.SessionData.LAST_ZERK_TIME).TotalSeconds);
                    if (gecensaniye < _serverSettings.JobZerkDelay)
                    {
                        int kalanSaniye = _serverSettings.JobZerkDelay - gecensaniye;
                        string noticeMessage = string.Format(RefManager.GetNoticeMessage("MSG_ZERK_DELAY"), kalanSaniye);
                        Packet stMsg = new Packet(0x168A);
                        stMsg.WriteUInt8(NoticeType.WARNING);
                        stMsg.WriteUnicode(noticeMessage);
                        await session.SendToClient(stMsg);
                        return new PacketResult(PacketResultType.Block);
                    }
                }
                return new PacketResult();
            }
            else
            {

                Log.Warning($"EXPLOIT {session.SessionData.Charname}({packet.Opcode}) tried to use INVIS EXPLOIT!");

                return new PacketResult(PacketResultType.Disconnect);
            }
        }
        private async Task<PacketResult> AGENT_EXCHANGE_START(Packet packet, ISession session, object obj)
        {
            try
            {

                if(_serverSettings.DisableExchangeInFtw)
                {
                    if (session.SessionData.WorldID >= 2 && session.SessionData.WorldID <= 9)
                    {
                        string noticeMessage = RefManager.GetNoticeMessage("EX_DISABLE_FTW");
                        Packet stMsg = new Packet(0x168A);
                        stMsg.WriteUInt8(NoticeType.WARNING);
                        stMsg.WriteUnicode(noticeMessage);
                        await session.SendToClient(stMsg);
                        return new PacketResult(PacketResultType.Block);
                    }
                }
                if (!_serverSettings.JOB_BLOCK_TIME && session.SessionData.OnTransport)
                {
                    TimeSpan RbLimitStrat = TimeSpan.Parse(_serverSettings.JOB_BLOCK_START);
                    TimeSpan RbLimitEnd = TimeSpan.Parse(_serverSettings.JOB_BLOCK_STOP);
                    TimeSpan NowDate = DateTime.Now.TimeOfDay;
                    if ((NowDate > RbLimitStrat && NowDate < RbLimitEnd))
                    {
                        string noticeMessage = $"Ho¹t ®éng JOB bÞ cÊm tõ {_serverSettings.JOB_BLOCK_START} ®Õn {_serverSettings.JOB_BLOCK_STOP}.!";
                        Packet stMsg = new Packet(0x168A);
                        stMsg.WriteUInt8(2); // 2 = xanh
                        stMsg.WriteUnicode(noticeMessage);
                        await session.SendToClient(stMsg);
                        return new PacketResult(PacketResultType.Block);
                    }
                }
          
                int gecensaniye = Convert.ToInt32(DateTime.Now.Subtract(session.SessionData.LAST_EXCHANGE_TIME).TotalSeconds);
                if (gecensaniye < _serverSettings.ExchangeDelay)
                {
                    int kalanSaniye = _serverSettings.ExchangeDelay - gecensaniye;
                    string noticeMessage = string.Format(RefManager.GetNoticeMessage("MSG_EXCHANGE_DELAY"), kalanSaniye);
                    Packet stMsg = new Packet(0x168A);
                    stMsg.WriteUInt8(NoticeType.WARNING);
                    stMsg.WriteUnicode(noticeMessage);
                    await session.SendToClient(stMsg);
                    return new PacketResult(PacketResultType.Block);
                }

                if (session.SessionData.CurLevel < _serverSettings.ExchangeLevel)
                {
                    string noticeMessage = string.Format(RefManager.GetNoticeMessage("MSG_EXCHANGE_LEVEL"), _serverSettings.ExchangeLevel);
                    Packet stMsg = new Packet(0x168A);
                    stMsg.WriteUInt8(NoticeType.WARNING);
                    stMsg.WriteUnicode(noticeMessage);
                    await session.SendToClient(stMsg);
                    return new PacketResult(PacketResultType.Block);
                }
                session.SessionData.LAST_EXCHANGE_TIME = DateTime.Now;

            }
            catch { }

            return new PacketResult();
        }
        private async Task<PacketResult> AGENT_TELEPORT_USE(Packet packet, ISession session, object obj)
        {
            if (packet.GetBytes().Length >= 9)
            {
                int UniqueID = packet.ReadInt32();
                byte TelType = packet.ReadUInt8();
                int targetTeleport = packet.ReadInt32();

                using (var connection = new SqlConnection(Program.Connectionstring))
                {
                    await connection.OpenAsync();
                    bool CanTeleport = true;

                    using (var command = new SqlCommand("[dbo].[_OnTeleportControl_EDIT]", connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;

                        command.Parameters.AddWithValue("@CharID", session.SessionData.Charid);
                        command.Parameters.AddWithValue("@RefTeleportID", targetTeleport);

                        var returnValueParam = new SqlParameter("@CanTeleport", SqlDbType.Bit)
                        {
                            Direction = ParameterDirection.Output
                        };
                        command.Parameters.Add(returnValueParam);

                        await command.ExecuteNonQueryAsync();

                        CanTeleport = (bool)returnValueParam.Value;
                    }

                    if (CanTeleport)
                    {
                        return new PacketResult(packet, PacketResultType.Nothing);
                    }
                    else
                    {
                        return new PacketResult(packet, PacketResultType.Block);
                    }
                }

                if (_serverSettings.DisableAutoAttack)
                {
                    if (!(session.SessionData.WorldID >= 2 && session.SessionData.WorldID <= 9))
                    {
                        string noticeMessage = RefManager.GetNoticeMessage("MSG_AUTO_ATTACK_DISABLED");
                        Packet stMsg = new Packet(0x168A);
                        stMsg.WriteUInt8(NoticeType.WARNING);
                        stMsg.WriteUnicode(noticeMessage);
                        await session.SendToClient(stMsg);
                        return new PacketResult(PacketResultType.Block);
                    }
                }
                if (_serverSettings.AutoAttackMaxLevel > 0)
                {
                    if (!(session.SessionData.WorldID >= 2 && session.SessionData.WorldID <= 9))
                    {
                        if (_serverSettings.AutoAttackMaxLevel < session.SessionData.CurLevel)
                        {
                            string noticeMessage = string.Format(RefManager.GetNoticeMessage("MSG_AUTO_ATTACK_DISABLED_LEVEL"), _serverSettings.AutoAttackMaxLevel);
                            Packet stMsg = new Packet(0x168A);
                            stMsg.WriteUInt8(NoticeType.WARNING);
                            stMsg.WriteUnicode(noticeMessage);
                            await session.SendToClient(stMsg);
                            return new PacketResult(PacketResultType.Block);

                        }
                    }
                }

            }
            return new PacketResult();
        }
        private async Task<PacketResult> CHARACTER_GETUP_REQUEST(Packet packet, ISession session, object obj)
        {
            try
            {
                byte x = packet.ReadUInt8();

                using (var connection = new SqlConnection(Program.Connectionstring))
                {
                    await connection.OpenAsync();

                    var parameterReturn = new SqlParameter("@ReturnValue", System.Data.SqlDbType.Int)
                    {
                        Direction = System.Data.ParameterDirection.Output
                    };

                    var command = new SqlCommand($"EXEC @ReturnValue = _OnCharacterGetUp_EDIT @CharID, @CharName, @LatestRegion, @LatestWorld, @PVPState; SELECT @ReturnValue;", connection);
                    command.Parameters.AddWithValue("@CharID", session.SessionData.Charid);
                    command.Parameters.AddWithValue("@CharName", session.SessionData.Charname);
                    command.Parameters.AddWithValue("@LatestRegion", session.SessionData.LatestRegion);
                    command.Parameters.AddWithValue("@LatestWorld", session.SessionData.WorldID);
                    command.Parameters.AddWithValue("@PVPState", Convert.ToByte(session.SessionData.State.PvpCape));


                    command.Parameters.Add(parameterReturn);

                    var result = await command.ExecuteScalarAsync();

                    var returnValue = (int)parameterReturn.Value;

                    if (returnValue == 0)
                    {
                        return new PacketResult(packet, PacketResultType.Block);
                    }
                    else
                    {
                        return new PacketResult(packet, PacketResultType.Nothing);
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Warning(ex.Message.ToString() + "AGENT_RESPAWN");
            }

            return new PacketResult(packet, PacketResultType.Nothing);

        }
        private async Task<PacketResult> CLIENT_CHARACTER_ACTION_REQUEST(Packet packet, ISession session, object obj)
        {

            if (!_serverSettings.JOB_BLOCK_TIME && session.SessionData.JobType != 4)
            {
                bool hasTransportPet = await HasTransportPetAsync(session);               
                
                if (hasTransportPet)
                {
                    TimeSpan RbLimitStrat = TimeSpan.Parse(_serverSettings.JOB_BLOCK_START);
                    TimeSpan RbLimitEnd = TimeSpan.Parse(_serverSettings.JOB_BLOCK_STOP);
                    TimeSpan NowDate = DateTime.Now.TimeOfDay;
                    if ((NowDate > RbLimitStrat && NowDate < RbLimitEnd))
                    {
                        string noticeMessage = $"Ho¹t ®éng JOB bÞ cÊm tõ {_serverSettings.JOB_BLOCK_START} ®Õn {_serverSettings.JOB_BLOCK_STOP}.!";
                        Packet stMsg = new Packet(0x168A);
                        stMsg.WriteUInt8(2); // 2 = xanh
                        stMsg.WriteUnicode(noticeMessage);
                        await session.SendToClient(stMsg);
                        return new PacketResult(PacketResultType.Block);
                    }
                }
            }
            var unk1 = packet.ReadUInt8();
            if (unk1 != 0x01) return new PacketResult();

            if(session.SessionData.CharPetList.Count() > 0)
            {
                if (RefManager.m_RefEventMapSettings.ContainsKey(session.SessionData.LatestRegion))
                {
                    if (RefManager.m_RefEventMapSettings[session.SessionData.LatestRegion].DisablePetSpawn)
                    {
                        string noticeMessage = RefManager.GetNoticeMessage("MSG_PET_SPAWN_IS_DISABLED");
                        Packet stMsg = new Packet(0x168A);
                        stMsg.WriteUInt8(NoticeType.WARNING);
                        stMsg.WriteUnicode(noticeMessage);
                        await session.SendToClient(stMsg);
                        return new PacketResult(PacketResultType.Block);
                    }
                }
                else if (RefManager.m_RefEventMapSettings.ContainsKey(session.SessionData.WorldID))
                {
                    if (RefManager.m_RefEventMapSettings[session.SessionData.WorldID].DisablePetSpawn)
                    {
                        string noticeMessage = RefManager.GetNoticeMessage("MSG_PET_SPAWN_IS_DISABLED");
                        Packet stMsg = new Packet(0x168A);
                        stMsg.WriteUInt8(NoticeType.WARNING);
                        stMsg.WriteUnicode(noticeMessage);
                        await session.SendToClient(stMsg);
                        return new PacketResult(PacketResultType.Block);
                    }
                }
            }

            var action = (CharacterAction)packet.ReadUInt8();
            if (action == CharacterAction.CommonAttack)
            {
                if (ActionManager.m_CanAttackbyWorldId.ContainsKey(session.SessionData.WorldID))
                {
                    if (!ActionManager.m_CanAttackbyWorldId[session.SessionData.WorldID])
                    {
                        string noticeMessage = RefManager.GetNoticeMessage("MSG_SKILL_USAGE_CLOSED_AT_THIS_TIME");
                        Packet stMsg = new Packet(0x168A);
                        stMsg.WriteUInt8(NoticeType.WARNING);
                        stMsg.WriteUnicode(noticeMessage);
                        await session.SendToClient(stMsg);
                        return new PacketResult(PacketResultType.Block);
                    }
                }
                else if (ActionManager.m_CanAttackbyregionId.ContainsKey(session.SessionData.LatestRegion))
                {
                    if (!ActionManager.m_CanAttackbyregionId[session.SessionData.LatestRegion])
                    {
                        string noticeMessage = RefManager.GetNoticeMessage("MSG_SKILL_USAGE_CLOSED_AT_THIS_TIME");
                        Packet stMsg = new Packet(0x168A);
                        stMsg.WriteUInt8(NoticeType.WARNING);
                        stMsg.WriteUnicode(noticeMessage);
                        await session.SendToClient(stMsg);
                        return new PacketResult(PacketResultType.Block);
                    }
                }



            }
            else if (action == CharacterAction.Trace)
            {
                if (_serverSettings.DisableTraceWhileJob)
                {
                    if (session.SessionData.JobType != 4)
                    {
                        string noticeMessage = RefManager.GetNoticeMessage("MSG_TRACE_DISABLED_WHILE_JOB_MODE");
                        Packet stMsg = new Packet(0x168A);
                        stMsg.WriteUInt8(NoticeType.WARNING);
                        stMsg.WriteUnicode(noticeMessage);
                        await session.SendToClient(stMsg);
                        return new PacketResult(PacketResultType.Block);
                    }
                }
                if (RefManager.m_RefEventMapSettings.ContainsKey(session.SessionData.LatestRegion))
                {
                    if (RefManager.m_RefEventMapSettings[session.SessionData.LatestRegion].DisableTrace)
                    {
                        string noticeMessage = RefManager.GetNoticeMessage("MSG_TRACE_DISABLED");
                        Packet stMsg = new Packet(0x168A);
                        stMsg.WriteUInt8(NoticeType.WARNING);
                        stMsg.WriteUnicode(noticeMessage);
                        await session.SendToClient(stMsg);
                        return new PacketResult(PacketResultType.Block);
                    }
                }
            }
            else if (action == CharacterAction.SkillCast)
            {
                var skillId = (int)packet.ReadUInt32();
                byte action2 = packet.ReadUInt8(); // el yakmada 0 skill de 1 geliyor
                if (action2 == 0)
                {
                    if (session.SessionData.LastBuffUsage + 150 > DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() || session.SessionData.LastSkillUsage + 150 > DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())
                    {
                        return new PacketResult(PacketResultType.Block);
                    }
                    session.SessionData.LastBuffUsage = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                }
                if (action2 == 1)
                {
                    if (session.SessionData.LastSkillUsage + 150 > DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() || session.SessionData.LastBuffUsage + 150 > DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())
                    {
                        return new PacketResult(PacketResultType.Block);
                    }
                    session.SessionData.LastSkillUsage = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

                    if (ActionManager.m_CanAttackbyWorldId.ContainsKey(session.SessionData.WorldID))
                    {
                        if (!ActionManager.m_CanAttackbyWorldId[session.SessionData.WorldID])
                        {
                            string noticeMessage = RefManager.GetNoticeMessage("MSG_SKILL_USAGE_CLOSED_AT_THIS_TIME");
                            Packet stMsg = new Packet(0x168A);
                            stMsg.WriteUInt8(NoticeType.WARNING);
                            stMsg.WriteUnicode(noticeMessage);
                            await session.SendToClient(stMsg);
                            return new PacketResult(PacketResultType.Block);
                        }
                    }
                    else if (ActionManager.m_CanAttackbyregionId.ContainsKey(session.SessionData.LatestRegion))
                    {
                        if (!ActionManager.m_CanAttackbyregionId[session.SessionData.LatestRegion])
                        {
                            string noticeMessage = RefManager.GetNoticeMessage("MSG_SKILL_USAGE_CLOSED_AT_THIS_TIME");
                            Packet stMsg = new Packet(0x168A);
                            stMsg.WriteUInt8(NoticeType.WARNING);
                            stMsg.WriteUnicode(noticeMessage);
                            await session.SendToClient(stMsg);
                            return new PacketResult(PacketResultType.Block);
                        }
                    }
                }

                //foreach (var line in BlockSkillUsagebyRegionID)
                //{
                //    if (line.Value.SkillID == skillId && line.Value.RegionID == session.SessionData.LatestRegionId)
                //    {
                //        SendMessageViaText(session, 3, "VFILTER_NOTICE_REGION_SKILL_BLOCK");
                //        return new PacketResult(PacketResultType.Block);
                //    }
                                //}
              }
              else if (action == CharacterAction.SkillRemove)
            {
                var skillId = (int)packet.ReadUInt32();
                //foreach (var line in ServerBlockRemoveBuff)
                //{
                //    if (line.Value.SkillID == skillId)
                //    {
                //        SendMessageViaText(session, 3, "LEXA_BLOCK_CUSTOM_SKILL_CLOSE_NOTICE");
                //        return new PacketResult(PacketResultType.Block);
                //    }
                //}
            }
            return new PacketResult();
        }
        private static readonly Dictionary<int, (bool hasTransportPet, DateTime lastCheck)> _transportPetCache = new();
        private static readonly object _cacheLock = new object();
        private const int CACHE_DURATION_SECONDS = 10; // Cache 10 giây
        private async Task<bool> HasTransportPetAsync(ISession session)
        {
            if (session.SessionData.OnTransport)
            {
                return await IsTransportPetSummonedBySQL(session.SessionData.Charid);
            }
            lock (_cacheLock)
            {
                if (_transportPetCache.TryGetValue(session.SessionData.Charid, out var cacheEntry))
                {
                    if (DateTime.Now.Subtract(cacheEntry.lastCheck).TotalSeconds < CACHE_DURATION_SECONDS)
                    {
                        return cacheEntry.hasTransportPet;
                    }
                }
            }
            bool hasTransportPet = await IsTransportPetSummonedBySQL(session.SessionData.Charid);
            
            lock (_cacheLock)
            {
                _transportPetCache[session.SessionData.Charid] = (hasTransportPet, DateTime.Now);
            }
            return hasTransportPet;
        }

        private async Task<bool> IsTransportPetSummonedBySQL(int charId)
        {
            try
            {
                using (var connection = new SqlConnection(Program.Connectionstring))
                {
                    await connection.OpenAsync();
                    
                    string query = @"
                        SELECT OwnerCharID 
                        FROM SRO_VT_SHARD.dbo._CharCOS 
                        WHERE RefCharID IN (
                            SELECT [ID] 
                            FROM [SRO_VT_SHARD].[dbo].[_RefObjCommon] 
                            WHERE TypeID1=1 AND TypeID2=2 AND TypeID3=3 AND TypeID4=2 AND Service=1
                        ) 
                        AND OwnerCharID = @CharID";

                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@CharID", charId);
                        var result = await command.ExecuteScalarAsync();
                        return result != null && result != DBNull.Value;
                    }
                }
            }
            catch (Exception ex)
            {
                return false; // Fail safe - không block nếu có lỗi
            }
        }

        public static void ClearTransportPetCache(int charId)
        {
            lock (_cacheLock)
            {
                _transportPetCache.Remove(charId);
            }
        }
        private async Task<PacketResult> CLIENT_MOVE_REQUEST(Packet packet, ISession session, object obj)
        {
            bool hasTransportPet = await HasTransportPetAsync(session);
            
            if (!_serverSettings.JOB_BLOCK_TIME && hasTransportPet)
            {
                TimeSpan RbLimitStrat = TimeSpan.Parse(_serverSettings.JOB_BLOCK_START);
                TimeSpan RbLimitEnd = TimeSpan.Parse(_serverSettings.JOB_BLOCK_STOP);
                TimeSpan NowDate = DateTime.Now.TimeOfDay;
                if ((NowDate > RbLimitStrat && NowDate < RbLimitEnd))
                {
                    string noticeMessage = $"Ho¹t ®éng JOB bÞ cÊm tõ {_serverSettings.JOB_BLOCK_START} ®Õn {_serverSettings.JOB_BLOCK_STOP}.!";
                    Packet stMsg = new Packet(0x168A);
                    stMsg.WriteUInt8(2); // 2 = xanh
                    stMsg.WriteUnicode(noticeMessage);
                    await session.SendToClient(stMsg);
                    return new PacketResult(PacketResultType.Block);
                }
            }
            return new PacketResult();
        }
        private async Task<PacketResult> CLIENT_PET_MOVE_REQUEST(Packet packet, ISession session, object obj)
        {
            bool hasTransportPet = await HasTransportPetAsync(session);
            
            if (!_serverSettings.JOB_BLOCK_TIME && hasTransportPet)
            {
                TimeSpan RbLimitStrat = TimeSpan.Parse(_serverSettings.JOB_BLOCK_START);
                TimeSpan RbLimitEnd = TimeSpan.Parse(_serverSettings.JOB_BLOCK_STOP);
                TimeSpan NowDate = DateTime.Now.TimeOfDay;
                if ((NowDate > RbLimitStrat && NowDate < RbLimitEnd))
                {
                    string noticeMessage = $"Ho¹t ®éng JOB bÞ cÊm tõ {_serverSettings.JOB_BLOCK_START} ®Õn {_serverSettings.JOB_BLOCK_STOP}.!";
                    Packet stMsg = new Packet(0x168A);
                    stMsg.WriteUInt8(2); // 2 = xanh
                    stMsg.WriteUnicode(noticeMessage);
                    await session.SendToClient(stMsg);
                    return new PacketResult(PacketResultType.Block);
                }
            }
            return new PacketResult();
        }

    }
}
