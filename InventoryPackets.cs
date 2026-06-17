using System;
using System.Collections.Generic;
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
    public partial class InventoryPackets
    {
        public InventoryPackets(AgentServer agentServer, IPacketHandler packetHandler) 
        {
            packetHandler.RegisterClientHandler(0x704C, AGENT_INVENTORY_ITEM_USE);
            packetHandler.RegisterClientHandler(0x210A, CUSTOM_ITEM_USAGE);
        }
        private async Task<PacketResult> CUSTOM_ITEM_USAGE(Packet packet, ISession session, object obj)
        {
            try
            {
                int itemId = packet.ReadInt32();
                int itemSlotId = packet.ReadInt32();
                ushort itemTypeId = packet.ReadUInt16();

                if (itemTypeId == 0xC6ED)
                {
                    if (itemSlotId >= 13 && itemSlotId <= 109)
                    {
                        Packet pck = new Packet(0x3530, false, false);
                        pck.WriteAscii(Program.GSPacketKey);
                        pck.WriteInt32(itemId);
                        pck.WriteInt32(itemSlotId);
                        pck.WriteUInt16(itemTypeId);
                        await session.SendToServer(pck);
                    }
                }
                else if (itemTypeId == 0xCEED)
                { // is item locker
                    int targetitemslot = packet.ReadInt32();
                    string Code = packet.ReadUnicode();
                    if (itemSlotId >= 13 && itemSlotId <= 109)
                    {
                        int gecensaniye = Convert.ToInt32(DateTime.Now.Subtract(session.SessionData.LAST_LOCK_MAIL_TIME).TotalSeconds);
                        if (gecensaniye < 180)
                        {
                            if (int.TryParse(Code, out int Codeint))
                            {
                                if (Codeint == session.SessionData.LockCode)
                                {
                                    Packet pck = new Packet(0x3531, false, false);
                                    pck.WriteAscii(Program.GSPacketKey);
                                    pck.WriteInt32(itemId);
                                    pck.WriteInt32(itemSlotId);
                                    pck.WriteUInt16(itemTypeId);
                                    pck.WriteInt32(targetitemslot);
                                    await session.SendToServer(pck);
                                    session.SessionData.LAST_LOCK_MAIL_TIME = new DateTime(2020, 12, 31);
                                    session.SessionData.LockCode = 0;
                                }
                                else
                                {
                                    string noticeMessage = RefManager.GetNoticeMessage("MSG_LOCK_CODE_WRONG");
                                    Packet stMsg = new Packet(0x168A);
                                    stMsg.WriteUInt8(NoticeType.WARNING);
                                    stMsg.WriteUnicode(noticeMessage);
                                    await session.SendToClient(stMsg);


                                    Packet stMsgx = new Packet(0x5015);
                                    stMsgx.WriteUInt8(4);
                                    await session.SendToClient(stMsgx);
                                    return new PacketResult(PacketResultType.Block);
                                }
                            }
                        }
                        else
                        {
                            string noticeMessage = RefManager.GetNoticeMessage("MSG_LOCK_CODE_EXPIRED");
                            Packet stMsg = new Packet(0x168A);
                            stMsg.WriteUInt8(NoticeType.WARNING);
                            stMsg.WriteUnicode(noticeMessage);
                            await session.SendToClient(stMsg);
                            return new PacketResult(PacketResultType.Block);
                        }
                    }
                }
                else if (itemTypeId == 0xD6ED)
                { // is item unlocker
                    int targetitemslot = packet.ReadInt32();

                    string Code = packet.ReadUnicode();
                    if (itemSlotId >= 13 && itemSlotId <= 109)
                    {
                        int gecensaniye = Convert.ToInt32(DateTime.Now.Subtract(session.SessionData.LAST_UNLOCK_MAIL_TIME).TotalSeconds);
                        if (gecensaniye < 180)
                        {
                            if (int.TryParse(Code, out int Codeint))
                            {
                                if (Codeint == session.SessionData.UnLockCode)
                                {
                                    Packet pck = new Packet(0x3532, false, false);
                                    pck.WriteAscii(Program.GSPacketKey);
                                    pck.WriteInt32(itemId);
                                    pck.WriteInt32(itemSlotId);
                                    pck.WriteUInt16(itemTypeId);
                                    pck.WriteInt32(targetitemslot);
                                    await session.SendToServer(pck);
                                    session.SessionData.LAST_UNLOCK_MAIL_TIME = new DateTime(2020, 12, 31);
                                    session.SessionData.UnLockCode = 0;
                                }
                                else
                                {
                                    string noticeMessage = RefManager.GetNoticeMessage("MSG_UNLOCK_CODE_WRONG");
                                    Packet stMsg = new Packet(0x168A);
                                    stMsg.WriteUInt8(NoticeType.WARNING);
                                    stMsg.WriteUnicode(noticeMessage);
                                    await session.SendToClient(stMsg);


                                    Packet stMsgx = new Packet(0x5015);
                                    stMsgx.WriteUInt8(4);
                                    await session.SendToClient(stMsgx);
                                    return new PacketResult(PacketResultType.Block);
                                }
                            }
                        }
                        else
                        {
                            string noticeMessage = RefManager.GetNoticeMessage("MSG_UNLOCK_CODE_EXPIRED");
                            Packet stMsg = new Packet(0x168A);
                            stMsg.WriteUInt8(NoticeType.WARNING);
                            stMsg.WriteUnicode(noticeMessage);
                            await session.SendToClient(stMsg);
                            return new PacketResult(PacketResultType.Block);
                        }
                    }
                }
            }
            catch (Exception EX)
            {
                Log.Warning(EX.Message.ToString() + "UPDATE_MACRO_SETTING");
            }
            return new PacketResult(PacketResultType.Block);
        }
        private async Task<PacketResult> AGENT_INVENTORY_ITEM_USE(Packet packet, ISession session, object obj)
        {
            try
            {
                byte num = packet.ReadUInt8();
                uint value = packet.ReadUInt16();
                STypeID stTypeID = new STypeID((ushort)value);

                if (stTypeID.IsCOS)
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

                //Log.Warning(value.ToString());
                switch (value)
                {
                    #region itemmm
                    case 0xEED:
                    case 0xEEC:
                        {
                            //if (Dellay(session, session.SessionData.LAST_BOX_TIME, 2, "You're must be wait [{time}] for reuse scroll."))
                            //    return new PacketResult(packet, PacketResultType.Block);
                            //session.SessionData.LAST_BOX_TIME = DateTime.Now;
                        }

                        break;
                    #endregion
                    #region BERSECK_POTION
                    case 0x40EC:
                        {
                            #region Disable berserk pot in fortress
                            //if (MainForm.ANTI_FORTRESS_ZERK_POTION)
                            //{
                            //    if (this.isFortress)
                            //    {
                            //     this.SendNotice(MainForm.FORTRESS_ZERK_POTION_NOTICE);
                            //     continue;
                            //    }
                            //}
                            #endregion

                            #region Disable berserk pot in job
                            //if (MainForm.ANTI_JOB_ZERK_POTION)
                            //{
                            //    if (this.isCharJob)
                            //    {
                            //     this.SendNotice(MainForm.JOB_ZERK_POTION_NOTICE);
                            //     continue;
                            //    }
                            //}
                            #endregion
                        }
                        break;
                    #endregion

                    #region FIX BUG TRADE PET2
                    case 0x08CD:
                    case 4300:
                        {
                            //if (HideNameRegions.ContainsKey(session.SessionData.LatestRegionId))
                            //{
                            //    SendMessageViaText(session, 3, $"LEXA_BLOCK_PET_SPAWN_NOTICE");
                            //    return new PacketResult(packet, PacketResultType.Block);
                            //}
                            //if (session.SessionData.WorldID > 1 && session.SessionData.WorldID < 10)
                            //{
                            //    SendMessageViaText(session, 3, $"LEXA_BLOCK_PET_SPAWN_NOTICE_FORTRESS");
                            //    return new PacketResult(packet, PacketResultType.Block);
                            //}
                            //if (___EventConfig[1].WorldID == session.SessionData.WorldID)
                            //{
                            //    SendMessageViaText(session, 3, $"LEXA_BLOCK_PET_SPAWN_NOTICE");
                            //    return new PacketResult(packet, PacketResultType.Block);
                            //}
                            //if (___EventConfig[2].WorldID == session.SessionData.WorldID)
                            //{
                            //    SendMessageViaText(session, 3, $"LEXA_BLOCK_PET_SPAWN_NOTICE");
                            //    return new PacketResult(packet, PacketResultType.Block);
                            //}
                            //if (___EventConfig[3].WorldID == session.SessionData.WorldID)
                            //{
                            //    SendMessageViaText(session, 3, $"LEXA_BLOCK_PET_SPAWN_NOTICE");
                            //    return new PacketResult(packet, PacketResultType.Block);
                            //}
                            //if (___EventConfig[4].WorldID == session.SessionData.WorldID)
                            //{
                            //    SendMessageViaText(session, 3, $"LEXA_BLOCK_PET_SPAWN_NOTICE");
                            //    return new PacketResult(packet, PacketResultType.Block);
                            //}
                            //foreach(var line in HideNameRegions)
                            //{
                            //    if(line.Value.RegionID == session.SessionData.LatestRegionId)
                            //    return new PacketResult(packet, PacketResultType.Block);
                            //}
                        }
                        break;
                    #endregion

                    #region REVERSE SCROLL
                    case 0x19ED:
                    case 0x19EC:
                        {


                            uint num2 = packet.ReadUInt8();

                            //if (___EventConfig[1].WorldID == session.SessionData.WorldID)
                            //{
                            //    SendMessageViaText(session, 3, $"LEXA_EVENT_REVERSE_BLOCK2_NOTICE");
                            //    return new PacketResult(packet, PacketResultType.Block);
                            //}
                            //if (___EventConfig[2].WorldID == session.SessionData.WorldID)
                            //{
                            //    SendMessageViaText(session, 3, $"LEXA_EVENT_REVERSE_BLOCK2_NOTICE");
                            //    return new PacketResult(packet, PacketResultType.Block);
                            //}
                            //if (___EventConfig[3].WorldID == session.SessionData.WorldID)
                            //{
                            //    SendMessageViaText(session, 3, $"LEXA_EVENT_REVERSE_BLOCK2_NOTICE");
                            //    return new PacketResult(packet, PacketResultType.Block);
                            //}
                            //if (___EventConfig[4].WorldID == session.SessionData.WorldID)
                            //{
                            //    SendMessageViaText(session, 3, $"LEXA_EVENT_REVERSE_BLOCK2_NOTICE");
                            //    return new PacketResult(packet, PacketResultType.Block);
                            //}


                            #region REVERSE DISABLE IN JOBBING
                            if (_serverSettings.DisableReverseInJob)
                            {
                                if (session.SessionData.JobType != 4)
                                {
                                    string noticeMessage = RefManager.GetNoticeMessage("MSG_REVERSE_DISABLED_JOB_MODE");
                                    Packet stMsg = new Packet(0x168A);
                                    stMsg.WriteUInt8(NoticeType.WARNING);
                                    stMsg.WriteUnicode(noticeMessage);
                                    await session.SendToClient(stMsg);
                                    return new PacketResult(PacketResultType.Block);
                                }
                            }
                            #endregion

                            #region REVERSE DELAY


                            int gecensaniye = Convert.ToInt32(DateTime.Now.Subtract(session.SessionData.LAST_REVERSE_TIME).TotalSeconds);
                            if (gecensaniye < _serverSettings.ReverseDelay)
                            {
                                int kalanSaniye = _serverSettings.ReverseDelay - gecensaniye;
                                string noticeMessage = string.Format(RefManager.GetNoticeMessage("MSG_REVERSE_DELAY"), kalanSaniye);
                                Packet stMsg = new Packet(0x168A);
                                stMsg.WriteUInt8(NoticeType.WARNING);
                                stMsg.WriteUnicode(noticeMessage);
                                await session.SendToClient(stMsg);
                                return new PacketResult(PacketResultType.Block);
                            }
                            session.SessionData.LAST_REVERSE_TIME = DateTime.Now;
                            #endregion


                            if (num2 == 2)
                            {
                                //int deadworldID = QuerySide.prod_int($"SELECT TelWorldID FROM {Serverinfo.ShardDB}.dbo._Char with (nolock) where CharID = {session.SessionData.Charid}", ConnectionstringShardDatabase).Result;
                                //foreach (var line in ___EventConfig)
                                //{
                                //    if (line.Value.WorldID == deadworldID)
                                //    {
                                //        SendMessageViaText(session, 1, $"LEXA_EVENT_REVERSE_BLOCK_NOTICE");
                                //        return new PacketResult(packet, PacketResultType.Block);
                                //    }
                                //}
                            }
                            else if (num2 == 3)
                            {
                                //// int deaddregion = await sqlCon.Get_DeadRegionID_by_CharIDD(CharID);
                                //int deadworldID = QuerySide.prod_int($"SELECT DiedWorldID FROM {Serverinfo.ShardDB}.dbo._Char with (nolock) where CharID = {session.SessionData.Charid}", ConnectionstringShardDatabase).Result;
                                //foreach (var line in ___EventConfig)
                                //{
                                //    if (line.Value.WorldID == deadworldID)
                                //    {
                                //        SendMessageViaText(session, 1, $"LEXA_EVENT_REVERSE_BLOCK_NOTICE");
                                //        return new PacketResult(packet, PacketResultType.Block);
                                //    }
                                //}
                            }
                        }
                        break;
                    #endregion

                    #region TELEPORT TO TOWN SCROLL
                    case 0x09ED:
                    case 0x09EC:
                        {
                            //session.SessionData.CharacterInReturn = true;
                        }
                        break;
                    #endregion

                    #region GLOBAL SCROLL
                    case 0x29ED:
                    case 0x29EC:
                        {
                            //string message = packet.ReadAscii();

                            #region GLOBAL DELAY
                            try
                            {
                                if (RefManager.m_RefEventMapSettings.ContainsKey(session.SessionData.LatestRegion))
                                {
                                    if (RefManager.m_RefEventMapSettings[session.SessionData.LatestRegion].DisableChat)
                                    {
                                        string noticeMessage = RefManager.GetNoticeMessage("MSG_EVENT_ARENA_CHAT_DISABLED");
                                        Packet stMsg = new Packet(0x168A);
                                        stMsg.WriteUInt8(NoticeType.WARNING);
                                        stMsg.WriteUnicode(noticeMessage);
                                        await session.SendToClient(stMsg);
                                        return new PacketResult(PacketResultType.Block);
                                    }
                                }
                                int gecensaniye = Convert.ToInt32(DateTime.Now.Subtract(session.SessionData.LAST_GLOBAL_TIME).TotalSeconds);
                                if (gecensaniye < _serverSettings.GlobalDelay)
                                {
                                    int kalanSaniye = _serverSettings.GlobalDelay - gecensaniye;
                                    string noticeMessage = string.Format(RefManager.GetNoticeMessage("MSG_GLOBAL_CHAT_DELAY"), kalanSaniye);
                                    Packet stMsg = new Packet(0x168A);
                                    stMsg.WriteUInt8(NoticeType.WARNING);
                                    stMsg.WriteUnicode(noticeMessage);
                                    await session.SendToClient(stMsg);
                                    return new PacketResult(PacketResultType.Block);
                                }

                                if (session.SessionData.CurLevel < _serverSettings.GlobalLevel)
                                {
                                    string noticeMessage = string.Format(RefManager.GetNoticeMessage("MSG_GLOBAL_CHAT_LEVEL"), _serverSettings.GlobalLevel);
                                    Packet stMsg = new Packet(0x168A);
                                    stMsg.WriteUInt8(NoticeType.WARNING);
                                    stMsg.WriteUnicode(noticeMessage);
                                    await session.SendToClient(stMsg);
                                    return new PacketResult(PacketResultType.Block);
                                }
                                session.SessionData.LAST_GLOBAL_TIME = DateTime.Now; // aga şu alta  bi cont ekleyip denesem :D içidme kalacak :D
                            }
                            catch { }
                            #endregion
                        }
                        break;
                    #endregion

                    #region RESCURRENT SCROLL
                    case 0x36ED:
                    case 0x36EC:
                        {
                            //if (___EventConfig[1].WorldID == session.SessionData.WorldID)
                            //{
                            //    SendMessageViaText(session, 3, $"UIIT_MSG_FORT_NOT_USE_ITEM");
                            //    return new PacketResult(packet, PacketResultType.Block);
                            //}
                            //if (___EventConfig[2].WorldID == session.SessionData.WorldID)
                            //{
                            //    SendMessageViaText(session, 3, $"UIIT_MSG_FORT_NOT_USE_ITEM");
                            //    return new PacketResult(packet, PacketResultType.Block);
                            //}
                            //if (___EventConfig[3].WorldID == session.SessionData.WorldID)
                            //{
                            //    SendMessageViaText(session, 3, $"UIIT_MSG_FORT_NOT_USE_ITEM");
                            //    return new PacketResult(packet, PacketResultType.Block);
                            //}
                            //if (___EventConfig[4].WorldID == session.SessionData.WorldID)
                            //{
                            //    SendMessageViaText(session, 3, $"UIIT_MSG_FORT_NOT_USE_ITEM");
                            //    return new PacketResult(packet, PacketResultType.Block);
                            //}
                        }
                        break;
                    #endregion

                    #region BUG TT
                    case 0x11ED:
                    case 0x11EC:
                        {
                            try
                            {
                                int gecensaniye = Convert.ToInt32(DateTime.Now.Subtract(session.SessionData.LAST_SPAWN_TIME).TotalSeconds);
                                if (gecensaniye < _serverSettings.TradePetSpawnDelay)
                                {
                                    int kalanSaniye = _serverSettings.TradePetSpawnDelay - gecensaniye;
                                    string noticeMessage = string.Format(RefManager.GetNoticeMessage("MSG_TRADE_PET_DELAY"), kalanSaniye);
                                    Packet stMsg = new Packet(0x168A);
                                    stMsg.WriteUInt8(NoticeType.WARNING);
                                    stMsg.WriteUnicode(noticeMessage);
                                    await session.SendToClient(stMsg);
                                    return new PacketResult(PacketResultType.Block);
                                }
                                session.SessionData.LAST_SPAWN_TIME = DateTime.Now;
                            }
                            catch { }
                        }
                        break;
                    #endregion
                    case 0x5EED:
                    case 0x5EEC:
                        {

                            byte slot = packet.ReadUInt8();
                            //if (slot >= 13 && slot <= 109)
                            //{
                            //    Packet pck = new Packet(0x3517);
                            //    pck.WriteUInt8(num);
                            //    pck.WriteUInt8(slot);
                            //    await session.SendToServer(pck);
                            //}
                            int gecensaniye = Convert.ToInt32(DateTime.Now.Subtract(session.SessionData.LAST_LIVE_ITEM_DELAY).TotalSeconds);
                            if (gecensaniye < _serverSettings.LiveItemDelay)
                            {
                                int kalanSaniye = _serverSettings.LiveItemDelay - gecensaniye;
                                string noticeMessage = string.Format(RefManager.GetNoticeMessage("MSG_LIVE_ITEM_DELAY"), kalanSaniye);
                                Packet stMsg = new Packet(0x168A);
                                stMsg.WriteUInt8(NoticeType.WARNING);
                                stMsg.WriteUnicode(noticeMessage);
                                await session.SendToClient(stMsg);
                                return new PacketResult(PacketResultType.Block);
                            }
                            session.SessionData.LAST_LIVE_ITEM_DELAY = DateTime.Now;

                            using (var connection = new SqlConnection(Program.Connectionstring)) // KONTROL
                            {
                                await connection.OpenAsync();
                                string query = $"EXEC _OnSelectableScroll_Used_EDIT '{session.SessionData.Charname}', {session.SessionData.Charid}, {num}, {slot}";

                                using (var command = new SqlCommand(query, connection))
                                {
                                    await command.ExecuteNonQueryAsync();
                                }
                            }

                            //return new PacketResult(packet, PacketResultType.Block);
                        }
                        break;

                }

            }
            catch (Exception EX)
            {
                Log.Warning(EX.Message.ToString() + "AGENT_INVENTORY_ITEM_USE");
            }
            return new PacketResult(packet, PacketResultType.Nothing);
        }
    }
}
