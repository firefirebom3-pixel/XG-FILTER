using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using JTGuard.Helpers;
using JTGuard.PacketHandlerManager;
using JTGuard.ServerManagers;
using JTGuard.SessionManager;
using Microsoft.Data.SqlClient;
using Serilog;
using SilkroadSecurityAPI;

namespace JTGuard.Server.AgentPacketHandler
{
    public partial class Title_IconManagers
    {
        public Title_IconManagers(AgentServer agentServer, IPacketHandler packetHandler)
        {
            packetHandler.RegisterClientHandler(0x169C, HandleIconManager);
            packetHandler.RegisterClientHandler(0x169B, HandleTitleManager);
        }
        private async Task<PacketResult> HandleIconManager(Packet packet, ISession session, object obj)
        {
            try
            {
                byte Side = packet.ReadUInt8();
                int IconDBID = packet.ReadInt32();
                if (Side == 0)
                {
                    if (IconDBID == 0)
                    {
                        string CharName16 = session.SessionData.Charname;
                        if (RefManager.m_LeftCharIcons.ContainsKey(CharName16))
                        {
                            RefManager.m_LeftCharIcons.Remove(CharName16);
                            Packet stAckMsg = new Packet(0x174A);
                            stAckMsg.WriteAscii(CharName16);
                            await ServerManager.BroadcastPacket(stAckMsg);
                            _ = Task.Run(() =>
                            {
                                try
                                {
                                    using (var connection = new SqlConnection(Program.Connectionstring))
                                    {
                                        connection.Open(); // OpenAsync() yerine senkron açma daha güvenli

                                        string query = $"DELETE FROM _ActiveIconsLeftSide WHERE CharName16 = '{session.SessionData.Charname}'";
                                        using (var command = new SqlCommand(query, connection))
                                        {
                                            command.CommandTimeout = 600;
                                            command.ExecuteNonQuery();
                                        }
                                    }
                                }
                                catch (Exception ex)
                                {
                                    Log.Error($"delete _ActiveIconsLeftSide hata: {ex.Message}");
                                }
                            });
                        }
                    }
                    else
                    {
                        string CharName16 = session.SessionData.Charname;

                        if (session.SessionData.CharacterIcons.ContainsKey(IconDBID))
                        {
                            if (RefManager.m_LeftCharIcons.ContainsKey(CharName16) && session.SessionData.CharacterIcons[IconDBID].Side == 0)
                            {
                                if (RefManager.m_LeftCharIcons[CharName16] != IconDBID)
                                {
                                    RefManager.m_LeftCharIcons[CharName16] = IconDBID;

                                    Packet stAckMsg = new Packet(0x173F);
                                    stAckMsg.WriteAscii(CharName16);
                                    stAckMsg.WriteInt32(session.SessionData.CharacterIcons[IconDBID].IconID);
                                    await ServerManager.BroadcastPacket(stAckMsg);
                                    _ = Task.Run(() =>
                                    {
                                        try
                                        {
                                            using (var connection = new SqlConnection(Program.Connectionstring))
                                            {
                                                connection.Open(); // OpenAsync() yerine senkron açma daha güvenli

                                                string query = $"EXEC _HandleIcons '{session.SessionData.Charname}', {session.SessionData.CharacterIcons[IconDBID].IconID}, 0";
                                                using (var command = new SqlCommand(query, connection))
                                                {
                                                    command.CommandTimeout = 600;
                                                    command.ExecuteNonQuery();
                                                }
                                            }
                                        }
                                        catch (Exception ex)
                                        {
                                            Log.Error($"_HandleIcons hata: {ex.Message}");
                                        }
                                    });
                                }
                            }
                            else if (session.SessionData.CharacterIcons[IconDBID].Side == 0)
                            {
                                RefManager.m_LeftCharIcons.TryAdd(CharName16, IconDBID);
                                Packet stAckMsg = new Packet(0x173F, false, false);
                                stAckMsg.WriteAscii(CharName16);
                                stAckMsg.WriteInt32(IconDBID);
                                await ServerManager.BroadcastPacket(stAckMsg);
                                _ = Task.Run(() =>
                                {
                                    try
                                    {
                                        using (var connection = new SqlConnection(Program.Connectionstring))
                                        {
                                            connection.Open(); // OpenAsync() yerine senkron açma daha güvenli

                                            string query = $"EXEC _HandleIcons '{session.SessionData.Charname}', {session.SessionData.CharacterIcons[IconDBID].IconID}, 0";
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
                else if (Side == 1)
                {
                    if (IconDBID == 0)
                    {
                        string CharName16 = session.SessionData.Charname;
                        if (RefManager.m_RightCharIcons.ContainsKey(CharName16))
                        {
                            RefManager.m_RightCharIcons.Remove(CharName16);
                            Packet stAckMsg = new Packet(0x174E);
                            stAckMsg.WriteAscii(CharName16);
                            await ServerManager.BroadcastPacket(stAckMsg);
                            _ = Task.Run(() =>
                            {
                                try
                                {
                                    using (var connection = new SqlConnection(Program.Connectionstring))
                                    {
                                        connection.Open(); // OpenAsync() yerine senkron açma daha güvenli

                                        string query = $"DELETE FROM _ActiveIconsRightSide WHERE CharName16 = '{session.SessionData.Charname}'";
                                        using (var command = new SqlCommand(query, connection))
                                        {
                                            command.CommandTimeout = 600;
                                            command.ExecuteNonQuery();
                                        }
                                    }
                                }
                                catch (Exception ex)
                                {
                                    Log.Error($"DELETE FROM _ActiveIconsRightSide hata: {ex.Message}");
                                }
                            });
                        }
                    }
                    else
                    {
                        string CharName16 = session.SessionData.Charname;

                        if (session.SessionData.CharacterIcons.ContainsKey(IconDBID))
                        {
                            if (RefManager.m_RightCharIcons.ContainsKey(CharName16) && session.SessionData.CharacterIcons[IconDBID].Side == 1)
                            {
                                if (RefManager.m_RightCharIcons[CharName16] != IconDBID)
                                {
                                    RefManager.m_RightCharIcons[CharName16] = IconDBID;

                                    Packet stAckMsg = new Packet(0x174B);
                                    stAckMsg.WriteAscii(CharName16);
                                    stAckMsg.WriteInt32(session.SessionData.CharacterIcons[IconDBID].IconID);
                                    await ServerManager.BroadcastPacket(stAckMsg);
                                    _ = Task.Run(() =>
                                    {
                                        try
                                        {
                                            using (var connection = new SqlConnection(Program.Connectionstring))
                                            {
                                                connection.Open(); // OpenAsync() yerine senkron açma daha güvenli

                                                string query = $"EXEC _HandleIcons '{session.SessionData.Charname}', {session.SessionData.CharacterIcons[IconDBID].IconID}, 1";
                                                using (var command = new SqlCommand(query, connection))
                                                {
                                                    command.CommandTimeout = 600;
                                                    command.ExecuteNonQuery();
                                                }
                                            }
                                        }
                                        catch (Exception ex)
                                        {
                                            Log.Error($"_HandleIcons hata: {ex.Message}");
                                        }
                                    });
                                }
                            }
                            else if (session.SessionData.CharacterIcons[IconDBID].Side == 1)
                            {
                                RefManager.m_RightCharIcons.TryAdd(CharName16, IconDBID);
                                Packet stAckMsg = new Packet(0x174B, false, false);
                                stAckMsg.WriteAscii(CharName16);
                                stAckMsg.WriteInt32(IconDBID);
                                await ServerManager.BroadcastPacket(stAckMsg);
                                _ = Task.Run(() =>
                                {
                                    try
                                    {
                                        using (var connection = new SqlConnection(Program.Connectionstring))
                                        {
                                            connection.Open(); // OpenAsync() yerine senkron açma daha güvenli

                                            string query = $"EXEC _HandleIcons '{session.SessionData.Charname}', {session.SessionData.CharacterIcons[IconDBID].IconID}, 1";
                                            using (var command = new SqlCommand(query, connection))
                                            {
                                                command.CommandTimeout = 600;
                                                command.ExecuteNonQuery();
                                            }
                                        }
                                    }
                                    catch (Exception ex)
                                    {
                                        Log.Error($"_HandleIcons hata: {ex.Message}");
                                    }
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception EX)
            {
                Log.Warning(EX.Message.ToString() + "HandleIconManager");
            }
            return new PacketResult(PacketResultType.Block);
        }
        private async Task<PacketResult> HandleTitleManager(Packet packet, ISession session, object obj)
        {
            try
            {
                byte type = packet.ReadUInt8();
                if (type == 0)
                {
                    int TitleID = packet.ReadInt32();
                    if (session.SessionData.State.BodyState == BodyState.Berserk)
                    {
                        return new PacketResult(PacketResultType.Block);
                    }
                    if (TitleID == 0)
                    {
                        Packet stAckMsg = new Packet(0x3501);
                        stAckMsg.WriteAscii(Program.GSPacketKey);
                        stAckMsg.WriteUInt8(TitleID);
                        await session.SendToServer(stAckMsg);
                        return new PacketResult(PacketResultType.Block);
                    }
                    if (session.SessionData.CharTitles.Count() > 0)
                    {
                        if (session.SessionData.CharTitles.Contains(TitleID))
                        {
                            Packet stAckMsg = new Packet(0x3501);
                            stAckMsg.WriteAscii(Program.GSPacketKey);
                            stAckMsg.WriteUInt8(TitleID);
                            await session.SendToServer(stAckMsg);
                            return new PacketResult(PacketResultType.Block);
                        }
                    }
                }
                else if (type == 1)
                {
                    int DBID = packet.ReadInt32();
                    if (DBID == 0)
                    {
                        if (RefManager.m_ActiveTitleColors.ContainsKey(session.SessionData.Charname))
                        {
                            RefManager.m_ActiveTitleColors.Remove(session.SessionData.Charname);


                            Packet stAckMsg = new Packet(0x170B);
                            stAckMsg.WriteAscii(session.SessionData.Charname);
                            await ServerManager.BroadcastPacket(stAckMsg);

                            _ = Task.Run(() =>
                            {
                                try
                                {
                                    using (var connection = new SqlConnection(Program.Connectionstring))
                                    {
                                        connection.Open(); // OpenAsync() yerine senkron açma daha güvenli

                                        string query = $"DELETE FROM _ActiveTitleColors WHERE CharName16='{session.SessionData.Charname}'";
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
                            return new PacketResult(PacketResultType.Block);
                        }
                    }

                    else
                    {
                        if (session.SessionData.CharacterTitleColors.ContainsKey(DBID))
                        {
                            int argbInputColor = Int32.Parse(session.SessionData.CharacterTitleColors[DBID].ColorCode.Replace("#", ""), NumberStyles.HexNumber);

                            Packet stAckMsg = new Packet(0x170A);
                            stAckMsg.WriteAscii(session.SessionData.Charname);
                            stAckMsg.WriteUInt32(argbInputColor);
                            await ServerManager.BroadcastPacket(stAckMsg);

                            if (RefManager.m_ActiveTitleColors.ContainsKey(session.SessionData.Charname))
                            {
                                RefManager.m_ActiveTitleColors.TryAdd(session.SessionData.Charname, session.SessionData.CharacterTitleColors[DBID].ColorCode);
                            }
                            else
                            {
                                RefManager.m_ActiveTitleColors[session.SessionData.Charname] = session.SessionData.CharacterTitleColors[DBID].ColorCode;
                            }
                            _ = Task.Run(() =>
                            {
                                try
                                {
                                    using (var connection = new SqlConnection(Program.Connectionstring))
                                    {
                                        connection.Open(); // OpenAsync() yerine senkron açma daha güvenli

                                        string query = $"EXEC _HandleTitleColors '{session.SessionData.Charname}', {session.SessionData.CharacterTitleColors[DBID].ColorCode}";
                                        using (var command = new SqlCommand(query, connection))
                                        {
                                            command.CommandTimeout = 600;
                                            command.ExecuteNonQuery();
                                        }
                                    }
                                }
                                catch (Exception ex)
                                {
                                    Log.Error($"_HandleTitleColors hata: {ex.Message}");
                                }
                            });
                            return new PacketResult(PacketResultType.Block);
                        }
                    }
               
                }
            }
            catch (Exception EX)
            {
                Log.Warning(EX.Message.ToString() + "HandleTitleManager");
            }
            return new PacketResult(PacketResultType.Block);
        }
    }
}
