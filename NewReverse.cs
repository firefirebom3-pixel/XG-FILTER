using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using JTGuard.Database.Models;
using JTGuard.Helpers;
using JTGuard.PacketHandlerManager;
using JTGuard.ServerManagers;
using JTGuard.SessionManager;
using Microsoft.Data.SqlClient;
using Serilog;
using SilkroadSecurityAPI;

namespace JTGuard.Server.AgentPacketHandler
{
    public partial class NewReverse
    {
        public NewReverse(AgentServer agentServer, IPacketHandler packetHandler) 
        {
            packetHandler.RegisterClientHandler(0x201F, NEW_REVERSE_TELEPORT_PT_MEMBER);
            packetHandler.RegisterClientHandler(0x181C, NEW_REVERSE_TELEPORT_SAVE_LOCATION);
            packetHandler.RegisterClientHandler(0x200C, NEW_REVERSE_SAVE_LOCATION);
            packetHandler.RegisterClientHandler(0x200D, NEW_REVERSE_REMOVE_LOCATION);
        }
        private async Task<PacketResult> NEW_REVERSE_TELEPORT_PT_MEMBER(Packet packet, ISession session, object obj)
        {
            try
            {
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
                if (session.SessionData.WorldID == 99)
                {
                    await ServerManager.sendNotice(session, NoticeType.WARNING, "Unable to use that item at this area.");
                    return new PacketResult(PacketResultType.Block);
                }

                // RESTART_DELAY süresini kontrol et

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

                int reverse_Slot = packet.ReadInt32();
                short Region = packet.ReadInt16();
                int Current_x = packet.ReadInt32();
                int Current_y = packet.ReadInt32();
                int Current_z = packet.ReadInt32();
                string Charname = packet.ReadAscii();

                var pSession = ServerManager.AgentSessions?.FirstOrDefault(x => x.SessionData.Charname == Charname);
                if (pSession == null)
                    return new PacketResult(PacketResultType.Block);


                if (pSession.SessionData.WorldID != 1)
                    return new PacketResult(PacketResultType.Block);

                Packet packetx = new Packet(0x3504);
                packetx.WriteAscii(Program.GSPacketKey);
                packetx.WriteInt32(reverse_Slot);
                packetx.WriteUInt8(1);
                packetx.WriteUInt16(Region);
                packetx.WriteFloat(Current_x);
                packetx.WriteFloat(Current_y);
                packetx.WriteFloat(Current_z);
                await session.SendToServer(packetx);
                session.SessionData.LAST_REVERSE_TIME = DateTime.Now;
            }
            catch (Exception EX)
            {
                Log.Warning(EX.Message.ToString() + "NEW_REVERSE_TELEPORT_PT_MEMBER");
            }
            return new PacketResult(PacketResultType.Block);
        }
        private async Task<PacketResult> NEW_REVERSE_TELEPORT_SAVE_LOCATION(Packet packet, ISession session, object obj)
        {
            try
            {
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
                // RESTART_DELAY süresini kontrol et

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

                byte telslot = packet.ReadUInt8();
                byte reverse_Slot = packet.ReadUInt8();

                // Eğer gecikme dolmuşsa, LAST_RESTART_TIME güncellenir
                if (session.SessionData.CharacterNewReverseSavedLocations.ContainsKey(telslot))
                {
                    Packet packetx = new Packet(0x3504);
                    packetx.WriteAscii(Program.GSPacketKey);
                    packetx.WriteInt32(reverse_Slot);
                    packetx.WriteUInt8(session.SessionData.CharacterNewReverseSavedLocations[telslot].WorldID);
                    packetx.WriteUInt16(session.SessionData.CharacterNewReverseSavedLocations[telslot].RegionID);
                    packetx.WriteFloat(session.SessionData.CharacterNewReverseSavedLocations[telslot].PosX);
                    packetx.WriteFloat(session.SessionData.CharacterNewReverseSavedLocations[telslot].PosY);
                    packetx.WriteFloat(session.SessionData.CharacterNewReverseSavedLocations[telslot].PosZ);
                    await session.SendToServer(packetx);

                    session.SessionData.LAST_REVERSE_TIME = DateTime.Now;
                    return new PacketResult(PacketResultType.Block);
                }

            }
            catch (Exception EX)
            {
                Log.Warning(EX.Message.ToString() + "NEW_REVERSE_TELEPORT_SAVE_LOCATION");
            }
            return new PacketResult(PacketResultType.Block);
        }
        private async Task<PacketResult> NEW_REVERSE_REMOVE_LOCATION(Packet packet, ISession session, PacketData data)
        {
            try
            {
                byte locationID = packet.ReadUInt8();

                if (session.SessionData.CharacterNewReverseSavedLocations.ContainsKey(locationID))
                {
                    session.SessionData.CharacterNewReverseSavedLocations.Remove(locationID);
                    _ = Task.Run(() =>
                    {
                        try
                        {
                            using (var connection = new SqlConnection(Program.Connectionstring))
                            {
                                connection.Open(); // OpenAsync() yerine senkron açma daha güvenli

                                string query = $"DELETE FROM _NewReverseSavedLocations WHERE CharID = {session.SessionData.Charid} AND LocationID = {locationID}";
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
                Log.Warning(ex.Message.ToString() + "NEW_REVERSE_REMOVE_LOCATION");
            }

            return new PacketResult(packet, PacketResultType.Block);
        }
        private async Task<PacketResult> NEW_REVERSE_SAVE_LOCATION(Packet packet, ISession session, object obj)
        {
            try
            {
                byte locationID = packet.ReadUInt8();
                ushort Region = packet.ReadUInt16();
                int Current_x = packet.ReadInt32();
                int Current_y = packet.ReadInt32();
                int Current_z = packet.ReadInt32();
                int WorldID = packet.ReadInt32();
                if (WorldID == 1)
                {
                    if (session.SessionData.CharacterNewReverseSavedLocations.ContainsKey(locationID))
                    {
                        return new PacketResult(PacketResultType.Block);
                    }
                    else
                    {
                        var str = new _NewReverseSavedLocations();

                        str.CharID = session.SessionData.Charid;
                        str.LocationID = locationID;
                        str.RegionID = Region;
                        str.PosX = Current_x;
                        str.PosY = Current_y;
                        str.PosZ = Current_z;
                        str.WorldID = WorldID;

                        _ = Task.Run(() =>
                        {
                            try
                            {
                                using (var connection = new SqlConnection(Program.Connectionstring))
                                {
                                    connection.Open(); // OpenAsync() yerine senkron açma daha güvenli

                                    string query = $"INSERT INTO _NewReverseSavedLocations (CharID, LocationID, RegionID, PosX, PosY, PosZ, WorldID) VALUES " +
                                $"({session.SessionData.Charid}, {locationID},{Region},{Current_x},{Current_y},{Current_z}, {WorldID})";
                                    using (var command = new SqlCommand(query, connection))
                                    {
                                        command.CommandTimeout = 600;
                                        command.ExecuteNonQuery();
                                    }
                                }
                            }
                            catch (Exception ex)
                            {
                                Log.Error($"newreverse hata: {ex.Message}");
                            }
                        });


                        session.SessionData.CharacterNewReverseSavedLocations.TryAdd(locationID, str);
                        Packet Info = new Packet(0x180C);
                        Info.WriteUInt8(locationID);
                        Info.WriteInt32(Region);
                        await session.SendToClient(Info);
                        // İşlem başarılı, geri dön
                        return new PacketResult(PacketResultType.Block);
                    }
                }
                else
                {
                    string noticeMessage = RefManager.GetNoticeMessage("NEW_REVERSE_SAVE_ERROR");
                    Packet stMsg = new Packet(0x168A);
                    stMsg.WriteUInt8(NoticeType.WARNING);
                    stMsg.WriteUnicode(noticeMessage);
                    await session.SendToClient(stMsg);
                }
            }
            catch (Exception EX)
            {
                Log.Warning(EX.Message.ToString() + "NEW_REVERSE_SAVE_LOCATION");
            }
            return new PacketResult(PacketResultType.Block);
        }
    }
}
