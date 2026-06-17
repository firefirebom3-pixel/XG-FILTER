using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using JTGuard.Database.Models;
using JTGuard.Helpers;
using JTGuard.PacketHandlerManager;
using JTGuard.ServerManagers;
using JTGuard.SessionManager;
using Serilog;
using SilkroadSecurityAPI;

namespace JTGuard.Server.AgentPacketHandler
{
    public partial class ChatPackets
    {
        public ChatPackets(AgentServer agentServer, IPacketHandler packetHandler) 
        {
            packetHandler.RegisterClientHandler(0x7025, HandleChatReq);
            packetHandler.RegisterClientHandler(0x705C, GLOBAL_ITEM_LINK_CLIENT);
            packetHandler.RegisterModuleHandler(0x5033, GLOBAL_ITEM_LINK);
        }
        private async Task<PacketResult> HandleChatReq(Packet packet, ISession session, object obj)
        {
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
            }
            catch { }

            return new PacketResult();
        }
        private async Task<PacketResult> GLOBAL_ITEM_LINK_CLIENT(Packet packet, ISession session, object obj)
        {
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
                else if (RefManager.m_RefEventMapSettings.ContainsKey(session.SessionData.WorldID))
                {
                    if (RefManager.m_RefEventMapSettings[session.SessionData.WorldID].DisableChat)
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
                session.SessionData.LAST_GLOBAL_TIME = DateTime.Now;
            }
            catch (Exception EX)
            {
                Log.Warning(EX.Message.ToString() + "GLOBAL_ITEM_LINK_CLIENT");
            }
            return new PacketResult(PacketResultType.Nothing);
        }
        private async Task<PacketResult> GLOBAL_ITEM_LINK(Packet packet, ISession session, object obj) // UNK
        {
            try
            {
                byte GlobalType = packet.ReadUInt8();
                byte GlobalSlot = packet.ReadUInt8();
                ushort GlobalItemType = packet.ReadUInt16();
                int GlobalItemID = packet.ReadInt32();
                string Message = packet.ReadUnicode();
                string RGBColor = "";
                if (RefManager.RefGlobalColor.ContainsKey(GlobalItemID))
                {
                    RGBColor = RefManager.RefGlobalColor[GlobalItemID];
                }
                else
                {
                    RGBColor = "#FFFF00";
                }
                int argbInputColor = Int32.Parse(RGBColor.Replace("#", ""), NumberStyles.HexNumber);

                Packet reverse = new Packet(0x704C, true, false);
                reverse.WriteUInt8(GlobalSlot);
                reverse.WriteUInt16(GlobalItemType);
                reverse.WriteAscii(Message);
                await session.SendToServer(reverse);

                if (GlobalType == 0)
                {
                    Packet itemlink = new Packet(0x179B);
                    itemlink.WriteUInt8(GlobalType);
                    itemlink.WriteAscii(session.SessionData.Charname + ":" + Message);// Message
                    itemlink.WriteInt32(argbInputColor);
                    await ServerManager.BroadcastPacket(itemlink);
                }
                else if (GlobalType == 1)
                {
                    int Len = packet.ReadInt32();
                    List<byte> Bytes = new();
                    for (int i = 0; i < Len; i++)
                    {
                        byte p = packet.ReadUInt8();
                        Bytes.Add(p);
                    }

                    int ItemID = packet.ReadInt32();

                    Packet itemlink = new Packet(0x179B);
                    itemlink.WriteUInt8(GlobalType);
                    itemlink.WriteAscii(session.SessionData.Charname + ":" + Message);// Message
                    itemlink.WriteInt32(argbInputColor);

                    itemlink.WriteInt32(Len);
                    foreach (var data in Bytes)
                    {
                        itemlink.WriteUInt8(data);
                    }



                    itemlink.WriteInt32(ItemID);
                    await ServerManager.BroadcastPacket(itemlink);
                }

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
