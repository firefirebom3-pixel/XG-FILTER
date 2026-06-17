using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Numerics;
using System.Runtime.CompilerServices;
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
using Serilog;
using SilkroadSecurityAPI;
using static System.Collections.Specialized.BitVector32;
using static System.Net.Mime.MediaTypeNames;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace JTGuard.Server.AgentPacketHandler
{
    public partial class CustomUIPackets
    {
        private AgentServer AgentServer { get; set; }
        public CustomUIPackets(AgentServer agentServer, IPacketHandler packetHandler)
        {
            AgentServer = agentServer;
            var newrev = new NewReverse(agentServer, packetHandler);
            var titleiconmgrs = new Title_IconManagers(agentServer, packetHandler);
            //packetHandler.RegisterClientHandler(0x3560, CLIENT_INFO_REQUEST);

            packetHandler.RegisterClientHandler(0x189B, USE_FELLOW_SKILL);
            packetHandler.RegisterClientHandler(0x189A, SAVE_FELLOW_SKILL);

            packetHandler.RegisterClientHandler(0x185A, PARTY_MEMBER_VIEWER);
            packetHandler.RegisterClientHandler(0x185C, PARTY_MEMBER_VIEWER2);


            packetHandler.RegisterClientHandler(0x187E, UPDATE_MACRO_SETTING);


     

            packetHandler.RegisterClientHandler(0x169A, HandleGuiPackets);
            packetHandler.RegisterClientHandler(0xA400, GInterfaceIsReady);
            packetHandler.RegisterClientHandler(0x207B, CLIENT_GRANT_NAME_REQUEST);
            packetHandler.RegisterClientHandler(0x165B, CLIENT_HWID_REQUEST);
     
            packetHandler.RegisterClientHandler(0x180A, SERVER_RANKS);



            packetHandler.RegisterClientHandler(0xB301, CLIENT_HANDLE_EVENT_REGISTER_REQUEST);

            packetHandler.RegisterClientHandler(0xB299, CLIENT_PARTY_PING_REQUEST);
            packetHandler.RegisterClientHandler(0xB298, CLIENT_ITEM_TRANS_REQUEST);
            packetHandler.RegisterClientHandler(0xB297, CLIENT_NEW_ITEM_MALL_BUY_REQUEST);

            packetHandler.RegisterClientHandler(0xB296, CLIENT_ITEM_CHEST_REQUEST);
            packetHandler.RegisterModuleHandler(0xA405, SERVER_ITEM_CHEST_RESPONSE);

        }
        private async Task<PacketResult> SERVER_ITEM_CHEST_RESPONSE(Packet packet, ISession session, object obj)
        {
            try
            {
                byte result = packet.ReadUInt8();
                int DBID = packet.ReadInt32();
                if (result == 0)
                {
                    if (session.SessionData.CharacterChest.ContainsKey(DBID))
                    {
                        session.SessionData.CharacterChest.Remove(DBID);
                        if (session.SessionData.CharacterChest.Count() != 0)
                        {
                            Packet stAckMsg = new Packet(0x205E);
                            stAckMsg.WriteInt32(session.SessionData.CharacterChest.Count());
                            foreach (var stRecord in session.SessionData.CharacterChest)
                            {
                                stAckMsg.WriteInt32(stRecord.Value.ID);
                                stAckMsg.WriteInt32(stRecord.Value.ItemID);
                                stAckMsg.WriteInt32(stRecord.Value.Quantity);
                                stAckMsg.WriteAscii(stRecord.Value.Date ?? string.Empty);
                                stAckMsg.WriteAscii(stRecord.Value.Type ?? string.Empty);
                                stAckMsg.WriteUInt8(stRecord.Value.Plus);
                            }
                            await session.SendToClient(stAckMsg);
                        }
                        using (var connection = new SqlConnection(Program.Connectionstring))
                        {
                            await connection.OpenAsync();
                            string query = $"DELETE FROM _ItemChest WHERE CharID = {session.SessionData.Charid} and ID = {DBID}";

                            using (var command = new SqlCommand(query, connection))
                            {
                                await command.ExecuteNonQueryAsync();
                            }
                        }
                    }
                }
                else if (result == 1)
                {
                    if (session.SessionData.CharacterChest.Count() != 0)
                    {
                        Packet stAckMsg = new Packet(0x205E);
                        stAckMsg.WriteInt32(session.SessionData.CharacterChest.Count());
                        foreach (var stRecord in session.SessionData.CharacterChest)
                        {
                            stAckMsg.WriteInt32(stRecord.Value.ID);
                            stAckMsg.WriteInt32(stRecord.Value.ItemID);
                            stAckMsg.WriteInt32(stRecord.Value.Quantity);
                            stAckMsg.WriteAscii(stRecord.Value.Date ?? string.Empty);
                            stAckMsg.WriteAscii(stRecord.Value.Type ?? string.Empty);
                            stAckMsg.WriteUInt8(stRecord.Value.Plus);
                        }
                        await session.SendToClient(stAckMsg);
                    }

                }

            }
            catch (Exception ex)
            {
                Log.Error(ex.Message.ToString() + "CLIENT_ITEM_CHEST_REQUEST", ConsoleColor.Red);
            }
            return new PacketResult(PacketResultType.Block);

        }
        private async Task<PacketResult> CLIENT_ITEM_CHEST_REQUEST(Packet packet, ISession session, object obj)
        {
            try
            {
                int DBID = packet.ReadInt32();

                if (session.SessionData.CharacterChest.ContainsKey(DBID))
                {
                    Packet packetx = new Packet(0x3506);
                    packetx.WriteAscii(Program.GSPacketKey);
                    packetx.WriteInt32(DBID);
                    packetx.WriteAscii(session.SessionData.CharacterChest[DBID].ItemCodeName);
                    packetx.WriteInt32(session.SessionData.CharacterChest[DBID].Quantity);
                    packetx.WriteUInt8(0);
                    packetx.WriteUInt8(session.SessionData.CharacterChest[DBID].Plus);
                    await session.SendToServer(packetx);
                }

            }
            catch (Exception ex)
            {
                Log.Error(ex.Message.ToString() + "CLIENT_ITEM_CHEST_REQUEST", ConsoleColor.Red);
            }
            return new PacketResult(PacketResultType.Block);

        }
        private async Task<PacketResult> CLIENT_NEW_ITEM_MALL_BUY_REQUEST(Packet packet, ISession session, object obj)
        {
            try
            {
                if (_serverSettings.NewItemMall)
                {
                    byte type = packet.ReadUInt8();
                    if (type == 11)
                    {
                        int ItemMallDbID = packet.ReadInt32();
                        int Quantity = packet.ReadInt32();

                        if (RefManager.m_RefNewItemMall.ContainsKey(ItemMallDbID))
                        {
                            int Price = RefManager.m_RefNewItemMall[ItemMallDbID].Silk;

                            // Silk miktarını sorgula ve güncelle

                            int CurrentSilk = await sqlQueryHelper.prod_int($"SELECT silk_own FROM {_serverSettings.AccountDB}..SK_Silk WITH (NOLOCK) WHERE JID = {session.SessionData.JID}", Program.Connectionstring);

                            if (CurrentSilk != -1 && CurrentSilk >= Price * Quantity)
                            {
                                int newSilkAmount = CurrentSilk - Price * Quantity;
                                _ = Task.Run(() =>
                                {
                                    try
                                    {
                                        using (var connection = new SqlConnection(Program.Connectionstring))
                                        {
                                            connection.OpenAsync();

                                            string query = $"EXEC _OnNewItemMallPurchased_EDIT {session.SessionData.JID}, {session.SessionData.Charid}, '{session.SessionData.Charname}', {RefManager.m_RefNewItemMall[ItemMallDbID].ItemID}, {Price * Quantity}";
                                            using (var command = new SqlCommand(query, connection))
                                            {
                                                command.CommandTimeout = 600;
                                                command.ExecuteNonQuery();
                                            }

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

                                int i = 0;
                                while (i < Quantity && Quantity > 0)
                                {
                                    i++;

                                    await sqlQueryHelper.AddItemToChest(session.SessionData.Charid, RefManager.m_RefNewItemMall[ItemMallDbID].CodeName128,
                                    RefManager.m_RefNewItemMall[ItemMallDbID].ItemCount, "New Item Mall", 0);

                                    Packet stMsg = new Packet(0x169C);
                                    stMsg.WriteUInt8(12);
                                    stMsg.WriteUnicode("item [%ls] added to chest.");
                                    stMsg.WriteInt32(RefManager.m_RefNewItemMall[ItemMallDbID].ItemID);
                                    await session.SendToClient(stMsg);
                                }
                            }
                            else
                            {
                                Packet stMsg = new Packet(0x168A);
                                stMsg.WriteUInt8(NoticeType.WARNING);
                                stMsg.WriteUnicode("This purchase cannot complete due to insufficient silks.");
                                await session.SendToClient(stMsg);
                            }

                        }
                    }
                    else if (type == 12)
                    {
                        int ItemMallDbID = packet.ReadInt32();

                        if (RefManager.m_RefNewAvatarMall.ContainsKey(ItemMallDbID))
                        {
                            int Price = RefManager.m_RefNewAvatarMall[ItemMallDbID].Silk;

                            int CurrentSilk = await sqlQueryHelper.prod_int($"SELECT silk_own FROM {_serverSettings.AccountDB}..SK_Silk WITH (NOLOCK) WHERE JID = {session.SessionData.JID}", Program.Connectionstring);

                            if (CurrentSilk != -1 && CurrentSilk >= Price)
                            {
                                // Yeterli silk varsa güncelle
                                int newSilkAmount = CurrentSilk - Price;
                                _ = Task.Run(() =>
                                {
                                    try
                                    {
                                        using (var connection = new SqlConnection(Program.Connectionstring))
                                        {
                                            connection.OpenAsync();

                                            string query = $"EXEC _OnNewItemMallPurchased_EDIT {session.SessionData.JID}, {session.SessionData.Charid}, '{session.SessionData.Charname}',{RefManager.m_RefNewAvatarMall[ItemMallDbID].ItemID}, {Price}";
                                            using (var command = new SqlCommand(query, connection))
                                            {
                                                command.CommandTimeout = 600;
                                                command.ExecuteNonQuery();
                                            }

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
                                // Paket gönderme işlemi
                                Packet packeta = new Packet(0x3527);
                                packeta.WriteAscii(Program.GSPacketKey);
                                packeta.WriteInt32(newSilkAmount);
                                await session.SendToServer(packeta);


                                await sqlQueryHelper.AddItemToChest(session.SessionData.Charid, RefManager.m_RefNewAvatarMall[ItemMallDbID].CodeName128,
                                    1, "New Avatar Mall", 0);



                                Packet stMsg = new Packet(0x169C);
                                stMsg.WriteUInt8(12);
                                stMsg.WriteUnicode("item [%ls] added to chest.");
                                stMsg.WriteInt32(RefManager.m_RefNewAvatarMall[ItemMallDbID].ItemID);
                                await session.SendToClient(stMsg);
                            }
                            else
                            {
                                Packet stMsg = new Packet(0x168A);
                                stMsg.WriteUInt8(NoticeType.WARNING);
                                stMsg.WriteUnicode("This purchase cannot complete due to insufficient silks.");
                                await session.SendToClient(stMsg);
                            }

                        }
                    }
                }

            }
            catch (Exception ex)
            {
                Log.Error(ex.Message.ToString() + "CLIENT_NEW_ITEM_MALL_BUY_REQUEST", ConsoleColor.Red);
            }
            return new PacketResult(PacketResultType.Block);

        }
        private async Task<PacketResult> CLIENT_ITEM_TRANS_REQUEST(Packet packet, ISession session, object obj)
        {
            try
            {
                if(_serverSettings.EnableItemTranslation)
                {
                    byte SlotIndex = packet.ReadUInt8();
                    string ItemCodeName = packet.ReadAscii();
                    string TargetItemCodeName = packet.ReadAscii();

                    bool isvalid = false;
                    //string query = $"SELECT 1 FROM {_serverSettings.ShardDB}.._RefObjCommon with (nolock) WHERE CodeName128 = '{TargetItemCodeName}' and Service = 1";
                    //using (var connection = new SqlConnection(Program.Connectionstring))
                    //{
                    //    using (var command = new SqlCommand(query, connection))
                    //    {
                    //        await connection.OpenAsync();
                    //        var result = await command.ExecuteScalarAsync();
                    //        if (result != null)
                    //        {
                    //            isvalid = true;
                    //        }
                    //    }
                    //}
                    isvalid = await RefManager.GetRefObjCommonValidate(TargetItemCodeName);
                    if (_serverSettings.ItemTranslationPayment == 0) /// silk
                    {
                        int CurrentSilk = await sqlQueryHelper.prod_int($"SELECT silk_own FROM {_serverSettings.AccountDB}..SK_Silk WITH (NOLOCK) WHERE JID = {session.SessionData.JID}", Program.Connectionstring);


                        if (CurrentSilk != -1 && CurrentSilk >= _serverSettings.ItemTranslationPrice)
                        {
                            // Yeterli silk varsa güncelle
                            int newSilkAmount = CurrentSilk - _serverSettings.ItemTranslationPrice;
                            _ = Task.Run(() =>
                            {
                                try
                                {
                                    using (var connection = new SqlConnection(Program.Connectionstring))
                                    {
                                        connection.Open(); // OpenAsync() yerine senkron açma daha güvenli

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
                                    Log.Error($"HandleHwidList hata: {ex.Message}");
                                }
                            });



                            Packet packeta = new Packet(0x3527);
                            packeta.WriteAscii(Program.GSPacketKey);
                            packeta.WriteInt32(newSilkAmount);
                            await session.SendToServer(packeta);

                            if (isvalid)
                            {
                                Packet pck = new Packet(0x3505, false, false);
                                pck.WriteAscii(Program.GSPacketKey);
                                pck.WriteUInt8(_serverSettings.ItemTranslationPayment);
                                pck.WriteUInt8(SlotIndex);
                                pck.WriteAscii(ItemCodeName);
                                pck.WriteAscii(TargetItemCodeName);
                                await session.SendToServer(pck);
                            }
                            else
                            {
                                Packet stMsg = new Packet(0x168A);
                                stMsg.WriteUInt8(NoticeType.WARNING);
                                stMsg.WriteUnicode("Target item is not valid. Please contact GM.");
                                await session.SendToClient(stMsg);
                            }
                        }
                        else
                        {
                            Packet stMsgx = new Packet(0x5015);
                            stMsgx.WriteUInt8(6);
                            await session.SendToClient(stMsgx);
                            return new PacketResult(PacketResultType.Block);
                        }
                    }
                    else
                    {
                        if (isvalid)
                        {
                            Packet pck = new Packet(0x3505, false, false);
                            pck.WriteAscii(Program.GSPacketKey);
                            pck.WriteUInt8(_serverSettings.ItemTranslationPayment);
                            pck.WriteUInt8(SlotIndex);
                            pck.WriteAscii(ItemCodeName);
                            pck.WriteAscii(TargetItemCodeName);
                            pck.WriteInt32(_serverSettings.ItemTranslationPrice);
                            await session.SendToServer(pck);
                        }
                        else
                        {
                            Packet stMsg = new Packet(0x168A);
                            stMsg.WriteUInt8(NoticeType.WARNING);
                            stMsg.WriteUnicode("Target item is not valid. Please contact GM.");
                            await session.SendToClient(stMsg);
                        }
                    }
                }
                else
                    return new PacketResult(PacketResultType.Disconnect);

            }
            catch (Exception ex)
            {
                Log.Error(ex.Message.ToString() + "CLIENT_ITEM_TRANS_REQUEST", ConsoleColor.Red);
            }
            return new PacketResult(PacketResultType.Block);

        }
        private async Task<PacketResult> CLIENT_PARTY_PING_REQUEST(Packet packet, ISession session, object obj)
        {
            try
            {
                int pingedregionID = packet.ReadInt32();
                int pingedPosX = packet.ReadInt32();
                int pingedPosY = packet.ReadInt32();
                int pingedPosZ = packet.ReadInt32();
                int Is0OutSide2IsInside = packet.ReadInt32();
                int Normal0Town1Dungeon2 = packet.ReadInt32();
                byte PtMemberscount = packet.ReadUInt8();
                for (byte iss = 0; iss < PtMemberscount; iss++)
                {
                    //string PartyMemberName = _pck.ReadAscii();
                    string PtMemberName = packet.ReadAscii();


                    var Agents = ServerManager.AgentSessions?.FirstOrDefault(x => x.SessionData.Charname == PtMemberName);
                    if (Agents != null)
                    {
                        Packet packeta = new Packet(0x193E);
                        packeta.WriteUInt8(1);
                        packeta.WriteInt32(pingedregionID);
                        packeta.WriteInt32(pingedPosX);
                        packeta.WriteInt32(pingedPosY);
                        packeta.WriteInt32(pingedPosZ);
                        packeta.WriteInt32(Is0OutSide2IsInside);
                        packeta.WriteInt32(Normal0Town1Dungeon2);
                        await Agents.SendToClient(packeta);
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex.Message.ToString() + "CLIENT_PARTY_PING_REQUEST", ConsoleColor.Red);
            }
            return new PacketResult(PacketResultType.Block);

        }
        private async Task<PacketResult> CLIENT_HANDLE_EVENT_REGISTER_REQUEST(Packet packet, ISession session, object obj)
        {
            try
            {
                byte type = packet.ReadUInt8();
                if ((eGuiRequestType)type == eGuiRequestType.EventRegisterRequest)
                {
                    byte RefEventID = packet.ReadUInt8();
                    _ = Task.Run(() =>
                    {
                        try
                        {
                            using (var connection = new SqlConnection(Program.Connectionstring))
                            {
                                connection.Open(); // OpenAsync() yerine senkron açma daha güvenli

                                string query = $"_OnEventRegister_EDIT {session.SessionData.Charid}" +
                           $",'{session.SessionData.Charname}', {RefEventID}, {session.SessionData.LatestRegion}, {session.SessionData.WorldID}";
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


                }
                else if ((eGuiRequestType)type == eGuiRequestType.EventRegisterCancelRequest)
                {
                    byte RefEventID = packet.ReadUInt8();
                    _ = Task.Run(() =>
                    {
                        try
                        {
                            using (var connection = new SqlConnection(Program.Connectionstring))
                            {
                                connection.Open(); // OpenAsync() yerine senkron açma daha güvenli

                                string query = $"_OnEventCancel_EDIT {session.SessionData.Charid}" +
                    $",'{session.SessionData.Charname}', {RefEventID}, {session.SessionData.LatestRegion}, {session.SessionData.WorldID}";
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


                }
            }
            catch (Exception ex)
            {
                Log.Error(ex.Message.ToString() + "CLIENT_HANDLE_EVENT_REGISTER_REQUEST", ConsoleColor.Red);
            }
            return new PacketResult(PacketResultType.Block);

        }

        private async Task<PacketResult> SERVER_RANKS(Packet packet, ISession session, object obj)
        {
            try
            {
                byte type = packet.ReadUInt8();
                if (type == 0)
                {
                    if (!session.SessionData.RankCategoryPacket)
                    {
                        session.SessionData.RankCategoryPacket = true;
                        if (RefManager.RankCategories.Count() > 0)
                        {
                            Packet stAckMsssg = new Packet(0x170F);
                            stAckMsssg.WriteUInt8(RefManager.RankCategories.Count());

                            foreach (var line in RefManager.RankCategories)
                            {
                                stAckMsssg.WriteInt32(line.Key);
                                stAckMsssg.WriteAscii(line.Value.Category);

                            }
                            await session.SendToClient(stAckMsssg);
                        }
                    }
                }
                else if (type == 1)
                {
                    if (RefManager.Rank_Custom1.Count > 0 && RefManager.Rank_Custom1 != null)
                    {
                        Packet packetr = new Packet(0x170E);
                        if (RefManager.Rank_Custom1.Count < 50)
                        {
                            packetr.WriteUInt8(RefManager.Rank_Custom1.Count);
                        }
                        else
                        {
                            packetr.WriteUInt8(50);
                        }
                        foreach (var line in RefManager.Rank_Custom1.OrderByDescending(x => x.Value.Point).Take(50).ToList())
                        {
                            packetr.WriteAscii(line.Value.CharName16);
                            packetr.WriteAscii(line.Value.GuildName);
                            packetr.WriteInt32(line.Value.Point);
                        }
                        await session.SendToClient(packetr);
                        if (RefManager.Rank_Custom1.ContainsKey(session.SessionData.Charid))
                        {
                            Packet packets = new Packet(0x171A);
                            // var line = RankUnique.Where(x => x.Value.CharName16 == session.SessionData.Charname).FirstOrDefault();
                            int i = 0;
                            foreach (var line in RefManager.Rank_Custom1.OrderByDescending(x => x.Value.Point))
                            {
                                i++;
                                if (line.Value.CharName16 == session.SessionData.Charname)
                                {
                                    break;

                                }
                            }
                            packets.WriteAscii(session.SessionData.Charname);
                            packets.WriteInt32(i);
                            packets.WriteInt32(RefManager.Rank_Custom1[session.SessionData.Charid].Point);
                            await session.SendToClient(packets);
                        }
                    }
                }
                else if (type == 2)
                {
                    if (RefManager.Rank_Custom2.Count > 0 && RefManager.Rank_Custom1 != null)
                    {
                        Packet packetr = new Packet(0x170E);
                        if (RefManager.Rank_Custom2.Count < 50)
                        {
                            packetr.WriteUInt8(RefManager.Rank_Custom2.Count);
                        }
                        else
                        {
                            packetr.WriteUInt8(50);
                        }
                        foreach (var line in RefManager.Rank_Custom2.OrderByDescending(x => x.Value.Point).Take(50).ToList())
                        {
                            packetr.WriteAscii(line.Value.CharName16);
                            packetr.WriteAscii(line.Value.GuildName);
                            packetr.WriteInt32(line.Value.Point);
                        }
                        await session.SendToClient(packetr);
                        if (RefManager.Rank_Custom2.ContainsKey(session.SessionData.Charid))
                        {
                            Packet packets = new Packet(0x171A);
                            // var line = RankUnique.Where(x => x.Value.CharName16 == session.SessionData.Charname).FirstOrDefault();
                            int i = 0;
                            foreach (var line in RefManager.Rank_Custom2.OrderByDescending(x => x.Value.Point))
                            {
                                i++;
                                if (line.Value.CharName16 == session.SessionData.Charname)
                                {
                                    break;

                                }
                            }
                            packets.WriteAscii(session.SessionData.Charname);
                            packets.WriteInt32(i);
                            packets.WriteInt32(RefManager.Rank_Custom1[session.SessionData.Charid].Point);
                            await session.SendToClient(packets);
                        }
                    }
                }
                else if (type == 3)
                {
                    if (RefManager.Rank_Custom3.Count > 0 && RefManager.Rank_Custom1 != null)
                    {
                        Packet packetr = new Packet(0x170E);
                        if (RefManager.Rank_Custom3.Count < 50)
                        {
                            packetr.WriteUInt8(RefManager.Rank_Custom3.Count);
                        }
                        else
                        {
                            packetr.WriteUInt8(50);
                        }
                        foreach (var line in RefManager.Rank_Custom3.OrderByDescending(x => x.Value.Point).Take(50).ToList())
                        {
                            packetr.WriteAscii(line.Value.CharName16);
                            packetr.WriteAscii(line.Value.GuildName);
                            packetr.WriteInt32(line.Value.Point);
                        }
                        await session.SendToClient(packetr);
                        if (RefManager.Rank_Custom3.ContainsKey(session.SessionData.Charid))
                        {
                            Packet packets = new Packet(0x171A);
                            // var line = RankUnique.Where(x => x.Value.CharName16 == session.SessionData.Charname).FirstOrDefault();
                            int i = 0;
                            foreach (var line in RefManager.Rank_Custom3.OrderByDescending(x => x.Value.Point))
                            {
                                i++;
                                if (line.Value.CharName16 == session.SessionData.Charname)
                                {
                                    break;

                                }
                            }
                            packets.WriteAscii(session.SessionData.Charname);
                            packets.WriteInt32(i);
                            packets.WriteInt32(RefManager.Rank_Custom1[session.SessionData.Charid].Point);
                            await session.SendToClient(packets);
                        }
                    }
                }
                else if (type == 4)
                {
                    if (RefManager.Rank_Custom4.Count > 0 && RefManager.Rank_Custom1 != null)
                    {
                        Packet packetr = new Packet(0x170E);
                        if (RefManager.Rank_Custom4.Count < 50)
                        {
                            packetr.WriteUInt8(RefManager.Rank_Custom4.Count);
                        }
                        else
                        {
                            packetr.WriteUInt8(50);
                        }
                        foreach (var line in RefManager.Rank_Custom4.OrderByDescending(x => x.Value.Point).Take(50).ToList())
                        {
                            packetr.WriteAscii(line.Value.CharName16);
                            packetr.WriteAscii(line.Value.GuildName);
                            packetr.WriteInt32(line.Value.Point);
                        }
                        await session.SendToClient(packetr);
                        if (RefManager.Rank_Custom4.ContainsKey(session.SessionData.Charid))
                        {
                            Packet packets = new Packet(0x171A);
                            // var line = RankUnique.Where(x => x.Value.CharName16 == session.SessionData.Charname).FirstOrDefault();
                            int i = 0;
                            foreach (var line in RefManager.Rank_Custom4.OrderByDescending(x => x.Value.Point))
                            {
                                i++;
                                if (line.Value.CharName16 == session.SessionData.Charname)
                                {
                                    break;

                                }
                            }
                            packets.WriteAscii(session.SessionData.Charname);
                            packets.WriteInt32(i);
                            packets.WriteInt32(RefManager.Rank_Custom1[session.SessionData.Charid].Point);
                            await session.SendToClient(packets);
                        }
                    }
                }
                else if (type == 5)
                {
                    if (RefManager.Rank_Custom5.Count > 0 && RefManager.Rank_Custom1 != null)
                    {
                        Packet packetr = new Packet(0x170E);
                        if (RefManager.Rank_Custom5.Count < 50)
                        {
                            packetr.WriteUInt8(RefManager.Rank_Custom5.Count);
                        }
                        else
                        {
                            packetr.WriteUInt8(50);
                        }
                        foreach (var line in RefManager.Rank_Custom5.OrderByDescending(x => x.Value.Point).Take(50).ToList())
                        {
                            packetr.WriteAscii(line.Value.CharName16);
                            packetr.WriteAscii(line.Value.GuildName);
                            packetr.WriteInt32(line.Value.Point);
                        }
                        await session.SendToClient(packetr);
                        if (RefManager.Rank_Custom5.ContainsKey(session.SessionData.Charid))
                        {
                            Packet packets = new Packet(0x171A);
                            // var line = RankUnique.Where(x => x.Value.CharName16 == session.SessionData.Charname).FirstOrDefault();
                            int i = 0;
                            foreach (var line in RefManager.Rank_Custom5.OrderByDescending(x => x.Value.Point))
                            {
                                i++;
                                if (line.Value.CharName16 == session.SessionData.Charname)
                                {
                                    break;

                                }
                            }
                            packets.WriteAscii(session.SessionData.Charname);
                            packets.WriteInt32(i);
                            packets.WriteInt32(RefManager.Rank_Custom1[session.SessionData.Charid].Point);
                            await session.SendToClient(packets);
                        }
                    }
                }
                else if (type == 6)
                {
                    if (RefManager.Rank_Custom6.Count > 0 && RefManager.Rank_Custom1 != null)
                    {
                        Packet packetr = new Packet(0x170E);
                        if (RefManager.Rank_Custom6.Count < 50)
                        {
                            packetr.WriteUInt8(RefManager.Rank_Custom6.Count);
                        }
                        else
                        {
                            packetr.WriteUInt8(50);
                        }
                        foreach (var line in RefManager.Rank_Custom6.OrderByDescending(x => x.Value.Point).Take(50).ToList())
                        {
                            packetr.WriteAscii(line.Value.CharName16);
                            packetr.WriteAscii(line.Value.GuildName);
                            packetr.WriteInt32(line.Value.Point);
                        }
                        await session.SendToClient(packetr);
                        if (RefManager.Rank_Custom6.ContainsKey(session.SessionData.Charid))
                        {
                            Packet packets = new Packet(0x171A);
                            // var line = RankUnique.Where(x => x.Value.CharName16 == session.SessionData.Charname).FirstOrDefault();
                            int i = 0;
                            foreach (var line in RefManager.Rank_Custom6.OrderByDescending(x => x.Value.Point))
                            {
                                i++;
                                if (line.Value.CharName16 == session.SessionData.Charname)
                                {
                                    break;

                                }
                            }
                            packets.WriteAscii(session.SessionData.Charname);
                            packets.WriteInt32(i);
                            packets.WriteInt32(RefManager.Rank_Custom1[session.SessionData.Charid].Point);
                            await session.SendToClient(packets);
                        }
                    }
                }
                else if (type == 7)
                {
                    if (RefManager.Rank_Custom7.Count > 0 && RefManager.Rank_Custom1 != null)
                    {
                        Packet packetr = new Packet(0x170E);
                        if (RefManager.Rank_Custom7.Count < 50)
                        {
                            packetr.WriteUInt8(RefManager.Rank_Custom7.Count);
                        }
                        else
                        {
                            packetr.WriteUInt8(50);
                        }
                        foreach (var line in RefManager.Rank_Custom7.OrderByDescending(x => x.Value.Point).Take(50).ToList())
                        {
                            packetr.WriteAscii(line.Value.CharName16);
                            packetr.WriteAscii(line.Value.GuildName);
                            packetr.WriteInt32(line.Value.Point);
                        }
                        await session.SendToClient(packetr);
                        if (RefManager.Rank_Custom7.ContainsKey(session.SessionData.Charid))
                        {
                            Packet packets = new Packet(0x171A);
                            // var line = RankUnique.Where(x => x.Value.CharName16 == session.SessionData.Charname).FirstOrDefault();
                            int i = 0;
                            foreach (var line in RefManager.Rank_Custom7.OrderByDescending(x => x.Value.Point))
                            {
                                i++;
                                if (line.Value.CharName16 == session.SessionData.Charname)
                                {
                                    break;

                                }
                            }
                            packets.WriteAscii(session.SessionData.Charname);
                            packets.WriteInt32(i);
                            packets.WriteInt32(RefManager.Rank_Custom1[session.SessionData.Charid].Point);
                            await session.SendToClient(packets);
                        }
                    }
                }
                else if (type == 8)
                {
                    if (RefManager.Rank_Custom8.Count > 0 && RefManager.Rank_Custom1 != null)
                    {
                        Packet packetr = new Packet(0x170E);
                        if (RefManager.Rank_Custom8.Count < 50)
                        {
                            packetr.WriteUInt8(RefManager.Rank_Custom8.Count);
                        }
                        else
                        {
                            packetr.WriteUInt8(50);
                        }
                        foreach (var line in RefManager.Rank_Custom8.OrderByDescending(x => x.Value.Point).Take(50).ToList())
                        {
                            packetr.WriteAscii(line.Value.CharName16);
                            packetr.WriteAscii(line.Value.GuildName);
                            packetr.WriteInt32(line.Value.Point);
                        }
                        await session.SendToClient(packetr);
                        if (RefManager.Rank_Custom8.ContainsKey(session.SessionData.Charid))
                        {
                            Packet packets = new Packet(0x171A);
                            // var line = RankUnique.Where(x => x.Value.CharName16 == session.SessionData.Charname).FirstOrDefault();
                            int i = 0;
                            foreach (var line in RefManager.Rank_Custom8.OrderByDescending(x => x.Value.Point))
                            {
                                i++;
                                if (line.Value.CharName16 == session.SessionData.Charname)
                                {
                                    break;

                                }
                            }
                            packets.WriteAscii(session.SessionData.Charname);
                            packets.WriteInt32(i);
                            packets.WriteInt32(RefManager.Rank_Custom1[session.SessionData.Charid].Point);
                            await session.SendToClient(packets);
                        }
                    }
                }
                else if (type == 9)
                {
                    if (RefManager.Rank_Custom9.Count > 0 && RefManager.Rank_Custom1 != null)
                    {
                        Packet packetr = new Packet(0x170E);
                        if (RefManager.Rank_Custom9.Count < 50)
                        {
                            packetr.WriteUInt8(RefManager.Rank_Custom9.Count);
                        }
                        else
                        {
                            packetr.WriteUInt8(50);
                        }
                        foreach (var line in RefManager.Rank_Custom9.OrderByDescending(x => x.Value.Point).Take(50).ToList())
                        {
                            packetr.WriteAscii(line.Value.CharName16);
                            packetr.WriteAscii(line.Value.GuildName);
                            packetr.WriteInt32(line.Value.Point);
                        }
                        await session.SendToClient(packetr);
                        if (RefManager.Rank_Custom9.ContainsKey(session.SessionData.Charid))
                        {
                            Packet packets = new Packet(0x171A);
                            // var line = RankUnique.Where(x => x.Value.CharName16 == session.SessionData.Charname).FirstOrDefault();
                            int i = 0;
                            foreach (var line in RefManager.Rank_Custom9.OrderByDescending(x => x.Value.Point))
                            {
                                i++;
                                if (line.Value.CharName16 == session.SessionData.Charname)
                                {
                                    break;

                                }
                            }
                            packets.WriteAscii(session.SessionData.Charname);
                            packets.WriteInt32(i);
                            packets.WriteInt32(RefManager.Rank_Custom1[session.SessionData.Charid].Point);
                            await session.SendToClient(packets);
                        }
                    }
                }
            }
            catch (Exception EX)
            {
                Log.Warning(EX.Message.ToString());
            }

            return new PacketResult(packet, PacketResultType.Block);
        }
        private async Task<PacketResult> CLIENT_INFO_REQUEST(Packet packet, ISession session, object obj)
        {
            try
            {
                session.SessionData.JobType = packet.ReadUInt8();
                session.SessionData.LatestRegion = packet.ReadInt32();
                session.SessionData.WorldID = packet.ReadInt32();

                if (session.SessionData.JobType != 4)
                {
                    session.SessionData.JobName = packet.ReadAscii();
                }

               
            }
            catch (Exception ex)
            {
                Log.Error(ex.Message.ToString() + "CLIENT_INF_REQ", ConsoleColor.Red);
            }
            return new PacketResult(PacketResultType.Block);

        }
       
        #region FELLOW
        private async Task<PacketResult> USE_FELLOW_SKILL(Packet packet, ISession session, object obj)
        {
            try
            {
                if (!session.CharScreen)
                {
                    Int64 ID64 = packet.ReadInt64();
                    string NameStrID = packet.ReadAscii();
                    byte SkillSlot = packet.ReadUInt8();
                    uint UniqueID = packet.ReadUInt32();

                    if (RefManager.m_RefFellowData.ContainsKey(NameStrID))
                    {
                        if (session.SessionData.FellowPetID64 == ID64)
                        {
                            if (SkillSlot == 1 && RefManager.m_RefFellowData[NameStrID].SkillType_1 == 1)
                            {
                                Packet LiveTitle = new Packet(0x3511, true, false);
                                LiveTitle.WriteAscii(Program.GSPacketKey);
                                LiveTitle.WriteInt32(RefManager.m_RefFellowData[NameStrID].SkillID_1);
                                LiveTitle.WriteUInt32(UniqueID);
                                //LiveTitle.WriteAscii(NameStrID);
                                LiveTitle.WriteUInt8(RefManager.m_RefFellowData[NameStrID].SkillAnimationID);
                                await session.SendToServer(LiveTitle);
                            }
                            else if (SkillSlot == 1 && RefManager.m_RefFellowData[NameStrID].SkillType_1 == 0)
                            {
                                 Packet LiveTitle = new Packet(0x3511, true, false);
                                LiveTitle.WriteAscii(Program.GSPacketKey);
                                LiveTitle.WriteInt32(RefManager.m_RefFellowData[NameStrID].SkillID_1);
                                LiveTitle.WriteUInt32(UniqueID);
                                //LiveTitle.WriteAscii(NameStrID);
                                LiveTitle.WriteUInt8(RefManager.m_RefFellowData[NameStrID].SkillAnimationID);
                                await session.SendToServer(LiveTitle);
                            }
                            else if (SkillSlot == 2)
                            {
                                Packet LiveTitle = new Packet(0x3511, true, false);
                                LiveTitle.WriteAscii(Program.GSPacketKey);
                                LiveTitle.WriteInt32(RefManager.m_RefFellowData[NameStrID].SkillID_2);
                                LiveTitle.WriteUInt32(UniqueID);
                                //LiveTitle.WriteAscii(NameStrID);
                                LiveTitle.WriteUInt8(RefManager.m_RefFellowData[NameStrID].SkillAnimationID);
                                await session.SendToServer(LiveTitle);
                            }
                            else if (SkillSlot == 3)
                            {
                                Packet LiveTitle = new Packet(0x3511, true, false);
                                LiveTitle.WriteAscii(Program.GSPacketKey);
                                LiveTitle.WriteInt32(RefManager.m_RefFellowData[NameStrID].SkillID_3);
                                LiveTitle.WriteUInt32(UniqueID);
                                //LiveTitle.WriteAscii(NameStrID);
                                LiveTitle.WriteUInt8(RefManager.m_RefFellowData[NameStrID].SkillAnimationID);
                                await session.SendToServer(LiveTitle);
                            }
                            else if (SkillSlot == 4)
                            {
                                Packet LiveTitle = new Packet(0x3511, true, false);
                                LiveTitle.WriteAscii(Program.GSPacketKey);
                                LiveTitle.WriteInt32(RefManager.m_RefFellowData[NameStrID].SkillID_4);
                                LiveTitle.WriteUInt32(UniqueID);
                                //LiveTitle.WriteAscii(NameStrID);
                                LiveTitle.WriteUInt8(RefManager.m_RefFellowData[NameStrID].SkillAnimationID);
                                await session.SendToServer(LiveTitle);
                            }
                            else if (SkillSlot == 5)
                            {
                                Packet LiveTitle = new Packet(0x3511, true, false);
                                LiveTitle.WriteAscii(Program.GSPacketKey);
                                LiveTitle.WriteInt32(RefManager.m_RefFellowData[NameStrID].SkillID_5);
                                LiveTitle.WriteUInt32(UniqueID);
                                //LiveTitle.WriteAscii(NameStrID);
                                LiveTitle.WriteUInt8(RefManager.m_RefFellowData[NameStrID].SkillAnimationID);
                                await session.SendToServer(LiveTitle);
                            }
                        }
                    }
                }
            }
            catch (Exception EX)
            {
                Log.Warning(EX.Message.ToString() + "USE_FELLOW_SKILL");
            }
            return new PacketResult(PacketResultType.Block);
        }
        private async Task<PacketResult> SAVE_FELLOW_SKILL(Packet packet, ISession session, object obj)
        {
            try
            {
                if (!session.CharScreen)
                {
                    Int64 ID64 = packet.ReadInt64();
                    string NameStrID = packet.ReadUnicode();
                    byte LastLevel = packet.ReadUInt8();
                    byte SkillSlot = packet.ReadUInt8();
                    byte Active = packet.ReadUInt8();


                    if (RefManager.m_RefFellowData.ContainsKey(NameStrID))
                    {
                        if (session.SessionData.FellowPetID64 == ID64)
                        {
                            _ = Task.Run(() =>
                            {
                                try
                                {
                                    using (var connection = new SqlConnection(Program.Connectionstring))
                                    {
                                        connection.Open(); // OpenAsync() yerine senkron açma daha güvenli

                                        string columnName = $"Enable_Skill_{SkillSlot}";

                                        string query = $"UPDATE _FellowSkillData SET {columnName} = {Active} WHERE ID64 = {ID64}"; 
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
                        }
                    }
                }
            }
            catch (Exception EX)
            {
                Log.Warning(EX.Message.ToString() + "SAVE_FELLOW_SKILL");
            }
            return new PacketResult(PacketResultType.Block);
        }

        #endregion
        private async Task<PacketResult> UPDATE_MACRO_SETTING(Packet packet, ISession session, object obj)
        {
            try
            {
                byte AutoPotion = packet.ReadUInt8();
                byte AutoSkill = packet.ReadUInt8();
                byte AutoHunt = packet.ReadUInt8();
                byte AutoPickup = packet.ReadUInt8();
                byte AutoScroll = packet.ReadUInt8();


                _ = Task.Run(() =>
                {
                    try
                    {
                        using (var connection = new SqlConnection(Program.Connectionstring))
                        {
                            connection.Open(); // OpenAsync() yerine senkron açma daha güvenli

                            string query = $"EXEC _UpdateMacroSetting {session.SessionData.Charid}, {AutoPotion}, {AutoSkill},{AutoHunt}, {AutoPickup}, {AutoScroll}";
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
            }
            catch (Exception EX)
            {
                Log.Warning(EX.Message.ToString() + "UPDATE_MACRO_SETTING");
            }
            return new PacketResult(PacketResultType.Block);
        }

        #region PARTY MEMBER VIEWER
        public class PartyMemberData
        {
            public byte CharLevel { get; set; }
            public int RefObjID { get; set; }
            public int Mastery1 { get; set; }
            public int Mastery2 { get; set; }
        };
        private async Task<PacketResult> PARTY_MEMBER_VIEWER2(Packet packet, ISession session, object obj)
        {
            try
            {
                byte Type = packet.ReadUInt8(); // FromSlot
                string CharNameSendCommand = packet.ReadAscii(); // party Master
                if (Type == 0)
                {
                    byte partymembercount = packet.ReadUInt8();
                    if (partymembercount > 0)
                    {
                        Dictionary<int, PartyMemberData>? PartyMember = new();
                        //PartyMember.Clear();
                        for (byte iss = 0; iss < partymembercount; iss++)
                        {
                            //string PartyMemberName = _pck.ReadAscii();
                            byte CurLevel = packet.ReadUInt8();
                            int RefObjID = packet.ReadInt32(); 
                            int Mastery1 = packet.ReadInt32(); 
                            int Mastery2 = packet.ReadInt32();
                            var Memember = new PartyMemberData();

                            Memember.RefObjID = RefObjID;
                            //  CharName = PartyMemberName,
                            Memember.CharLevel = CurLevel;
                            Memember.Mastery1 = Mastery1;
                            Memember.Mastery2 = Mastery2;

                            PartyMember.TryAdd(iss, Memember);

                        }
                        Packet test = new Packet(0x178E);
                        test.WriteUInt8(1);
                        test.WriteUInt8(PartyMember.Count());

                        foreach (var line in PartyMember)
                        {
                            //test.WriteUnicode(line.Value.CharName);
                            test.WriteInt32(line.Value.RefObjID);
                            test.WriteUInt8(line.Value.CharLevel);
                            test.WriteInt32(line.Value.Mastery1);
                            test.WriteInt32(line.Value.Mastery2);
                        }
                        var Agents = ServerManager.AgentSessions?.FirstOrDefault(x => x.SessionData.Charname == CharNameSendCommand);
                        if(Agents != null)
                        {
                            await Agents.SendToClient(test);
                        }
                    }
                }
                else if (Type == 1)
                {
                    int RefObjID = packet.ReadInt32();
                    byte CurLevel = packet.ReadUInt8();
                    int mastery1 = packet.ReadInt32();
                    int mastery2 = packet.ReadInt32();

                    Packet GetPartyInfo = new Packet(0x178E);
                    GetPartyInfo.WriteUInt8(3);
                    GetPartyInfo.WriteInt32(RefObjID);
                    GetPartyInfo.WriteUInt8(CurLevel);
                    GetPartyInfo.WriteInt32(mastery1);
                    GetPartyInfo.WriteInt32(mastery2);
                    var Agents = ServerManager.AgentSessions?.FirstOrDefault(x => x.SessionData.Charname == CharNameSendCommand);
                    if (Agents != null)
                    {
                        await Agents.SendToClient(GetPartyInfo);
                    }
                }
            }
            catch (Exception EX)
            {
                Log.Warning(EX.Message.ToString() + "HandleTitleManager");
            }
            return new PacketResult(PacketResultType.Block);
        }
        private async Task<PacketResult> PARTY_MEMBER_VIEWER(Packet packet, ISession session, object obj)
        {
            try
            {
                byte Type = packet.ReadUInt8(); // FromSlot
                string CharName = packet.ReadAscii(); // party Master

                var Agents = ServerManager.AgentSessions?.FirstOrDefault(x => x.SessionData.Charname == CharName);
                var Agentsx = ServerManager.AgentSessions?.FirstOrDefault(x => x.SessionData.JobName == CharName);

                if (Agents != null)
                {
                    if (Type == 0) // Call Party Info From Pt Master
                    {
                        Packet GetPartyInfo = new Packet(0x178E);
                        GetPartyInfo.WriteUInt8(0); // type
                        GetPartyInfo.WriteAscii(session.SessionData.Charname);// Message
                        await Agents.SendToClient(GetPartyInfo);
                    }
                    else if (Type == 1)
                    {
                        Packet GetPartyInfo = new Packet(0x178E);
                        GetPartyInfo.WriteUInt8(2); // typee
                        GetPartyInfo.WriteAscii(session.SessionData.Charname);// Message
                        await Agents.SendToClient(GetPartyInfo);
                    }
                }
                else if (Agentsx != null)
                {
                    if (Type == 0) // Call Party Info From Pt Master
                    {
                        Packet GetPartyInfo = new Packet(0x178E);
                        GetPartyInfo.WriteUInt8(0); // type
                        GetPartyInfo.WriteAscii(session.SessionData.Charname);// Message
                        await Agentsx.SendToClient(GetPartyInfo);
                    }
                    else if (Type == 1)
                    {
                        Packet GetPartyInfo = new Packet(0x178E);
                        GetPartyInfo.WriteUInt8(2); // type
                        GetPartyInfo.WriteAscii(session.SessionData.Charname);// Message
                        await Agentsx.SendToClient(GetPartyInfo);
                    }
                }

            }
            catch (Exception EX)
            {
                Log.Warning(EX.Message.ToString() + "PARTY_MEMBER_VIEWER");
            }
            return new PacketResult(PacketResultType.Block);
        }
        #endregion

        enum eGuiRequestType : byte
        {
            EventRegisterRequest = 16,
            EventRegisterCancelRequest = 17
        }
        private async Task<PacketResult> HandleGuiPackets(Packet packet, ISession session, object obj)
        {
            try
            {
                byte type = packet.ReadUInt8();
                if (type == 0)
                {
                    if (!session.SessionData.TitleManagerPacket)
                    {
                        session.SessionData.TitleManagerPacket = true;

                        if (session.SessionData.CharTitles.Count() > 0)
                        {
                            Packet stAckMsg = new Packet(0x200A);
                            stAckMsg.WriteUInt8(session.SessionData.CharTitles.Count());

                            foreach (var stRecord in session.SessionData.CharTitles.OrderBy(x => x))
                            {
                                stAckMsg.WriteUInt8(stRecord);
                                if (session.SessionData.EUChar)
                                {

                                    if (RefManager.RefHwan.ContainsKey(Convert.ToByte(stRecord)))
                                    {
                                        stAckMsg.WriteAscii(RefManager.RefHwan[(Convert.ToByte(stRecord))].Title_EU70);
                                    }
                                    else
                                    {
                                        stAckMsg.WriteAscii("dummy");
                                    }
                                }
                                else if (session.SessionData.CHChar)
                                {
                                    if (RefManager.RefHwan.ContainsKey(Convert.ToByte(stRecord)))
                                    {
                                        stAckMsg.WriteAscii(RefManager.RefHwan[(Convert.ToByte(stRecord))].Title_CH70);
                                    }
                                    else
                                    {
                                        stAckMsg.WriteAscii("dummy");
                                    }
                                }
                            }
                            await session.SendToClient(stAckMsg);
                        }

                        if (session.SessionData.CharacterTitleColors.Count() > 0)
                        {
                            Packet stAckMsgColor = new Packet(0x200B);
                            stAckMsgColor.WriteUInt8(session.SessionData.CharacterTitleColors.Count());

                            foreach (var stRecord in session.SessionData.CharacterTitleColors.OrderBy(x => x.Value.ID))
                            {
                                stAckMsgColor.WriteInt32(stRecord.Value.ID);
                                stAckMsgColor.WriteAscii(stRecord.Value.ColorName);

                                int argbInputColor = Int32.Parse(stRecord.Value.ColorCode.Replace("#", ""), NumberStyles.HexNumber);
                                stAckMsgColor.WriteUInt32(argbInputColor);
                            }

                            await session.SendToClient(stAckMsgColor);
                        }

                    }

                }
                else if (type == 1)
                {
                    if (!session.SessionData.IconMgrPacket)
                    {
                        session.SessionData.IconMgrPacket = true;

                        int nCharDBID = session.SessionData.Charid;

                        if (session.SessionData.CharacterIcons.Count() > 0 && RefManager.m_RefIconsMediaPath.Count() > 0)
                        {
                            Packet stAckMsg = new Packet(0x201B);
                            stAckMsg.WriteUInt8(session.SessionData.CharacterIcons.Count());
                            foreach (var stRecord in session.SessionData.CharacterIcons)
                            {
                                stAckMsg.WriteInt32(stRecord.Value.IconID);
                                if (RefManager.m_RefIconsMediaPath.ContainsKey(stRecord.Key))
                                {
                                    stAckMsg.WriteAscii(RefManager.m_RefIconsMediaPath[stRecord.Key]);
                                }
                                else
                                {
                                    stAckMsg.WriteAscii("dummy");

                                }
                                stAckMsg.WriteUInt8(stRecord.Value.Side);
                            }
                            await session.SendToClient(stAckMsg);
                        }


                    }

                }
                else if (type == 2)
                {
                    if (!session.SessionData.UniqueHistoryPacket)
                    {
                        session.SessionData.UniqueHistoryPacket = true;

                        if (RefManager.UniqueLog.Count() > 0)
                        {
                            Packet stAckMsg = new Packet(0x171B);
                            stAckMsg.WriteUInt8(RefManager.UniqueLog.Count());

                            foreach (var it in RefManager.UniqueLog.OrderBy(x => x.Value.State))
                            {
                                stAckMsg.WriteInt32(it.Key);
                                stAckMsg.WriteUnicode(it.Value.KillerName);
                                stAckMsg.WriteUInt8(it.Value.State);
                                stAckMsg.WriteInt64(it.Value.Time);
                                stAckMsg.WriteInt32(it.Value.KilledRegionID);
                                stAckMsg.WriteInt32(it.Value.KilledX);
                                stAckMsg.WriteInt32(it.Value.KilledY);
                                stAckMsg.WriteInt32(it.Value.KilledZ);

                                if (it.Value.DMGMETER != null)
                                {
                                    stAckMsg.WriteUInt8((byte)it.Value.DMGMETER.Count);
                                    foreach (var dps in it.Value.DMGMETER.OrderByDescending(o => o.Value).Take(8))
                                    {
                                        stAckMsg.WriteAscii(dps.Key);
                                        stAckMsg.WriteAscii(AgentServer.FormatNumber(dps.Value));
                                    }
                                }
                                else
                                {
                                    stAckMsg.WriteUInt8(0); // Boş bir liste olduğunu belirtir
                                }
                            }

                            await session.SendToClient(stAckMsg);
                        }
                    }
                }
                else if (type == 3)
                {
                    if (!session.SessionData.EventRegisterPacket)
                    {
                        session.SessionData.EventRegisterPacket = true;
                        if (RefManager.m_RefEventRegister.Count() > 0)
                        {
                            Packet stAckMsg = new Packet(0x171C);
                            stAckMsg.WriteUInt8(RefManager.m_RefEventRegister.Count());

                            foreach (var it in RefManager.m_RefEventRegister)
                            {
                                stAckMsg.WriteUInt8(it.Key);
                                stAckMsg.WriteUnicode(it.Value.Name);
                                stAckMsg.WriteUnicode(it.Value.Description);
                            }

                            await session.SendToClient(stAckMsg);
                        }
                    }
                }
                else if (type == 4)
                {
                    if (!session.SessionData.EventSchedulePacket)
                    {
                        session.SessionData.EventSchedulePacket = true;
                        if (RefManager.m_RefEventSchedule.Count() > 0)
                        {
                            Packet stAckMsg = new Packet(0x171E);
                            stAckMsg.WriteUInt8(RefManager.m_RefEventSchedule.Count());

                            foreach (var it in RefManager.m_RefEventSchedule)
                            {
                                stAckMsg.WriteInt32(it.Value.ID);
                                stAckMsg.WriteUnicode(it.Value.EventName);
                                stAckMsg.WriteUInt8(it.Value.Day);
                                stAckMsg.WriteUnicode(it.Value.Time);
                            }

                            await session.SendToClient(stAckMsg);
                        }
                    }
                }
                else if (type == 5)
                {

                    if (session.SessionData.CharacterChest.Count() != 0)
                    {
                        Packet stAckMsg = new Packet(0x205E);
                        stAckMsg.WriteInt32(session.SessionData.CharacterChest.Count());
                        foreach (var stRecord in session.SessionData.CharacterChest)
                        {
                            stAckMsg.WriteInt32(stRecord.Value.ID);
                            stAckMsg.WriteInt32(stRecord.Value.ItemID);
                            stAckMsg.WriteInt32(stRecord.Value.Quantity);
                            stAckMsg.WriteAscii(stRecord.Value.Date ?? string.Empty);
                            stAckMsg.WriteAscii(stRecord.Value.Type ?? string.Empty);
                            stAckMsg.WriteUInt8(stRecord.Value.Plus);
                        }
                        await session.SendToClient(stAckMsg);
                    }
                }
                else if (type == 6)
                {
                    if (RefManager.m_ActiveTitleNameNew.ContainsKey(session.SessionData.Charname))
                    {
                        RefManager.m_ActiveTitleNameNew.Remove(session.SessionData.Charname);

                        Packet stAckMsg = new Packet(0x202C);
                        stAckMsg.WriteAscii(session.SessionData.Charname);
                        await ServerManager.BroadcastPacket(stAckMsg);
                        _ = Task.Run(() =>
                        {
                            try
                            {
                                using (var connection = new SqlConnection(Program.Connectionstring))
                                {
                                    connection.Open(); // OpenAsync() yerine senkron açma daha güvenli

                                    string query = $"DELETE FROM _ActiveTitleNameNew WHERE CharName16 = '{session.SessionData.Charname}'";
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
                    }
                }
                else if (type == 8)
                {
                    int AchievementID = packet.ReadInt32();
                    if (session.SessionData.CharacterAchievement.ContainsKey(AchievementID))
                    {
                        if (session.SessionData.CharacterAchievement[AchievementID].State == 1)
                        {
                            if (RefManager.m_RefAchievements[AchievementID].RewardType == 0)
                            {
                                byte TitleID = RefManager.m_RefAchievements[AchievementID].RewardTitleID;
                                if (RefManager.m_RefTitleNameNew.ContainsKey(TitleID))
                                {
                                    if (RefManager.m_ActiveTitleNameNew.ContainsKey(session.SessionData.Charname))
                                    {
                                        RefManager.m_ActiveTitleNameNew[session.SessionData.Charname] = TitleID;
                                    }
                                    else
                                    {
                                        RefManager.m_ActiveTitleNameNew.TryAdd(session.SessionData.Charname, TitleID);
                                    }
                                    Packet stAckMsg = new Packet(0x202B);
                                    stAckMsg.WriteAscii(session.SessionData.Charname);
                                    stAckMsg.WriteAscii(RefManager.m_RefTitleNameNew[TitleID]);
                                    await ServerManager.BroadcastPacket(stAckMsg);

                                    _ = Task.Run(() =>
                                    {
                                        try
                                        {
                                            using (var connection = new SqlConnection(Program.Connectionstring))
                                            {
                                                connection.Open(); // OpenAsync() yerine senkron açma daha güvenli

                                                string query = $"EXEC _HandleNewTitles '{session.SessionData.Charname}', {TitleID}";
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
                                }
                            }
                        }
                    }
                }
                else if (type == 10)
                {
                    int RefRewardDbID = packet.ReadInt32();

                    if (RefManager.m_AttendanceReward.ContainsKey(RefRewardDbID))
                    {
                        IEnumerable<_AttendanceRewardLog> rewardlog;
                        using (var connection = new SqlConnection(Program.Connectionstring))
                        {
                            await connection.OpenAsync();

                            rewardlog = await connection.QueryAsync<_AttendanceRewardLog>($"SELECT * FROM _AttendanceRewardLog with (nolock) WHERE CharID = {session.SessionData.Charid} AND CanTake = 1 AND AlreadyTaken = 0");


                            if (rewardlog.Count() > 0)
                            {
                                foreach (var line in rewardlog)
                                {
                                    if (line.RefRewardID == RefRewardDbID)
                                    {
                                        await sqlQueryHelper.AddItemToChest(session.SessionData.Charid, RefManager.m_AttendanceReward[RefRewardDbID].ItemCodeName128,
                                            RefManager.m_AttendanceReward[RefRewardDbID].ItemCount, "Daily Login Event", 0);

                                        string query = $"UPDATE _AttendanceRewardLog SET CanTake=0, AlreadyTaken =1 WHERE  CharID = {session.SessionData.Charid} and RefRewardID = {RefRewardDbID}";

                                        using (var command = new SqlCommand(query, connection))
                                        {
                                            await command.ExecuteNonQueryAsync();

                                        }
                                        Packet stMsg = new Packet(0x169C);
                                        stMsg.WriteUInt8(12);
                                        stMsg.WriteUnicode("item [%ls] added to chest.");
                                        stMsg.WriteInt32(RefManager.m_AttendanceReward[RefRewardDbID].ItemID);
                                        await session.SendToClient(stMsg);
                                    }
                                }


                                var rewardlogsecond = await connection.QueryAsync<_AttendanceRewardLog>($"SELECT * FROM _AttendanceRewardLog with (nolock) WHERE CharID = {session.SessionData.Charid} AND CanTake = 1 AND AlreadyTaken = 0");
                                if (rewardlogsecond.Count() > 0)
                                {
                                    Packet logpacket = new Packet(0x209A);
                                    logpacket.WriteUInt8(rewardlogsecond.Count());
                                    foreach (var line in rewardlogsecond)
                                    {
                                        logpacket.WriteInt32(line.RefRewardID);
                                    }
                                    await session.SendToClient(logpacket);
                                }
                            }
                        }
                    }
                }
                else if (type == 13)
                {
                    if (!session.SessionData.AttendancePacket)
                    {
                        session.SessionData.AttendancePacket = true;

                        Packet logpacket = new Packet(0x208C);
                        logpacket.WriteUInt8(session.SessionData.AttendanceDayCount);
                        await session.SendToClient(logpacket);


                        IEnumerable<_AttendanceRewardLog> rewardlog;
                        using (var connection = new SqlConnection(Program.Connectionstring))
                        {
                            await connection.OpenAsync();
                            rewardlog = await connection.QueryAsync<_AttendanceRewardLog>($"SELECT * FROM _AttendanceRewardLog with (nolock) WHERE CharID = {session.SessionData.Charid} AND CanTake = 1 AND AlreadyTaken = 0");
                        }
                        if (rewardlog.Count() > 0)
                        {
                            Packet logpacketx = new Packet(0x209A);
                            logpacketx.WriteUInt8(rewardlog.Count());
                            foreach (var line in rewardlog)
                            {
                                logpacketx.WriteInt32(line.RefRewardID);
                            }
                            await session.SendToClient(logpacketx);

                        }
                    }
                }
                else if (type == 14)
                {
                    DateTime currentTime = DateTime.Now;
                    string currentDate = currentTime.ToString("yyyy-MM-dd");

                    if (session.SessionData.LastAttendedDate != currentDate)
                    {
                        session.SessionData.LastAttendedDate = currentDate;

                        int Result = -1;
                        using (var connection = new SqlConnection(Program.Connectionstring))
                        {
                            await connection.OpenAsync();

                            using (var command = new SqlCommand("[dbo].[_AttendanceEvent]", connection))
                            {
                                command.CommandType = CommandType.StoredProcedure;

                                command.Parameters.AddWithValue("@CharID", session.SessionData.Charid);
                                command.Parameters.AddWithValue("@Date", currentDate);

                                var returnValueParam = new SqlParameter("@ReturnValue", SqlDbType.Int)
                                {
                                    Direction = ParameterDirection.Output
                                };
                                command.Parameters.Add(returnValueParam);

                                await command.ExecuteNonQueryAsync();

                                Result = (int)returnValueParam.Value;
                            }
                        }
                        if (Result == 1)
                        {
                            session.SessionData.AttendanceDayCount++;

                            Packet stMsg = new Packet(0x168A);
                            stMsg.WriteUInt8(NoticeType.YELLOW_RIGHT);
                            stMsg.WriteUnicode("Attended.Cheer up your day!!");
                            await session.SendToClient(stMsg);



                            Packet logpacket = new Packet(0x208C);
                            logpacket.WriteUInt8(session.SessionData.AttendanceDayCount);
                            await session.SendToClient(logpacket);


                            IEnumerable<_AttendanceRewardLog> rewardlog;
                            using (var connection = new SqlConnection(Program.Connectionstring))
                            {
                                await connection.OpenAsync();
                                rewardlog = await connection.QueryAsync<_AttendanceRewardLog>($"SELECT * FROM _AttendanceRewardLog with (nolock) WHERE CharID = {session.SessionData.Charid} AND CanTake = 1 AND AlreadyTaken = 0");
                            }

                            if (rewardlog.Count() > 0)
                            {
                                Packet logpacket2 = new Packet(0x209A);
                                logpacket2.WriteUInt8(rewardlog.Count());
                                foreach (var line in rewardlog)
                                {
                                    logpacket2.WriteInt32(line.RefRewardID);
                                }
                                await session.SendToClient(logpacket2);

                            }
                        }
                    }
                }
                else if (type == 15)
                {
                    byte datasize = packet.ReadUInt8();
                    for (int i = 0; i < datasize; i++)
                    {
                        byte Slot = packet.ReadUInt8();
                        byte Activate = packet.ReadUInt8();
                        byte Value = packet.ReadUInt8();

                        _ = Task.Run(() =>
                        {
                            try
                            {
                                using (var connection = new SqlConnection(Program.Connectionstring))
                                {
                                    connection.Open(); // OpenAsync() yerine senkron açma daha güvenli

                                    string query = $"EXEC _SaveMacroAutoPotionSetting {session.SessionData.Charid}, {Slot}, {Activate}, {Value}";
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
                    }
                }
                else if (type == 18)
                {
                    uint FellowUniqueID = packet.ReadUInt32();
                    byte FellowLevel = packet.ReadUInt8();
                    if (session.SessionData.FellowPetUniqueID == FellowUniqueID && session.SessionData.FellowItemID != 0)
                    {
                        foreach (var data in RefManager.m_RefFellowData)
                        {
                            if (data.Value.ItemID == session.SessionData.FellowItemID && data.Value.SelfSkill_1 > 0 && FellowLevel >= data.Value.SelfSkill_Active_Level_1)
                            {
                                //CFilterDbSet::LivePetSkill(pState->GetFellowUniqueID(), data.second.SelfSkill_1);
                                Packet stMsg = new Packet(0x3528, false, false);
                                stMsg.WriteAscii(Program.GSPacketKey);
                                stMsg.WriteUInt32(session.SessionData.FellowPetUniqueID);
                                stMsg.WriteInt32(data.Value.SelfSkill_1);
                                await session.SendToServer(stMsg);
                                break;

                            }
                        }
                    }
                }
                else if (type == 22)
                {
                    byte safetytype = packet.ReadUInt8();
                    if (safetytype == 0)
                    {
                        int gecensaniye = Convert.ToInt32(DateTime.Now.Subtract(session.SessionData.LAST_LOCK_MAIL_TIME).TotalSeconds);
                        if (gecensaniye < 180)
                        {
                            int kalanSaniye = 180 - gecensaniye;
                            string noticeMessage = string.Format(RefManager.GetNoticeMessage("MSG_LOCK_NOT_COMPLETED"), kalanSaniye);
                            Packet stMsg = new Packet(0x168A);
                            stMsg.WriteUInt8(NoticeType.WARNING);
                            stMsg.WriteUnicode(noticeMessage);
                            await session.SendToClient(stMsg);
                            return new PacketResult(PacketResultType.Block);
                        }

                        session.SessionData.LAST_LOCK_MAIL_TIME = DateTime.Now;
                        Random random = new Random();
                        int randomNumber = random.Next(10000000, 100000000);

                        string recipientEmail = session.SessionData.MailAddress;
                        string subject = "JTGuard - Item Lock Code";
                        string body = $"<p>Merhaba {session.SessionData.Charname},</p><p>Kilitlemek istediğin itemin doğrulama kodu : {randomNumber}</p><p>Kodu girmek için 3 dakikanız var.</p>";

                        // E-posta gönderimi arka planda gerçekleştirme
                        SendEmailInBackground(recipientEmail, subject, body);

                        session.SessionData.LockCode = randomNumber;

                        Packet Mailpck = new Packet(0x1209, false, false);
                        Mailpck.WriteUInt8(1); /// START TIMER
                        await session.SendToClient(Mailpck);
                    }
                    else if (safetytype == 1)
                    {
                        int gecensaniye = Convert.ToInt32(DateTime.Now.Subtract(session.SessionData.LAST_UNLOCK_MAIL_TIME).TotalSeconds);
                        if (gecensaniye < 180)
                        {
                            int kalanSaniye = 180 - gecensaniye;
                            string noticeMessage = string.Format(RefManager.GetNoticeMessage("MSG_UNLOCK_NOT_COMPLETED"), kalanSaniye);
                            Packet stMsg = new Packet(0x168A);
                            stMsg.WriteUInt8(NoticeType.WARNING);
                            stMsg.WriteUnicode(noticeMessage);
                            await session.SendToClient(stMsg);
                            return new PacketResult(PacketResultType.Block);
                        }

                        session.SessionData.LAST_UNLOCK_MAIL_TIME = DateTime.Now;
                        Random random = new Random();
                        int randomNumber = random.Next(10000000, 100000000);

                        string recipientEmail = session.SessionData.MailAddress;
                        string subject = "JTGuard - Item Unlock Code";
                        string body = $"<p>Merhaba {session.SessionData.Charname},</p><p>Kilidini açmak istediğin itemin doğrulama kodu : {randomNumber}</p><p>Kodu girmek için 3 dakikanız var.</p>";

                        // E-posta gönderimi arka planda gerçekleştirme
                        SendEmailInBackground(recipientEmail, subject, body);

                        session.SessionData.UnLockCode = randomNumber;

                        Packet Mailpck = new Packet(0x1209, false, false);
                        Mailpck.WriteUInt8(2); /// START TIMER // UUNLOCKER
                        await session.SendToClient(Mailpck);
                    }
                }
                else if (type == 23)
                {
                    if (RefManager.m_RefEventMapSettings.ContainsKey(session.SessionData.LatestRegion))
                    {
                        return new PacketResult(PacketResultType.Block);
                    }
                    else if (RefManager.m_RefEventMapSettings.ContainsKey(session.SessionData.WorldID))
                    {
                        return new PacketResult(PacketResultType.Block);
                    }
                    string TargetName = packet.ReadUnicode();
                    int gecensaniye = Convert.ToInt32(DateTime.Now.Subtract(session.SessionData.LAST_CHAR_INFO_DELAY).TotalSeconds);
                    if (gecensaniye < _serverSettings.SHOW_CHAR_INFO_DELAY)
                    {
                        int kalanSaniye = _serverSettings.SHOW_CHAR_INFO_DELAY - gecensaniye;
                        string noticeMessage = string.Format(RefManager.GetNoticeMessage("MSG_CHAR_INFO_DELAY"), kalanSaniye);
                        Packet stMsg = new Packet(0x168A);
                        stMsg.WriteUInt8(NoticeType.WARNING);
                        stMsg.WriteUnicode(noticeMessage);
                        await session.SendToClient(stMsg);
                        return new PacketResult(PacketResultType.Block);
                    }
                    var pSession = ServerManager.AgentSessions?.FirstOrDefault(x => x.SessionData.Charname == TargetName);
                    if (pSession != null)
                    {
                        if (pSession.SessionData.HideCharInformation)
                        {
                            Packet stMsgx = new Packet(0x5015);
                            stMsgx.WriteUInt8(7);
                            await session.SendToClient(stMsgx);
                            return new PacketResult(PacketResultType.Block);
                        }
                        else
                        {
                            Packet stMsgx = new Packet(0x5015);
                            stMsgx.WriteUInt8(8);
                            await session.SendToClient(stMsgx);

                            session.SessionData.LAST_CHAR_INFO_DELAY = DateTime.Now;
                            Packet xpacket = new Packet(0x3537);
                            xpacket.WriteAscii(Program.GSPacketKey);
                            xpacket.WriteAscii(session.SessionData.Charname); // its sender
                            await pSession.SendToServer(xpacket);

                        }
                    }
                }
                else if (type == 24)
                {
                    bool Value = packet.ReadBool();
                    bool SecondaryPWRememberPC = packet.ReadBool();
                    if (session.SessionData.HideCharInformation != Value)
                    {
                        session.SessionData.HideCharInformation = Value;

                        _ = Task.Run(() =>
                        {
                            try
                            {
                                using (var connection = new SqlConnection(Program.Connectionstring))
                                {
                                    connection.Open(); // OpenAsync() yerine senkron açma daha güvenli

                                    string query = $"EXEC _HandleCharSettings '{session.SessionData.Charname}', {Value}";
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
                    }


                    if (session.SessionData.SecondPwRememberPC != SecondaryPWRememberPC)
                    {
                        var secondaryPasswordData = await sqlQueryHelper.GetSecondaryPasswordData(session.PlayerUserID);
                        if (secondaryPasswordData != null)
                        {
                            await sqlQueryHelper.UpdateSecondaryPasswordData(session.PlayerUserID, secondaryPasswordData.Password, SecondaryPWRememberPC, session.SessionData.Hwid);
                            session.SessionData.SecondPwRememberPC = SecondaryPWRememberPC;
                        }
                    }


                }
                else if (type == 25)
                {
                    byte UniqueType = packet.ReadUInt8();
                    string column = "";

                    if (UniqueType == 0) column = "TGCalled";
                    else if (UniqueType == 1) column = "CerberusCalled";
                    else if (UniqueType == 2) column = "IvyCalled";
                    else if (UniqueType == 3) column = "UruchiCalled";
                    else if (UniqueType == 4) column = "IsyCalled";

                    if (!string.IsNullOrEmpty(column))
                    {
                        using (var connection = new SqlConnection(Program.Connectionstring))
                        {
                            await connection.OpenAsync();

                            var line = await connection.QueryFirstOrDefaultAsync<_CharInstanceWorldData>($"SELECT * FROM {_serverSettings.ShardDB}.._CharInstanceWorldData with(nolock) WHERE CharID = {session.SessionData.Charid} and WorldID = {99}");
                            if (line != null)
                            {
                                var getshadowmobstate = await connection.QueryAsync<_____ShadowDungeon>($"SELECT * FROM _____ShadowDungeon with (nolock) WHERE WorldID = {99} and LayerID = {line.LayerID}");
                                if (getshadowmobstate != null && getshadowmobstate.Count() > 0)
                                {
                                    foreach (var linex in getshadowmobstate)
                                    {
                                        var columnValue = linex.GetType().GetProperty(column).GetValue(linex, null);
                                        if (columnValue != null && (bool)columnValue)
                                        {
                                            return new PacketResult(PacketResultType.Block);
                                        }
                                        else
                                        {
                                            await sqlQueryHelper.EXEC_QUERY($"UPDATE _____ShadowDungeon SET {column} = 1 WHERE WorldID = {line.WorldID} and LayerID = {line.LayerID}");
                                            Packet oopck = new Packet(0x3538);
                                            oopck.WriteAscii(Program.GSPacketKey);
                                            oopck.WriteUInt8(UniqueType);
                                            await session.SendToServer(oopck);
                                        }
                                    }
                                }
                                else
                                {
                                    Packet aapck = new Packet(0x3538);
                                    aapck.WriteAscii(Program.GSPacketKey);
                                    aapck.WriteUInt8(UniqueType);
                                    await session.SendToServer(aapck);
                                    await sqlQueryHelper.EXEC_QUERY($"INSERT INTO _____ShadowDungeon (CharID, WorldID, LayerID, TGCalled, CerberusCalled, IvyCalled, UruchiCalled, IsyCalled) VALUES ({session.SessionData.Charid}, {line.WorldID}, {line.LayerID}, {(UniqueType == 0 ? 1 : 0)}, {(UniqueType == 1 ? 1 : 0)}, {(UniqueType == 2 ? 1 : 0)}, {(UniqueType == 3 ? 1 : 0)}, {(UniqueType == 4 ? 1 : 0)})");
                                }

                                // Sorgulanan uniquelerin sayısını almak için
                                int uniqueSpawnCount = await connection.QueryFirstOrDefaultAsync<int>($"SELECT SUM((CASE WHEN TGCalled = 1 THEN 1 ELSE 0 END) + (CASE WHEN CerberusCalled = 1 THEN 1 ELSE 0 END) + (CASE WHEN IvyCalled = 1 THEN 1 ELSE 0 END) + (CASE WHEN UruchiCalled = 1 THEN 1 ELSE 0 END) + (CASE WHEN IsyCalled = 1 THEN 1 ELSE 0 END)) AS TrueCount FROM _____ShadowDungeon with (nolock) WHERE WorldID = 99 AND LayerID = {line.LayerID}");

                                Packet uniquecountpck = new Packet(0x5040);
                                uniquecountpck.WriteInt32(uniqueSpawnCount);
                                uniquecountpck.WriteInt32(5);
                                await AgentServer.BroadcastPacketbyWorldIDAndLayerID(line.WorldID, line.LayerID, uniquecountpck);

                                //Log.Warning($"{uniqueSpawnCount}");
                                var TimerWorldandPlayer = new TimerWorldandPlayer();
                                TimerWorldandPlayer.WorldID = line.WorldID;
                                TimerWorldandPlayer.LayerID = line.LayerID;

                            }
                        }
                    }
                }

                else if (type == 26)
                {
                    byte recalltype = packet.ReadUInt8();
                    int Price = 0;
                    if (recalltype == 0)
                    {
                        Price = _serverSettings.StatRecallSilkPrice;
                    }
                    else if (recalltype == 1)
                    {
                        Price = _serverSettings.StatRecallGoldPrice;
                    }
                    _ = Task.Run(() =>
                    {
                        try
                        {
                            using (var connection = new SqlConnection(Program.Connectionstring))
                            {
                                connection.OpenAsync();

                                string query = $"EXEC _StatRecallbyCharID {session.SessionData.JID}, {session.SessionData.Charid}, {recalltype}, {Price}";
                                using (var command = new SqlCommand(query, connection))
                                {
                                    command.CommandTimeout = 600;
                                    command.ExecuteNonQuery();
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            Log.Error($"stat recall: {ex.Message}");
                        }
                    });
                }
                else if(type == 27)
                {
                    if(_serverSettings.EnableLuckySpinSilk)
                    {
                        int Price = _serverSettings.LuckySpinPrice;

                        int CurrentSilk = await sqlQueryHelper.prod_int($"SELECT silk_own FROM {_serverSettings.AccountDB}..SK_Silk WITH (NOLOCK) WHERE JID = {session.SessionData.JID}", Program.Connectionstring);

                        if (CurrentSilk != -1 && CurrentSilk >= Price)
                        {
                            // Yeterli silk varsa güncelle
                            int newSilkAmount = CurrentSilk - Price;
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
                                    Log.Error($"lucky spin: {ex.Message}");
                                }
                            });
                            // Paket gönderme işlemi
                            Packet packeta = new Packet(0x3527);
                            packeta.WriteAscii(Program.GSPacketKey);
                            packeta.WriteInt32(newSilkAmount);
                            await session.SendToServer(packeta);


                            var rng = new Random();
                            int totalRate = RefManager.m_LuckySpin.Sum(item => item.Value.Rate);
                            int roll = rng.Next(1, totalRate + 1);

                            int cumulativeRate = 0;
                            var selectedItem = RefManager.m_LuckySpin.FirstOrDefault(item =>
                            {
                                cumulativeRate += item.Value.Rate;
                                return roll <= cumulativeRate;
                            });


                            if (selectedItem.Value != null)
                            {

                                await sqlQueryHelper.AddItemToChest2(session.SessionData.Charid, selectedItem.Value.ItemID, selectedItem.Value.Amount, "Lucky Spin", 0);

                                Packet stMsgx = new Packet(0x169C);
                                stMsgx.WriteUInt8(12);
                                stMsgx.WriteUnicode("You won! item [%ls] added to chest.");
                                stMsgx.WriteInt32(selectedItem.Value.ItemID);
                                await session.SendToClient(stMsgx);
                            }
                        }
                        else
                        {
                            Packet stMsg = new Packet(0x168A);
                            stMsg.WriteUInt8(NoticeType.WARNING);
                            stMsg.WriteUnicode("This purchase cannot complete due to insufficient silks.");
                            await session.SendToClient(stMsg);
                        }
                    }
                    else /// gold
                    {
                        int Price = _serverSettings.LuckySpinPrice;

                        int CurrentSilk = await sqlQueryHelper.prod_int($"SELECT RemainGold FROM {_serverSettings.ShardDB}.._Char WITH (NOLOCK) WHERE CharID = {session.SessionData.Charid}", Program.Connectionstring);
                        if (CurrentSilk != -1 && CurrentSilk >= Price)
                        {
                            // Yeterli silk varsa güncelle
          
                            _ = Task.Run(() =>
                            {
                                try
                                {
                                    using (var connection = new SqlConnection(Program.Connectionstring))
                                    {
                                        connection.OpenAsync();

                                        string query2 = $"EXEC __LiveGold {session.SessionData.Charid}, {Price}, 0";
                                        using (var command = new SqlCommand(query2, connection))
                                        {
                                            command.CommandTimeout = 600;
                                            command.ExecuteNonQuery();
                                        }
                                    }
                                }
                                catch (Exception ex)
                                {
                                    Log.Error($"lucky spin: {ex.Message}");
                                }
                            });


                            var rng = new Random();
                            int totalRate = RefManager.m_LuckySpin.Sum(item => item.Value.Rate);
                            int roll = rng.Next(1, totalRate + 1);

                            int cumulativeRate = 0;
                            var selectedItem = RefManager.m_LuckySpin.FirstOrDefault(item =>
                            {
                                cumulativeRate += item.Value.Rate;
                                return roll <= cumulativeRate;
                            });


                            if (selectedItem.Value != null)
                            {

                                await sqlQueryHelper.AddItemToChest2(session.SessionData.Charid, selectedItem.Value.ItemID, selectedItem.Value.Amount, "Lucky Spin", 0);

                                Packet stMsgx = new Packet(0x169C);
                                stMsgx.WriteUInt8(12);
                                stMsgx.WriteUnicode("You won! item [%ls] added to chest.");
                                stMsgx.WriteInt32(selectedItem.Value.ItemID);
                                await session.SendToClient(stMsgx);
                            }
                        }
                        else
                        {
                            Packet stMsg = new Packet(0x168A);
                            stMsg.WriteUInt8(NoticeType.WARNING);
                            stMsg.WriteUnicode("This purchase cannot complete due to insufficient golds.");
                            await session.SendToClient(stMsg);
                        }
                    }
                }
                else if (type == 28)
                {
                    byte recalltype = packet.ReadUInt8();
                    int Price = 0;
                    if (recalltype == 0)
                    {
                        Price = _serverSettings.PlayTimeResetSilk;
                    }
                    else if (recalltype == 1)
                    {
                        Price = _serverSettings.PlayTimeResetGold;
                    }
                    _ = Task.Run(() =>
                    {
                        try
                        {
                            using (var connection = new SqlConnection(Program.Connectionstring))
                            {
                                connection.OpenAsync();

                                string query = $"EXEC _ResetPlayTime {session.SessionData.JID}, {session.SessionData.Charid}, {recalltype}, {Price}";
                                using (var command = new SqlCommand(query, connection))
                                {
                                    command.CommandTimeout = 600;
                                    command.ExecuteNonQuery();
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            Log.Error($"play time nedir amk çocuğu: {ex.Message}");
                        }
                    });
                }
            }
            catch (Exception EX)
            {
                Log.Warning(EX.Message.ToString() + "HandleGuiPackets");
            }
            return new PacketResult(PacketResultType.Block);
        }
        private void SendEmailInBackground(string recipient, string subject, string body)
        {
            EmailService emailService = new EmailService();
            Task.Run(() => emailService.SendEmailAsync(recipient, subject, body));
        }

        private async Task<PacketResult> GInterfaceIsReady(Packet packet, ISession session, object obj)
        {
            try
            {
                if (session.SessionData.FirstSpawn)
                {
                    Packet stMsgx = new Packet(0x5015);
                    stMsgx.WriteUInt8(9);
                    stMsgx.WriteBool(session.SessionData.HideCharInformation);
                    stMsgx.WriteBool(session.SessionData.SecondPwRememberPC);
                    await session.SendToClient(stMsgx);

                    Packet Mailpck = new Packet(0x1209);
                    Mailpck.WriteUInt8(0);
                    if(session.SessionData.MailAddress != null)
                    Mailpck.WriteAscii(session.SessionData.MailAddress);
                    else
                    Mailpck.WriteAscii("");
                    await session.SendToClient(Mailpck);

                    int nCharDBID = session.SessionData.Charid;
                    IEnumerable<_MacroAutoPotion> MacroAutoPotion;
                    IEnumerable<_MacroSetting> MacroSettings;
                    using (var connection = new SqlConnection(Program.Connectionstring))
                    {
                        await connection.OpenAsync();

                        // İlk sorgu: _ActiveTitleColors tablosu
                        var titles = await connection.QueryAsync<int>($"SELECT TitleID FROM _CharacterTitleManager WHERE CharID = {nCharDBID}");
                        foreach (var item in titles)
                        {
                            if (!session.SessionData.CharTitles.Contains(item))
                            {
                                session.SessionData.CharTitles.Add(item);
                            }
                        }
                      
                        var colors = await connection.QueryAsync<_CharacterTitleManagerColor>($"SELECT * FROM _CharacterTitleManagerColor with (nolock) WHERE CharID = {nCharDBID}");
                        foreach (var item in colors)
                        {
                            if(!session.SessionData.CharacterTitleColors.ContainsKey(item.ID))
                            {
                                session.SessionData.CharacterTitleColors.TryAdd(item.ID, item);
                            }
                        }

                        var icons = await connection.QueryAsync<_CharacterIconManager>($"SELECT * FROM _CharacterIconManager with (nolock) WHERE CharID = {nCharDBID}");
                        foreach (var item in icons)
                        {
                            if (!session.SessionData.CharacterIcons.ContainsKey(item.ID))
                            {
                                session.SessionData.CharacterIcons.TryAdd(item.IconID, item);
                            }
                        }

                        var chest = await connection.QueryAsync<_ItemChest>($"SELECT * FROM _ItemChest with (nolock) WHERE CharID = {nCharDBID}");
                        foreach (var item in chest)
                        {
                            if (!session.SessionData.CharacterChest.ContainsKey(item.ID))
                            {
                                session.SessionData.CharacterChest.TryAdd(item.ID, item);
                            }
                        }

                        var achievement = await connection.QueryAsync<_Achievement>($"SELECT * FROM _Achievement with (nolock) WHERE CharID = {nCharDBID}");
                        foreach (var item in achievement)
                        {
                            if (!session.SessionData.CharacterAchievement.ContainsKey(item.RefAchievementID))
                            {
                                session.SessionData.CharacterAchievement.TryAdd(item.RefAchievementID, item);
                            }
                        }

                        var achievementcon = await connection.QueryAsync<_AchievementCondition>($"SELECT * FROM _AchievementCondition with (nolock) WHERE CharID = {nCharDBID}");
                        foreach (var item in achievementcon)
                        {
                            if (!session.SessionData.CharacterAchievementCondition.ContainsKey(item.RefAchievementConditionID))
                            {
                                session.SessionData.CharacterAchievementCondition.TryAdd(item.RefAchievementConditionID, item);
                            }
                        }

                        var newrev = await connection.QueryAsync<_NewReverseSavedLocations>($"SELECT * FROM _NewReverseSavedLocations with (nolock) WHERE CharID = {nCharDBID}");
                        foreach (var item in newrev)
                        {
                            if (!session.SessionData.CharacterNewReverseSavedLocations.ContainsKey(item.LocationID))
                            {
                                session.SessionData.CharacterNewReverseSavedLocations.TryAdd(item.LocationID, item);
                            }
                        }

                        

                        MacroAutoPotion = await connection.QueryAsync<_MacroAutoPotion>($"SELECT * FROM _MacroAutoPotion with (nolock) WHERE CharID = {nCharDBID}");
                        MacroSettings = await connection.QueryAsync<_MacroSetting>($"SELECT * FROM _MacroSetting with (nolock) WHERE CharID = {nCharDBID}");

                    }


                    if (session.SessionData.CharacterAchievement.Count() > 0)
                    {
                        Packet stAckMsg = new Packet(0x177A);
                        stAckMsg.WriteInt32(session.SessionData.CharacterAchievement.Count());
                        foreach (var stRecord in session.SessionData.CharacterAchievement)
                        {
                            stAckMsg.WriteInt32(stRecord.Value.RefAchievementID);
                            stAckMsg.WriteUInt8(stRecord.Value.State);

                        }
                        await session.SendToClient(stAckMsg);

                        if (session.SessionData.CharacterAchievementCondition.Count() > 0)
                        {
                            Packet stAchConPck = new Packet(0x177B);
                            stAchConPck.WriteInt32(session.SessionData.CharacterAchievementCondition.Count());
                            foreach (var stRecord in session.SessionData.CharacterAchievementCondition)
                            {
                                stAchConPck.WriteInt32(stRecord.Value.RefAchievementConditionID);
                                stAchConPck.WriteInt32(stRecord.Value.AchievementID);
                                stAchConPck.WriteInt64(stRecord.Value.ProgressCount);
                            }
                            await session.SendToClient(stAchConPck);
                        }
                    }

                    if (session.SessionData.CharacterNewReverseSavedLocations.Count() > 0)
                    {
                        Packet stAckMsg = new Packet(0x206C);
                        stAckMsg.WriteUInt8(session.SessionData.CharacterNewReverseSavedLocations.Count());
                        foreach (var stRecord in session.SessionData.CharacterNewReverseSavedLocations)
                        {
                            stAckMsg.WriteUInt8(stRecord.Value.LocationID);
                            stAckMsg.WriteInt32(stRecord.Value.RegionID);
                            stAckMsg.WriteInt32(stRecord.Value.WorldID);
                        }
                        await session.SendToClient(stAckMsg);
                    }

                    if (RankManager.m_SilkRank.ContainsKey(nCharDBID))
                    {
                        Packet packetx = new Packet(0x209C);
                        packetx.WriteInt32(RankManager.m_SilkRank[nCharDBID].SilkHistory);
                        packetx.WriteInt32(RankManager.m_SilkRank[nCharDBID].SilkRank);
                        await session.SendToClient(packetx);
                    }


                    if (RefManager.m_AttendanceReward.Count() > 0)
                    {
                        Packet packetx = new Packet(0x208B);
                        packetx.WriteUInt8(RefManager.m_AttendanceReward.Count());
                        foreach (var line in RefManager.m_AttendanceReward)
                        {
                            packetx.WriteInt32(line.Value.ID);
                            packetx.WriteInt32(line.Value.ItemID);
                            packetx.WriteInt32(line.Value.ItemCount);
                            packetx.WriteInt32(line.Value.DayCount);
                        }
                        await session.SendToClient(packetx);
                    }

                    if (MacroAutoPotion.Count() > 0)
                    {
                        Packet stAckMsg = new Packet(0x204A);
                        stAckMsg.WriteUInt8(MacroAutoPotion.Count());
                        foreach (var data in MacroAutoPotion)
                        {
                            stAckMsg.WriteUInt8(data.Slot);
                            stAckMsg.WriteUInt8(data.Active);
                            stAckMsg.WriteUInt8(data.Value);
                        }
                        await session.SendToClient(stAckMsg);
                    }

                    if (MacroSettings.Count() > 0)
                    {
                        Packet stAckMsg = new Packet(0x204B);
                        foreach (var data in MacroSettings)
                        {
                            stAckMsg.WriteUInt8(data.AutoPotion);
                            stAckMsg.WriteUInt8(data.AutoSkill);
                            stAckMsg.WriteUInt8(data.AutoHunt);
                            stAckMsg.WriteUInt8(data.AutoPickup);
                            stAckMsg.WriteUInt8(data.AutoScroll);
                        }
                        await session.SendToClient(stAckMsg);
                    }
                }
                return new PacketResult(PacketResultType.Block);
            }
            catch (Exception EX)
            {
                Log.Warning(EX.Message.ToString() + "GINTERFACE READY");
                return new PacketResult(PacketResultType.Block);
            }
        }
        
        private async Task<PacketResult> CLIENT_GRANT_NAME_REQUEST(Packet packet, ISession session, object obj)
        {
            try
            {
                string NewGrantName = packet.ReadAscii();
                // Belirli özel karakterleri tanımla
                char[] specialChars = new[] { '!', '@', '#', '$', '%', '^', '&', '*', '(', ')', '-', '=', '+', '[', ']', '{', '}', '\\', '|', ';', ':', '\'', '"', ',', '<', '>', '/', '?', 'ğ', 'ç', 'ş', 'ü', 'ö', 'ı', 'Ğ', 'Ç', 'Ş', 'Ü', 'Ö', 'İ', ' ' };

                // '\0' karakterini temizle
                NewGrantName = NewGrantName.Replace("\0", "");

                // Özel karakter kontrolü
                bool containsSpecialChar = NewGrantName.Any(ch => specialChars.Contains(ch) && ch != '_');

                // '_' hariç diğer özel karakterler, boşluk veya Türkçe harfler varsa
                if (containsSpecialChar)
                {
                    return new PacketResult(PacketResultType.Block);
                }
                Packet LiveTitle = new Packet(0x3500);
                LiveTitle.WriteAscii(Program.GSPacketKey);
                LiveTitle.WriteAscii(NewGrantName);
                await session.SendToServer(LiveTitle);
                return new PacketResult(PacketResultType.Block);
            }
            catch (Exception EX)
            {
                Log.Warning(EX.Message.ToString() + "CLIENT_GRANT_NAME_REQUEST");
                return new PacketResult(PacketResultType.Block);
            }
        }
        private async Task<PacketResult> CLIENT_HWID_REQUEST(Packet packet, ISession session, object obj)
        {
            try
            {
                string Hwid = packet.ReadAscii();
                if (!Hwid.EndsWith("1999"))
                {
                    string noticeMessage = RefManager.GetNoticeMessage("HWID_ERROR");
                    Packet pck = new Packet(0xA340);
                    pck.WriteUnicode(noticeMessage);
                    await session.SendToClient(pck);
                    return new PacketResult(PacketResultType.Block);
                }
                else
                {
                    string noticeMessage = RefManager.GetNoticeMessage("HWID_SUCCES");
                    session.SessionData.Hwid = Hwid;
                    Packet pck = new Packet(0xA340);
                    pck.WriteUnicode(noticeMessage);
                    await session.SendToClient(pck);
                    return new PacketResult(PacketResultType.Block);
                }
                return new PacketResult(PacketResultType.Block);
            }
            catch (Exception EX)
            {
                Log.Warning(EX.Message.ToString() + "CLIENT_HWID_REQUEST");
                return new PacketResult(PacketResultType.Block);
            }
        }
    
    }
}

