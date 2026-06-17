using JTGuard.Database;
using JTGuard.Database.Models;
using JTGuard.Helpers;
using JTGuard.PacketHandlerManager;
using JTGuard.ServerManagers;
using JTGuard.SessionManager;
using Microsoft.Data.SqlClient;
using Serilog;
using SilkroadSecurityAPI;
using System.Data;

namespace JTGuard.Server.AgentPacketHandler
{
    public partial class AlchemyPackets
    {
        private AgentServer AgentServer { get; set; }
        public AlchemyPackets(AgentServer agentServer, IPacketHandler packetHandler)
        {
            AgentServer = agentServer;
            packetHandler.RegisterClientHandler(0x7150, CLIENT_REINFORCE_REQUEST);
            //packetHandler.RegisterClientHandler(0x7157, CLIENT_DISMANTLE_REQUEST);
            //packetHandler.RegisterClientHandler(0x7155, CLIENT_DISJOIN_REQUEST);
            packetHandler.RegisterModuleHandler(0xB150, SERVER_REINFORCE_RESPONSE);

            //packetHandler.RegisterClientHandler(0xb300, CLIENT_NEW_ALCHEMY_REQUEST);
            packetHandler.RegisterModuleHandler(0x5017, SERVER_NEW_ALCHEMY_RESULT);
            packetHandler.RegisterModuleHandler(0x5034, SERVER_ALCHEMY_LINK);

           

        }

        private async Task<PacketResult> CLIENT_REINFORCE_REQUEST(Packet packet, ISession session, object obj) 
        {
            try
            {
                byte eBaseAction = packet.ReadUInt8();

                if (eBaseAction == 2)
                {
                    byte eSubAction = packet.ReadUInt8();
                    //Particularly for 'normal' elixir, but *could* also be for adv elixir.
                    if (eSubAction == 3)
                    {
                        //adv has 1 more byte here (0x02)
                        byte btElixirSlot = packet.ReadUInt8();
                        byte btItemSlot = packet.ReadUInt8();

                        SItemInfoDbRecord stItemInfoRecord = new SItemInfoDbRecord(); 
                        bool bHasItemInfo = await AgentServer.TryGetItemInfoAsync(stItemInfoRecord, session.SessionData.Charid, btItemSlot);

                        if (bHasItemInfo)
                        {
                            // PLUS_LIMIT check
                            if (_serverSettings.WE_PLUS_LIMIT > 0 || _serverSettings.SH_PLUS_LIMIT > 0 || _serverSettings.AR_PLUS_LIMIT > 0 || _serverSettings.AC_PLUS_LIMIT > 0 || _serverSettings.DEVLI_LIMIT > 0)
                            {
                                var info = await DatabaseCommands.ReturnType3AndOptlevel2(session.SessionData.Charid, btItemSlot);
                                
                                if (info.TypeID3 == 14) // Devil
                                {
                                    if (_serverSettings.DEVLI_LIMIT > 0 && info.Plus >= _serverSettings.DEVLI_LIMIT)
                                    {
                                        Packet stMsg = new Packet(0x168A);
                                        stMsg.WriteUInt8(NoticeType.WARNING);
                                        stMsg.WriteUnicode("B¹n ®· ®¹t giíi h¹n max céng cña Nasun.!");
                                        await session.SendToClient(stMsg);
                                        return new PacketResult(PacketResultType.Block);
                                    }
                                }
                                else if (info.TypeID3 == 6) // Weapon
                                {
                                    if (_serverSettings.WE_PLUS_LIMIT > 0 && info.Plus >= _serverSettings.WE_PLUS_LIMIT)
                                    {
                                        Packet stMsg = new Packet(0x168A);
                                        stMsg.WriteUInt8(NoticeType.WARNING);
                                        stMsg.WriteUnicode("B¹n ®· ®¹t giíi h¹n max céng cña Vò KhÝ.!");
                                        await session.SendToClient(stMsg);
                                        return new PacketResult(PacketResultType.Block);
                                    }
                                }
                                else if (info.TypeID3 == 4) // Shield
                                {
                                    if (_serverSettings.SH_PLUS_LIMIT > 0 && info.Plus >= _serverSettings.SH_PLUS_LIMIT)
                                    {
                                        Packet stMsg = new Packet(0x168A);
                                        stMsg.WriteUInt8(NoticeType.WARNING);
                                        stMsg.WriteUnicode("B¹n ®· ®¹t giíi h¹n max céng cña Khiªn.!");
                                        await session.SendToClient(stMsg);
                                        return new PacketResult(PacketResultType.Block);
                                    }
                                }
                                else if (info.TypeID3 == 1 || info.TypeID3 == 2 || info.TypeID3 == 3 || info.TypeID3 == 9 || info.TypeID3 == 10 || info.TypeID3 == 11) // Armor
                                {
                                    if (_serverSettings.AR_PLUS_LIMIT > 0 && info.Plus >= _serverSettings.AR_PLUS_LIMIT)
                                    {
                                        Packet stMsg = new Packet(0x168A);
                                        stMsg.WriteUInt8(NoticeType.WARNING);
                                        stMsg.WriteUnicode("B¹n ®· ®¹t giíi h¹n max céng cña Gi¸p.!");
                                        await session.SendToClient(stMsg);
                                        return new PacketResult(PacketResultType.Block);
                                    }
                                }
                                else if (info.TypeID3 == 5 || info.TypeID3 == 12) // Accessory
                                {
                                    if (_serverSettings.AC_PLUS_LIMIT > 0 && info.Plus >= _serverSettings.AC_PLUS_LIMIT)
                                    {
                                        Packet stMsg = new Packet(0x168A);
                                        stMsg.WriteUInt8(NoticeType.WARNING);
                                        stMsg.WriteUnicode("B¹n ®· ®¹t giíi h¹n max céng cña Trang Søc.!");
                                        await session.SendToClient(stMsg);
                                        return new PacketResult(PacketResultType.Block);
                                    }
                                }
                            }                         
                        }
                    }
                }
            }
            catch (Exception EX)
            {
                Log.Error($"{EX.Message.ToString()}, CLIENT_REINFORCE_REQUEST", ConsoleColor.Red);
            }
            return new PacketResult();
        }
        private async Task<PacketResult> SERVER_REINFORCE_RESPONSE(Packet packet, ISession session, object obj) 
        {
            try
            {
                //1
                byte btResult = packet.ReadUInt8();
                if (btResult != 1)
                    return new PacketResult();

                //2
                byte btResult2 = packet.ReadUInt8();
                if (btResult2 != 2)
                    return new PacketResult();

                //3
                byte btResult3 = packet.ReadUInt8();
                if (btResult3 == 1)
                {
                    //4
                    byte btSlotIndex = packet.ReadUInt8();
                    uint nItemGameID = packet.ReadUInt32();
                    uint nRefItemID = packet.ReadUInt32();
                    byte btNewOptLevel = packet.ReadUInt8();
                    UInt64 qwVariance = packet.ReadUInt64();
                    uint nDurability = packet.ReadUInt32();
                    byte unk3 = packet.ReadUInt8();
                    byte unk4 = packet.ReadUInt8();
                    byte unk5 = packet.ReadUInt8();
                    byte unk6 = packet.ReadUInt8();
                    byte AdvStatus = packet.ReadUInt8();



                    if (AdvStatus == 1)
                    {
                        byte unk7 = packet.ReadUInt8();
                        uint AdvItemID = packet.ReadUInt32();
                        byte AdvPlus = packet.ReadUInt8();


                        if (_serverSettings.AlchemyItemLinkMinLevel != 0 && btNewOptLevel + AdvPlus >= _serverSettings.AlchemyItemLinkMinLevel)
                        {
                            var job = new DelayedJobItem(
                                 500, session, null,
                                 (s, p) =>
                                 {
                                     Packet pck = new Packet(0x3533);
                                     pck.WriteAscii(Program.GSPacketKey);
                                     pck.WriteUInt8(btSlotIndex);
                                     pck.WriteUInt8(AdvPlus);
                                     session.SendToServer(pck);
                                 });

                            RefManager.g_DelayedJobMgr.CreateJob(job);
                        }

                        _ = Task.Run(() =>
                        {
                            try
                            {
                                using (var connection = new SqlConnection(Program.Connectionstring))
                                {
                                    connection.Open(); // OpenAsync() yerine senkron açma daha güvenli

                                    string query = $"EXEC _OnAlchemySuccess_EDIT {session.SessionData.Charid}, '{session.SessionData.Charname}', {nRefItemID}, {btNewOptLevel}, {AdvPlus}, {btSlotIndex}";
                                    using (var command = new SqlCommand(query, connection))
                                    {
                                        command.CommandTimeout = 600;
                                        command.ExecuteNonQuery();
                                    }
                                }
                            }
                            catch (Exception ex)
                            {
                                Log.Error($"OnAlchemySuccessEDIT hata: {ex.Message}");
                            }
                        });
                    }
                    else
                    {


                        if (_serverSettings.AlchemyItemLinkMinLevel != 0 && btNewOptLevel >= _serverSettings.AlchemyItemLinkMinLevel)
                        {
                            var job = new DelayedJobItem(
                                 500, session, null,
                                 (s, p) =>
                                 {
                                     Packet pck = new Packet(0x3533);
                                     pck.WriteAscii(Program.GSPacketKey);
                                     pck.WriteUInt8(btSlotIndex);
                                     pck.WriteUInt8(0);
                                     session.SendToServer(pck);
                                 });

                            RefManager.g_DelayedJobMgr.CreateJob(job);
                        }

                        _ = Task.Run(() =>
                        {
                            try
                            {
                                using (var connection = new SqlConnection(Program.Connectionstring))
                                {
                                    connection.Open(); // OpenAsync() yerine senkron açma daha güvenli

                                    string query = $"EXEC _OnAlchemySuccess_EDIT {session.SessionData.Charid}, '{session.SessionData.Charname}', {nRefItemID}, {btNewOptLevel}, {0}, {btSlotIndex}";
                                    using (var command = new SqlCommand(query, connection))
                                    {
                                        command.CommandTimeout = 600;
                                        command.ExecuteNonQuery();
                                    }
                                }
                            }
                            catch (Exception ex)
                            {
                                Log.Error($"Alchemysuces hata: {ex.Message}");
                            }
                        });

                    }
                }
                else if (btResult3 == 0)
                {
                   
                    if(session.LatestPlusItemID != -1 && session.LatestItemPlus != -1)
                    {
                        if (_serverSettings.FailAlchemyNoticeLevel == session.LatestItemPlus)
                        {
                            Packet itemlink = new Packet(0x2010);
                            itemlink.WriteUnicode(session.SessionData.Charname);
                            itemlink.WriteInt32(session.LatestPlusItemID);
                            await ServerManager.BroadcastPacket(itemlink);
                        }
                    }

                    session.LatestItemPlus = -1;
                    session.LatestPlusItemID = -1;
                }



               
            }
            catch (Exception EX)
            {
                Log.Error($"{EX.Message.ToString()}, CLIENT_REINFORCE_REQUEST", ConsoleColor.Red);
            }
            return new PacketResult();
        }
        private async Task<PacketResult> SERVER_NEW_ALCHEMY_RESULT(Packet packet, ISession session, object obj)
        {
            try
            {
                byte FuseType = packet.ReadUInt8();
                if (FuseType == 0)
                {
                    byte result = packet.ReadUInt8();
                    if (result != 2)
                    {
                        byte ItemSlot = packet.ReadUInt8();
                        byte EnhancerSlot = packet.ReadUInt8();
                        byte ProofSlot = packet.ReadUInt8();
                        byte btNewOptLevel = packet.ReadUInt8();
                        int nRefItemID = packet.ReadInt32();
                        byte AdvPlus = packet.ReadUInt8();

                        if (result == 0)
                        {
                            if (ItemSlot != 0)
                            {
                                if (_serverSettings.AlchemyItemLinkMinLevel != 0 && btNewOptLevel + AdvPlus >= _serverSettings.AlchemyItemLinkMinLevel)
                                {
                                    var job = new DelayedJobItem(
                                        500, session, null,
                                        (s, p) =>
                                        {
                                            Packet pck = new Packet(0x3533);
                                            pck.WriteAscii(Program.GSPacketKey);
                                            pck.WriteUInt8(ItemSlot);
                                            pck.WriteUInt8(AdvPlus);
                                            session.SendToServer(pck);
                                        });

                                    RefManager.g_DelayedJobMgr.CreateJob(job);
                                }
                                _ = Task.Run(() =>
                                {
                                    try
                                    {
                                        using var newConnection = new SqlConnection(Program.Connectionstring);
                                        newConnection.Open();
                                        string query = $"EXEC _OnAlchemySuccess_EDIT {session.SessionData.Charid}, '{session.SessionData.Charname}', {nRefItemID}, {btNewOptLevel}, {AdvPlus}, {ItemSlot}";

                                        var sqlCommand = new SqlCommand(query, newConnection)
                                        {
                                            CommandTimeout = 600 // 600 saniye (10 dakika)
                                        };

                                        sqlCommand.ExecuteNonQuery();
                                    }
                                    catch (Exception ex)
                                    {
                                        // Hata loglama, durumu değiştirme
                                        Log.Warning($"[_OnAlchemySuccess_EDIT Prosedür çalıştırılırken hata: {ex.Message}");
                                    }
                                });
                            }
                        }
                    }
                }
                else if (FuseType == 1)
                {
                    byte result = packet.ReadUInt8();
                    if (result == 0)
                    {
                        byte ItemSlot = packet.ReadUInt8();
                        byte EnhancerSlot = packet.ReadUInt8();
                        byte btNewOptLevel = packet.ReadUInt8();
                        int nRefItemID = packet.ReadInt32();
                        byte AdvPlus = packet.ReadUInt8();

                        if (ItemSlot != 0)
                        {
                            if (_serverSettings.AlchemyItemLinkMinLevel != 0 && btNewOptLevel + AdvPlus >= _serverSettings.AlchemyItemLinkMinLevel)
                            {
                                var job = new DelayedJobItem(
                                    500, session, null,
                                    (s, p) =>
                                    {
                                        Packet pck = new Packet(0x3533);
                                        pck.WriteAscii(Program.GSPacketKey);
                                        pck.WriteUInt8(ItemSlot);
                                        pck.WriteUInt8(AdvPlus);
                                        session.SendToServer(pck);
                                    });

                                RefManager.g_DelayedJobMgr.CreateJob(job);
                            }

                            _ = Task.Run(() =>
                            {
                                try
                                {
                                    using var newConnection = new SqlConnection(Program.Connectionstring);
                                    newConnection.Open();
                                    string query = $"EXEC _OnAlchemySuccess_EDIT {session.SessionData.Charid}, '{session.SessionData.Charname}', {nRefItemID}, {btNewOptLevel}, {AdvPlus}, {ItemSlot}";
                                    var sqlCommand = new SqlCommand(query, newConnection)
                                    {
                                        CommandTimeout = 600 // 600 saniye (10 dakika)
                                    };

                                    sqlCommand.ExecuteNonQuery();
                                }
                                catch (Exception ex)
                                {
                                    // Hata loglama, durumu değiştirme
                                    Log.Warning($"[_OnAlchemySuccess_EDIT Prosedür çalıştırılırken hata: {ex.Message}");
                                }
                            });
                        }
                    }
                }
            }
            catch (Exception EX)
            {
                Log.Error($"{EX.Message}, SERVER_NEW_ALCHEMY_RESULT", ConsoleColor.Red);
                return new PacketResult(packet, PacketResultType.Nothing);
            }
            return new PacketResult(packet, PacketResultType.Nothing);
        }
        private async Task<PacketResult> SERVER_ALCHEMY_LINK(Packet packet, ISession session, object obj)
        {
            try
            {
                int Len = packet.ReadInt32();
                List<byte> Bytes = new();
                for (int i = 0; i < Len; i++)
                {
                    byte p = packet.ReadUInt8();
                    Bytes.Add(p);
                }

                int ItemID = packet.ReadInt32();
                byte ItemPlus = packet.ReadUInt8();
                byte AdvLevel = packet.ReadUInt8();


                Packet itemlink = new Packet(0x209F);
                itemlink.WriteUnicode(session.SessionData.Charname);
                itemlink.WriteInt32(ItemID);
                itemlink.WriteUInt8(ItemPlus);
                itemlink.WriteUInt8(AdvLevel);
                itemlink.WriteInt32(Len);
                foreach (var data in Bytes)
                {
                    itemlink.WriteUInt8(data);
                }



                itemlink.WriteInt32(ItemID);
                await ServerManager.BroadcastPacket(itemlink);
            }
            catch (Exception EX)
            {
                Log.Error($"{EX.Message.ToString()}, SERVER_ALCHEMY_LINK", ConsoleColor.Red);
                return new PacketResult(packet, PacketResultType.Block);
            }
            return new PacketResult(packet, PacketResultType.Block);
        }
    }
}
