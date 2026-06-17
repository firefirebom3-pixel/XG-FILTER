using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using JTGuard.Database.ModelsEvents;

namespace JTGuard.ServerManagers;
public class SCreatedKillCounterKillList
{
    public int WorldID { get; set; }
    public string CharName16 { get; set; }
    public int Kill { get; set; }
};
public class SCreatedTeamKillCounterKillList
{
    public int WorldID { get; set; }
    public string CharName16 { get; set; }
    public int Kill { get; set; }
    public int Team { get; set; }
};
public class SCreatedJobKillCounterKillList
{
    public int WorldID { get; set; }
    public string CharName16 { get; set; }
    public int Kill { get; set; }
    public int Team { get; set; }
};
public class SilkStall : IDisposable
{
    public void Dispose()
    {
        stallprices = null;
    }
    public Dictionary<byte, ulong>? stallprices { get; set; }

    public SilkStall()
    {
        stallprices = new Dictionary<byte, ulong>();
    }
}
public class ActionManager
{
    public static Dictionary<int, bool> m_CanAttackbyregionId { get; private set; } = new();
    public static Dictionary<int, bool> m_CanAttackbyWorldId { get; private set; } = new();
    public static Dictionary<int, bool> m_CanTeleport { get; private set; } = new();
    public static ConcurrentDictionary<int, int> CreatedTimerListWorldID = new ConcurrentDictionary<int, int>();

    public static ConcurrentDictionary<int, string> CreatedKillCounterWorldID = new ConcurrentDictionary<int, string>();
    public static ConcurrentDictionary<string, SCreatedKillCounterKillList> KillCounterKillList = new ConcurrentDictionary<string, SCreatedKillCounterKillList>();

    public static ConcurrentDictionary<int, string> CreatedTeamKillCounterWorldID = new ConcurrentDictionary<int, string>();
    public static ConcurrentDictionary<string, SCreatedTeamKillCounterKillList> TeamKillCounterKillList = new ConcurrentDictionary<string, SCreatedTeamKillCounterKillList>();

    public static ConcurrentDictionary<int, string> CreatedJobKillCounterWorldID = new ConcurrentDictionary<int, string>();
    public static ConcurrentDictionary<string, SCreatedJobKillCounterKillList> JobKillCounterWorldID = new ConcurrentDictionary<string, SCreatedJobKillCounterKillList>();


    public static Dictionary<uint, SilkStall> stallData = new Dictionary<uint, SilkStall>();

}
