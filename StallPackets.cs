using JTGuard.Database;
using JTGuard.Database.Models;
using JTGuard.Helpers;
using JTGuard.PacketHandlerManager;
using JTGuard.ServerManagers;
using JTGuard.SessionManager;
using Microsoft.Data.SqlClient;
using Serilog;
using SilkroadSecurityAPI;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace JTGuard.Server.AgentPacketHandler
{
    public partial class StallPackets
    {
        public StallPackets(AgentServer agentServer, IPacketHandler packetHandler) 
        {
            packetHandler.RegisterClientHandler(0x186D, CLIENT_STALL_TYPE);
            packetHandler.RegisterClientHandler(0x70BA, AGENT_STALL_UPDATE);
            packetHandler.RegisterClientHandler(0x70B1, AGENT_STALL_CREATE);
            packetHandler.RegisterModuleHandler(0xB0B1, SERVER_AGENT_STALL_CREATE_RESPONSE);
            packetHandler.RegisterModuleHandler(0xB0B2, SERVER_AGENT_STALL_DESTROY_RESPONSE);
            packetHandler.RegisterModuleHandler(0xB0B3, SERVER_AGENT_STALL_TALK_RESPONSE);
            packetHandler.RegisterClientHandler(0x70BA, CLIENT_STALL_ACTION);

            packetHandler.RegisterClientHandler(0x70B4, CLIENT_AGENT_STALL_BUY_REQUEST);

            
        }
        private async Task<PacketResult> SERVER_AGENT_STALL_CREATE_RESPONSE(Packet packet, ISession session, object obj)
        {
            bool success = packet.ReadBool();

            if (success && session.SessionData.isSilkStall && !ActionManager.stallData.ContainsKey(session.SessionData.UniqueCharId))
                ActionManager.stallData.Add(session.SessionData.UniqueCharId, new SilkStall());

            return new PacketResult(PacketResultType.Nothing);
        }
        private async Task<PacketResult> SERVER_AGENT_STALL_DESTROY_RESPONSE(Packet packet, ISession session, object obj)
        {
            bool success = packet.ReadBool();

            if (success && ActionManager.stallData.ContainsKey(session.SessionData.UniqueCharId))
                ActionManager.stallData.Remove(session.SessionData.UniqueCharId);

            return new PacketResult(PacketResultType.Nothing);
        }
        private async Task<PacketResult> SERVER_AGENT_STALL_TALK_RESPONSE(Packet packet, ISession session, object obj)
        {
            bool success = packet.ReadBool();
            uint uniqueID = packet.ReadUInt32();

            Packet response = new Packet(0x186D);

            if (success && ActionManager.stallData.ContainsKey(uniqueID))
                response.WriteBool(true);
            else
                response.WriteBool(false);

            await session.SendToClient(response);

            session.SessionData.lastStallUId = uniqueID;
            return new PacketResult(PacketResultType.Nothing);
        }
        private async Task<PacketResult> CLIENT_STALL_ACTION(Packet packet, ISession session, object obj)
        {
            byte stallType = packet.ReadUInt8();

            switch (stallType)
            {
                case 0x01:
                    {
                        //update an item
                        byte stallSlot = packet.ReadUInt8();
                        ushort quantity = packet.ReadUInt16();
                        ulong price = packet.ReadUInt64();
                        ushort unkUShort0 = packet.ReadUInt16();

                        if (session.SessionData.isSilkStall)
                        {

                            //Packet silkstall = new Packet(0x70BA);
                            //silkstall.WriteUInt8(stallType);
                            //silkstall.WriteUInt8(stallSlot);
                            //silkstall.WriteUInt16(quantity);
                            //silkstall.WriteUInt64(0);
                            //silkstall.WriteUInt16(unkUShort0);
                            //await session.SendToServer(silkstall);

                            if (ActionManager.stallData[session.SessionData.UniqueCharId].stallprices.ContainsKey(stallSlot))
                                ActionManager.stallData[session.SessionData.UniqueCharId].stallprices[stallSlot] = price;
                            else
                                ActionManager.stallData[session.SessionData.UniqueCharId].stallprices.TryAdd(stallSlot, price);
                        }
                        else price = 0;
                    }
                    break;
                case 0x02:
                    {
                        //add an item
                        byte stallSlot = packet.ReadUInt8();
                        byte invSlot = packet.ReadUInt8();
                        ushort quantity = packet.ReadUInt16();
                        ulong price = packet.ReadUInt64();
                        uint tid = packet.ReadUInt32();
                        ushort unkUShort0 = packet.ReadUInt16();

                        if (session.SessionData.isSilkStall)
                        {
                            //Packet silkstall = new Packet(0x70BA);
                            //silkstall.WriteUInt8(stallType);
                            //silkstall.WriteUInt8(stallSlot);
                            //silkstall.WriteUInt8(invSlot);
                            //silkstall.WriteUInt16(quantity);
                            //silkstall.WriteUInt64(0);
                            //silkstall.WriteUInt32(tid);
                            //silkstall.WriteUInt16(unkUShort0);
                            //await session.SendToServer(silkstall);
                       
                            if (ActionManager.stallData[session.SessionData.UniqueCharId].stallprices.ContainsKey(stallSlot))
                                ActionManager.stallData[session.SessionData.UniqueCharId].stallprices[stallSlot] = price;
                            else
                                ActionManager.stallData[session.SessionData.UniqueCharId].stallprices.TryAdd(stallSlot, price);

                        }
                        price = 0;
                    }
                    break;
                case 0x03:
                    {
                        //remove an item
                        byte stallSlot = packet.ReadUInt8();
                        if (session.SessionData.isSilkStall && ActionManager.stallData[session.SessionData.UniqueCharId].stallprices.ContainsKey(stallSlot))
                            ActionManager.stallData[session.SessionData.UniqueCharId].stallprices.Remove(stallSlot);
                    }
                    break;
            }

            return new PacketResult(PacketResultType.Nothing);
        }
        private async Task<PacketResult> CLIENT_AGENT_STALL_BUY_REQUEST(Packet packet, ISession session, object obj)
        {

            byte stallSlot = packet.ReadUInt8();

            if (ActionManager.stallData.ContainsKey(session.SessionData.lastStallUId))
            {

                int remainSlots = await sqlQueryHelper.prod_int($"SELECT COUNT(I.Slot) AS EmptySlotsCount FROM {_serverSettings.ShardDB}.._Inventory AS I JOIN SRO_VT_SHARD.._Char AS C ON I.CharID = C.CharID WHERE I.CharID = {session.SessionData.Charid}  AND I.ItemID = 0 AND I.Slot >= 13 AND I.Slot < C.InventorySize", Program.Connectionstring);


                if (remainSlots < 1)
                {
                    await session.SendNotice("Your inventory is full!");
                    return new PacketResult(PacketResultType.Block);
                }

                if (session.SessionData.State.LifeState == LifeState.Dead)
                {
                    await session.SendNotice("Your cannot purchase items while being in abnormal mode!");
                    return new PacketResult(PacketResultType.Block);
                }

                ulong price = ActionManager.stallData[session.SessionData.lastStallUId].stallprices[stallSlot];

                int CurrentSilk = await sqlQueryHelper.prod_int($"SELECT silk_own FROM {_serverSettings.AccountDB}..SK_Silk WITH (NOLOCK) WHERE JID = {session.SessionData.JID}", Program.Connectionstring);


                if (CurrentSilk < (int)price)
                {
                    await session.SendNotice("Insufficient silk.");
                    return new PacketResult(PacketResultType.Block);
                }

                var agentSession = ServerManager.AgentSessions.Where(agentSession => agentSession.CharacterGameReady && agentSession.SessionData.UniqueCharId == session.SessionData.lastStallUId).FirstOrDefault();
                if (agentSession != null)
                {

                    if (CurrentSilk != -1 && CurrentSilk >= (int)price)
                    {
                        // Yeterli silk varsa güncelle
                        int newSilkAmount = CurrentSilk - (int)price;
                        _ = Task.Run(() =>
                        {
                            try
                            {
                                using (var connection = new SqlConnection(Program.Connectionstring))
                                {
                                    connection.OpenAsync();
                                    string query2 = $"UPDATE SRO_VT_ACCOUNT..SK_Silk SET silk_own = {newSilkAmount} WHERE JID = {session.SessionData.JID}";
                                    using (var command = new SqlCommand(query2, connection))
                                    {
                                        command.CommandTimeout = 600;
                                        command.ExecuteNonQuery();
                                    }
                                }
                            }
                            catch (Exception ex)
                            {
                                Log.Error($"ItemMall işlem hatası: {ex.Message}");
                            }
                        });

                        Packet packeta = new Packet(0x3527);
                        packeta.WriteAscii(Program.GSPacketKey);
                        packeta.WriteInt32(newSilkAmount);
                        await session.SendToServer(packeta);

                        int SellerCurrentSilk = await sqlQueryHelper.prod_int($"SELECT silk_own FROM {_serverSettings.AccountDB}..SK_Silk WITH (NOLOCK) WHERE JID = {session.SessionData.JID}", Program.Connectionstring);

                        SellerCurrentSilk += (int)price;
                        _ = Task.Run(() =>
                        {
                            try
                            {
                                using (var connection = new SqlConnection(Program.Connectionstring))
                                {
                                    connection.OpenAsync();
                                    string query2 = $"UPDATE SRO_VT_ACCOUNT..SK_Silk SET silk_own = {SellerCurrentSilk} WHERE JID = {agentSession.SessionData.JID}";
                                    using (var command = new SqlCommand(query2, connection))
                                    {
                                        command.CommandTimeout = 600;
                                        command.ExecuteNonQuery();
                                    }
                                }
                            }
                            catch (Exception ex)
                            {
                                Log.Error($"ItemMall işlem hatası: {ex.Message}");
                            }
                        });

                        Packet packetax = new Packet(0x3527);
                        packetax.WriteAscii(Program.GSPacketKey);
                        packetax.WriteInt32(SellerCurrentSilk);
                        await agentSession.SendToServer(packeta);
                    }
                    else
                    {
                        Packet stMsg = new Packet(0x168A);
                        stMsg.WriteUInt8(NoticeType.WARNING);
                        stMsg.WriteUnicode("This purchase cannot complete due to insufficient silks.");
                        await session.SendToClient(stMsg);
                    }

                    //    await sqlQueryHelper.EXEC_QUERY($"EXEC {_serverSettings.AccountDB}..CGI.CGI_WebPurchaseSilk '{lastOrder + 1}', '{session.PlayerUserID}','1','{-1 * (int)price}',1");
                    //    await sqlQueryHelper.EXEC_QUERY($"EXEC {_serverSettings.AccountDB}..CGI.CGI_WebPurchaseSilk '{lastOrder + 2}', '{agentSession.PlayerUserID}','1','{(int)price}',1");
                }
                else
                    return new PacketResult(PacketResultType.Block);

            }
            return new PacketResult(PacketResultType.Nothing);
        }
        private async Task<PacketResult> CLIENT_STALL_TYPE(Packet packet, ISession session, object obj)
        {
            session.SessionData.isSilkStall = packet.ReadBool();

            return new PacketResult(PacketResultType.Block);
        }
        private async Task<PacketResult> AGENT_STALL_CREATE(Packet packet, ISession session, object obj)
        {
            string stallname = packet.ReadAscii();
            try
            {
                int gecensaniye = Convert.ToInt32(DateTime.Now.Subtract(session.SessionData.LAST_STALL_TIME).TotalSeconds);
                if (gecensaniye < _serverSettings.StallDelay)
                {
                    int kalanSaniye = _serverSettings.StallDelay - gecensaniye;
                    string noticeMessage = string.Format(RefManager.GetNoticeMessage("MSG_STALL_DELAY"), kalanSaniye);
                    Packet stMsg = new Packet(0x168A);
                    stMsg.WriteUInt8(NoticeType.WARNING);
                    stMsg.WriteUnicode(noticeMessage);
                    await session.SendToClient(stMsg);
                    return new PacketResult(PacketResultType.Block);
                }

                if (session.SessionData.CurLevel < _serverSettings.StallLevel)
                {
                    string noticeMessage = string.Format(RefManager.GetNoticeMessage("MSG_STALL_LEVEL"), _serverSettings.StallLevel);
                    Packet stMsg = new Packet(0x168A);
                    stMsg.WriteUInt8(NoticeType.WARNING);
                    stMsg.WriteUnicode(noticeMessage);
                    await session.SendToClient(stMsg);
                    return new PacketResult(PacketResultType.Block);
                }
                if (session.SessionData.OnTransport)
                {
                    string noticeMessage = RefManager.GetNoticeMessage("MSG_STALL_DISABLED_ON_TRANSPORT");
                    Packet stMsg = new Packet(0x168A);
                    stMsg.WriteUInt8(NoticeType.WARNING);
                    stMsg.WriteUnicode(noticeMessage);
                    await session.SendToClient(stMsg);
                    return new PacketResult(PacketResultType.Block);
                }
                //foreach (var line in ServerEventRules)
                //{
                //    if (line.Value.EventWorldID == session.SessionData.WorldID)
                //    {
                //     SendMessage(session, 1, $"You're cannot create stall in special event arena.");
                //     continue;
                //    }
                //}
                session.SessionData.LAST_STALL_TIME = DateTime.Now;


            }
            catch { }


            return new PacketResult();
        }
        private async Task<PacketResult> AGENT_STALL_UPDATE(Packet packet, ISession session, object obj)
        {
            if (session.SessionData.OnTransport)
            {
                string noticeMessage = RefManager.GetNoticeMessage("MSG_STALL_DISABLED_ON_TRANSPORT");
                Packet stMsg = new Packet(0x168A);
                stMsg.WriteUInt8(NoticeType.WARNING);
                stMsg.WriteUnicode(noticeMessage);
                await session.SendToClient(stMsg);
                return new PacketResult(PacketResultType.Block);
            }
            return new PacketResult(packet, PacketResultType.Nothing);
        }
    }
}
