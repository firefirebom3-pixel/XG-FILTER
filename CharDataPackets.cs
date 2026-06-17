using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using JTGuard.Database;
using JTGuard.Helpers;
using JTGuard.PacketHandlerManager;
using JTGuard.SessionManager;
using SilkroadSecurityAPI;

namespace JTGuard.Server.AgentPacketHandler
{
    public partial class CharDataPackets
    {
        public CharDataPackets(AgentServer agentServer, IPacketHandler packetHandler) 
        {
            packetHandler.RegisterModuleHandler(0x3013, SERVER_AGENT_CHARACTER_DATA); // Character Spawn Packet
            packetHandler.RegisterModuleHandler(0x3054, SERVER_LEVELINFO);
            packetHandler.RegisterClientHandler(0x6103, SERVER_USER_INFO);
        }
        private async Task<PacketResult> SERVER_AGENT_CHARACTER_DATA(Packet packet, ISession session, object obj)
        {
            if (packet.GetBytes().Length > 59)
            {
                var serverTime = packet.ReadUInt32(); // * 4   uint    ServerTime      //SROTimeStamp
                var refObjId = packet.ReadUInt32(); // 4   uint    RefObjID
                var scale = packet.ReadUInt8(); // 1   byte    Scale
                var curLevel = packet.ReadUInt8(); // 1   byte    CurLevel
                var maxLevel = packet.ReadUInt8(); // 1   byte    MaxLevel
                var expOffset = packet.ReadUInt64(); // 8   ulong   ExpOffset
                var sExpOffset = packet.ReadUInt32(); // 4   uint    SExpOffset
                var remainGold = packet.ReadUInt64(); // 8   ulong   RemainGold
                var remainSkillPoint = packet.ReadUInt32(); // 4   uint    RemainSkillPoint
                var remainStatPoint = packet.ReadUInt16(); // 2   ushort  RemainStatPoint
                var remainHwanCount = packet.ReadUInt8(); // 1   byte    RemainHwanCount
                var gatheredExpPoint = packet.ReadUInt32(); // 4   uint    GatheredExpPoint
                var hp = packet.ReadUInt32(); // 4   uint    HP
                var mp = packet.ReadUInt32(); // 4   uint    MP
                var autoInverstExp = packet.ReadUInt8(); // 1   byte    AutoInverstExp
                var dailyPk = packet.ReadUInt8(); // 1   byte    DailyPK
                var totalPk = packet.ReadUInt16(); // 2   ushort  TotalPK
                var pkPenaltyPoint = packet.ReadUInt32(); // 4   uint    PKPenaltyPoint
                var hwanLevel = packet.ReadUInt8(); // 1   byte    HwanLevel
                session.SessionData.State.PvpCape = (PVPCape)packet.ReadUInt8(); // 1   byte    FreePVP     //0 = None, 1 = Red, 2 = Gray, 3 = Blue, 4 = White, 5 = Gold
                session.SessionData.CharObjID = refObjId;
                session.SessionData.CurLevel = curLevel;
                session.SessionData.HwanLevel = hwanLevel;
                if (refObjId < 14875)
                {
                    // Char is chinese
                    session.SessionData.EUChar = false;
                    session.SessionData.CHChar = true;
                }
                else
                {
                    // Char is European
                    session.SessionData.CHChar = false;
                    session.SessionData.EUChar = true;
                }
                if (refObjId >= 1907 && refObjId <= 1919)
                {
                    session.SessionData.MaleChar = true;
                }
                else if (refObjId >= 14873 && refObjId <= 14887)
                {
                    session.SessionData.MaleChar = true;
                }
                else if (refObjId >= 1920 && refObjId <= 1932)
                {
                    session.SessionData.FemaleChar = true;
                }
                else if (refObjId >= 14888 && refObjId <= 14900)
                {
                    session.SessionData.FemaleChar = true;
                }
            }

            return new PacketResult();
        }
        private async Task<PacketResult> SERVER_LEVELINFO(Packet packet, ISession session, object obj)
        {
            uint PlayerUniqueID = packet.ReadUInt32();
            if (PlayerUniqueID == session.SessionData.UniqueCharId)
            {
                session.SessionData.CurLevel += 1;
                //Log.Warning($"{CHARNAME16} has leveled up.", Utils.LOG_TYPE.Special);
            }
            return new PacketResult(packet, PacketResultType.Nothing);
        }

        private async Task<PacketResult> SERVER_USER_INFO(Packet packet, ISession session, object obj)
        {
            uint TOKEN_ID = packet.ReadUInt32();
            session.PlayerUserID = packet.ReadAscii();
            var secondaryPasswordData = await sqlQueryHelper.GetSecondaryPasswordData(session.PlayerUserID);
            if (secondaryPasswordData != null)
            {
                session.SessionData.SecondPwRememberPC = secondaryPasswordData.RememberPC;
            }
            var Password = packet.ReadAscii();
            var locale = packet.ReadUInt8();
            return new PacketResult(packet, PacketResultType.Nothing);
        }
    }
}
