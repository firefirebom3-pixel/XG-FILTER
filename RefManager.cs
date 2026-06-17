using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Dapper;
using JTGuard.Database.Models;
using JTGuard.Database.Shard;
using JTGuard.Helpers;
using Microsoft.Data.SqlClient;
using Serilog;


namespace JTGuard.ServerManagers
{
    public class RefManager
    {

        #region Filter Features
        public static Dictionary<string, int> m_bypassHwidbyIP { get; set; } = new();
        public static List<string> m_GMIPList { get; set; } = new();
        public static List<int> m_RefLoggerMobKill { get; set; } = new List<int>();

        public static Dictionary<int, _LuckySpinRewards> m_LuckySpin { get; set; } = new();

        #endregion

        #region UI Custom
        public static Dictionary<string, string> m_ActiveNameColors { get; set; } = new Dictionary<string, string>();
        public static Dictionary<string, string> m_ActiveTitleColors { get; set; } = new Dictionary<string, string>();
        public static Dictionary<string, int> m_LeftCharIcons { get; set; } = new Dictionary<string, int>();
        public static Dictionary<string, int> m_RightCharIcons { get; set; } = new Dictionary<string, int>();
        public static Dictionary<string, byte> m_ActiveTitleNameNew { get; set; } = new Dictionary<string, byte>();
        public static Dictionary<int, string> m_RefIconsMediaPath { get; set; } = new Dictionary<int, string>();
        public static Dictionary<byte, string> m_RefTitleNameNew { get; set; } = new Dictionary<byte, string>();
        public static Dictionary<int, _RefAchievement> m_RefAchievements { get; set; } = new Dictionary<int, _RefAchievement>();
        public static Dictionary<int, _RefAchievementCondition> m_RefAchievementsCondition { get; set; } = new Dictionary<int, _RefAchievementCondition>();
        public static Dictionary<int, _RefHideSkillEffect> m_HideSkillEffects { get; set; } = new Dictionary<int, _RefHideSkillEffect>();
        public static Dictionary<int, _RefMapSettings> m_RefEventMapSettings { get; set; } = new Dictionary<int, _RefMapSettings>();
        public static Dictionary<string, _RefFellowData> m_RefFellowData { get; set; } = new Dictionary<string, _RefFellowData>();
        public static Dictionary<int, _UniqueHistory> UniqueLog { get; set; } = new Dictionary<int, _UniqueHistory>();
        public static Dictionary<int, _RefAttendanceReward> m_AttendanceReward { get; set; } = new Dictionary<int, _RefAttendanceReward>();
        public static Dictionary<int, _RefEventRegister> m_RefEventRegister { get; set; } = new Dictionary<int, _RefEventRegister>();
        public static Dictionary<int, _RefEventSchedule> m_RefEventSchedule = new Dictionary<int, _RefEventSchedule>();
        public static Dictionary<int, string> RefGlobalColor = new Dictionary<int, string>();
        public static Dictionary<int, _RefNewAvatarMall> m_RefNewAvatarMall = new Dictionary<int, _RefNewAvatarMall>();
        public static Dictionary<int, _RefNewItemMall> m_RefNewItemMall = new Dictionary<int, _RefNewItemMall>();
        public static List<int> m_RefFellowPetRefObjID { get; set; } = new List<int>();

        public static Dictionary<int, _RefRankCategories> RankCategories = new();
        public static Dictionary<int, _Rank_Custom1> Rank_Custom1 { get; set; } = new();
        public static Dictionary<int, _Rank_Custom1> Rank_Custom2 { get; set; } = new();
        public static Dictionary<int, _Rank_Custom1> Rank_Custom3 { get; set; } = new();
        public static Dictionary<int, _Rank_Custom1> Rank_Custom4 { get; set; } = new();
        public static Dictionary<int, _Rank_Custom1> Rank_Custom5 { get; set; } = new();
        public static Dictionary<int, _Rank_Custom1> Rank_Custom6 { get; set; } = new();
        public static Dictionary<int, _Rank_Custom1> Rank_Custom7 { get; set; } = new();
        public static Dictionary<int, _Rank_Custom1> Rank_Custom8 { get; set; } = new();
        public static Dictionary<int, _Rank_Custom1> Rank_Custom9 { get; set; } = new();
        #endregion
        public static Dictionary<byte, _RefHWANLevel> RefHwan { get; set; } = new();
        private static List<Notice> NoticesCache { get; set; } = new List<Notice>();

        public static DelayedJobManager g_DelayedJobMgr = new DelayedJobManager();

        private static Timer _timer;
        public static ConcurrentDictionary<int, _Scheduler> _Scheduler { get; set; } = new();
        public static void StartLoadRanksTimer()
        {
            // Her 30 dakikada bir (1800000 milisaniye) LoadRanks metodunu çağır
            _timer = new Timer(async _ => await LoadRanks(), null, 0, 1800000);
        }
        public static async Task<_RefObjCommon?> GetRefObjCommonAsync(int id)
        {
            try
            {
                if (RefObjCommons.ContainsKey(id))
                {
                    return RefObjCommons[id];
                }

                using (var connection = new SqlConnection(Program.Connectionstring))
                {
                    await connection.OpenAsync();
                    var value = await connection.QueryFirstOrDefaultAsync<_RefObjCommon>($"SELECT * FROM {_serverSettings.ShardDB}.._RefObjCommon with (nolock) where ID = {id}");
                    if (value != null)
                    {
                        RefObjCommons.TryAdd(id, value);
                    }
                    return value;
                }

            }
            catch (Exception ex)
            {
                Log.Warning(ex.Message.ToString() + "GetRefObjCommonAsync");
                return null;
            }
        }
        public static async Task<bool> GetRefObjCommonValidate(string id)
        {
            try
            {
               foreach(var line in RefObjCommons)
                {
                    if(line.Value.CodeName128 == id)
                    {
                        return true;
                    }
                }
                return false;
            }
            catch (Exception ex)
            {
                Log.Warning(ex.Message.ToString() + "GetRefObjCommonAsync");
                return false;
            }
        }
        public static async Task<_RefObjChar?> GetRefObjCharAsync(int id)
        {
            try
            {
                if (RefObjChars.ContainsKey(id))
                {
                    return RefObjChars[id];
                }

                using (var connection = new SqlConnection(Program.Connectionstring))
                {
                    await connection.OpenAsync();
                    var value = await connection.QueryFirstOrDefaultAsync<_RefObjChar>($"SELECT * FROM {_serverSettings.ShardDB}.._RefObjChar with (nolock) where ID = {id}");
                    if (value != null)
                    {
                        RefObjChars.TryAdd(id, value);
                    }
                    return value;
                }

            }
            catch (Exception ex)
            {
                Log.Warning(ex.Message.ToString() + "GetRefObjCharAsync");
                return null;
            }
        }
        
        public static async Task Initialize()
        {
            await LoadScheduler();
            await ClearPartyDatas();
            await LoadLuckySpin();

            await InitNPCUniqueIds();
            await InitRefObjCommon();
            await InitRefObjChar();
            await LoadNoticesIntoCache();
            await LoadRefHwan();
      
            await LoadbypassHwidbyIP();

            await LoadSomeTables();
            await LoadRefTitleNameNew();
            await LoadRefIconMediaPath();
            await LoadRefAchievements();
            await LoadRefAchievementsCondition();
            await LoadRefHideSkillEffect();
            await LoadRefMapSettings();
            await LoadRefFellowData();
            await LoadRefLoggerMobKill();
            await LoadRefAttendanceReward();
            await LoadRefEventRegister();
            await LoadRefEventSchedule();
            await LoadRefGlobalColor();
            await LoadRefNewAvatarMall();
            await LoadRefNewItemMall();
            await LoadRefFellowPetRefObjID();
            await LoadRefRankCagetorys();
            await LoadRanks();
            await LoadSafeREgions();

            g_DelayedJobMgr.Run();
        }

        public static async Task ClearPartyDatas()
        {
            try
            {
                using (var connection = new SqlConnection(Program.Connectionstring))
                {
                    await connection.OpenAsync();


                    string query = $"TRUNCATE TABLE _PartyData";
                    using (var command = new SqlCommand(query, connection))
                    {
                        await command.ExecuteNonQueryAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Fatal($"Error ClearPartyDatas tables: {ex.Message}");
            }
        }
        public static List<int> m_SafeRegions = new();

        public static async Task LoadSafeREgions()
        {
            try
            {
                m_SafeRegions.Clear();
                using (var connection = new SqlConnection(Program.Connectionstring))
                {
                    await connection.OpenAsync();


                    string query1 = $"SELECT wRegionID FROM {_serverSettings.ShardDB}.._RefRegion where IsBattleField = 0";
                    var result1 = await connection.QueryAsync<int>(query1);
                    foreach (var item in result1)
                    {
                        if (!m_SafeRegions.Contains(item))
                            m_SafeRegions.Add(item);
                    }


                    //Log.Fatal("m_SafeRegions loaded into cache. Total count: " + m_SafeRegions.Count);
                }

            }
            catch {
            }
        }
        public static async Task LoadLuckySpin()
        {
            try
            {
                m_LuckySpin.Clear();
                using (var connection = new SqlConnection(Program.Connectionstring))
                {
                    await connection.OpenAsync();


                    string query1 = "SELECT * FROM _LuckySpinRewards with (nolock)";
                    var result1 = await connection.QueryAsync<_LuckySpinRewards>(query1);
                    foreach (var item in result1)
                    {
                        if (!m_LuckySpin.ContainsKey(item.ID))
                            m_LuckySpin.TryAdd(item.ID, item);
                    }

              
                    //Log.Fatal("LoadRefLoggerMobKill loaded into cache. Total count: " + m_RefLoggerMobKill.Count);
                }
            }
            catch (Exception ex)
            {
                Log.Fatal($"Error LoadbypassHwidbyIP tables: {ex.Message}");
            }
        }
        public static async Task LoadScheduler()
        {
            try
            {
                _Scheduler.Clear();
                using (var connection = new SqlConnection(Program.Connectionstring))
                {
                    await connection.OpenAsync();


                    string query1 = $"Select * from _Scheduler with (nolock) where IsEnabled = 1";
                    var result1 = await connection.QueryAsync<_Scheduler>(query1);
                    foreach (var item in result1)
                    {
                        if (!_Scheduler.ContainsKey(item.Idx))
                            _Scheduler.TryAdd(item.Idx, item);
                    }
;
                }
            }
            catch (Exception ex)
            {
                Log.Fatal($"Error Scheduler tables: {ex.Message}");
            }
        }
        public static async Task LoadbypassHwidbyIP()
        {
            try
            {
                m_bypassHwidbyIP.Clear();
                m_GMIPList.Clear();
                using (var connection = new SqlConnection(Program.Connectionstring))
                {
                    await connection.OpenAsync();


                    string query1 = "SELECT IP, Limit FROM _bypassHwidbyIP with (nolock)";
                    var result1 = await connection.QueryAsync<_bypassHwidbyIP>(query1);
                    foreach (var item in result1)
                    {
                        if (!m_bypassHwidbyIP.ContainsKey(item.IP))
                            m_bypassHwidbyIP.TryAdd(item.IP, item.Limit);
                    }

                    string query2 = "SELECT IP FROM _GMIPList with (nolock)";
                    var result2 = await connection.QueryAsync<_GMIPList>(query2);
                    foreach (var item in result2)
                    {
                        if (!m_GMIPList.Contains(item.IP))
                            m_GMIPList.Add(item.IP);
                    }

                    //Log.Fatal("LoadRefLoggerMobKill loaded into cache. Total count: " + m_RefLoggerMobKill.Count);
                }
            }
            catch (Exception ex)
            {
                Log.Fatal($"Error LoadbypassHwidbyIP tables: {ex.Message}");
            }
        }

        public static ConcurrentDictionary<int, ___SR_GSNpcUniqueIdList> _GSNPCList = new();
        public static ConcurrentDictionary<int, _RefObjCommon> RefObjCommons = new();
        public static ConcurrentDictionary<int, _RefObjChar> RefObjChars = new();
        public async static Task InitNPCUniqueIds()
        {
            _GSNPCList.Clear();
            using (var connection = new SqlConnection(Program.Connectionstring))
            {
                await connection.OpenAsync();
                var result1 = await connection.QueryAsync<___SR_GSNpcUniqueIdList>($"SELECT * FROM {Program.ProxyDb}..___SR_GSNpcUniqueIdList with (nolock)");
                if (result1 != null)
                {
                    foreach (var line in result1)
                    {
                        if (!_GSNPCList.ContainsKey(line.UniqueID))
                        {
                            _GSNPCList.TryAdd(line.UniqueID, line);
                        }
                    }
                }
                //Log.Information("{_GSNPCList}" + "Loaded" + "_GSNPCList" + _GSNPCList.Count());
            }
        }
        public static async Task InitRefObjCommon()
        {
            RefObjCommons.Clear();
            using (var connection = new SqlConnection(Program.Connectionstring))
            {
                await connection.OpenAsync();
                var value = await connection.QueryAsync<_RefObjCommon>($"SELECT * FROM {_serverSettings.ShardDB}.._RefObjCommon with (nolock)");
                if (value != null)
                {
                    foreach (var line in value)
                    {
                        RefObjCommons.TryAdd(line.ID, line);
                    }
                }
            }
            //Log.Information("{_RefObjCommon} Loaded" + "_RefObjCommon" + RefObjCommons.Count());
        }
        public static async Task InitRefObjChar()
        {
            RefObjChars.Clear();
            using (var connection = new SqlConnection(Program.Connectionstring))
            {
                await connection.OpenAsync();
                var value = await connection.QueryAsync<_RefObjChar>($"SELECT * FROM {_serverSettings.ShardDB}.._RefObjChar with (nolock)");
                if (value != null)
                {
                    foreach (var line in value)
                    {
                        RefObjChars.TryAdd(line.ID, line);
                    }
                }
            }
            //Log.Information("{_RefObjChar} Loaded" + "_RefObjChar" + RefObjChars.Count());
        }
        public static async Task LoadNoticesIntoCache()
        {
            try
            {
                NoticesCache.Clear();
                using (var connection = new SqlConnection(Program.Connectionstring))
                {
                    await connection.OpenAsync();
                    string query = "SELECT Name, String FROM __Notices";
                    var result = await connection.QueryAsync<Notice>(query);
                    NoticesCache = result.ToList();
                }
            }
            catch (Exception ex)
            {
                Log.Warning($"Error loading notices into cache: {ex.Message}");
            }
        }

        public static string GetNoticeMessage(string name)
        {
            try
            {
                if (NoticesCache == null || !NoticesCache.Any())
                {
                    Log.Warning("Notices cache is empty. Make sure to load notices first.");
                    return string.Empty; // Cache boşsa boş string döndür
                }

                var notice = NoticesCache.FirstOrDefault(n => n.Name == name);
                return notice?.String ?? string.Empty; // Notice bulunmazsa boş string döndür
            }
            catch (Exception ex)
            {
                Log.Warning($"An error occurred in GetNoticeMessage: {ex.Message}");
                return string.Empty; // Hata durumunda boş string döndür
            }
        }
        public static async Task LoadRefHwan()
        {
            try
            {
                RefHwan.Clear();
                // Diğer önbellekleri de temizleyin
                // Örnek: m_AnotherReferenceTable.Clear();

                using (var connection = new SqlConnection(Program.Connectionstring))
                {
                    await connection.OpenAsync();

                    // İlk sorgu: _ActiveTitleColors tablosu
                    string query1 = $"SELECT HwanLevel, Title_CH70, Title_EU70 FROM {_serverSettings.ShardDB}.._RefHWANLevel with (nolock)";
                    var result1 = await connection.QueryAsync<_RefHWANLevel>(query1);
                    foreach (var item in result1)
                    {
                        if (!RefHwan.ContainsKey(item.HwanLevel))
                            RefHwan.TryAdd(item.HwanLevel, item);
                    }
                    //Log.Fatal("LoadRefHwan loaded into cache. Total count: " + RefHwan.Count);
                }
            }
            catch (Exception ex)
            {
                Log.Fatal($"Error LoadRefHwan tables: {ex.Message}");
            }
        }
        public static async Task LoadRanks()
        {
            try
            {
                using (var connection = new SqlConnection(Program.Connectionstring))
                {
                    await connection.OpenAsync();
                    var rank1 = await connection.QueryAsync<_Rank_Custom1>("SELECT *  FROM _Rank_Custom1 with (nolock)");
                    Rank_Custom1.Clear();
                    foreach (var data in rank1)
                    {
                        if (!Rank_Custom1.ContainsKey(data.CharID))
                        {
                            Rank_Custom1.TryAdd(data.CharID, data);
                        }
                    }

                    var rank2 = await connection.QueryAsync<_Rank_Custom1>("SELECT *  FROM _Rank_Custom2 with (nolock)");
                    Rank_Custom2.Clear();
                    foreach (var data in rank1)
                    {
                        if (!Rank_Custom2.ContainsKey(data.CharID))
                        {
                            Rank_Custom2.TryAdd(data.CharID, data);
                        }
                    }
                    var rank3 = await connection.QueryAsync<_Rank_Custom1>("SELECT *  FROM _Rank_Custom3 with (nolock)");
                    Rank_Custom3.Clear();
                    foreach (var data in rank1)
                    {
                        if (!Rank_Custom3.ContainsKey(data.CharID))
                        {
                            Rank_Custom3.TryAdd(data.CharID, data);
                        }
                    }

                    var rank4 = await connection.QueryAsync<_Rank_Custom1>("SELECT *  FROM _Rank_Custom4 with (nolock)");
                    Rank_Custom4.Clear();
                    foreach (var data in rank1)
                    {
                        if (!Rank_Custom4.ContainsKey(data.CharID))
                        {
                            Rank_Custom4.TryAdd(data.CharID, data);
                        }
                    }
                    var rank5 = await connection.QueryAsync<_Rank_Custom1>("SELECT *  FROM _Rank_Custom5 with (nolock)");
                    Rank_Custom5.Clear();
                    foreach (var data in rank1)
                    {
                        if (!Rank_Custom5.ContainsKey(data.CharID))
                        {
                            Rank_Custom5.TryAdd(data.CharID, data);
                        }
                    }
                    var rank6 = await connection.QueryAsync<_Rank_Custom1>("SELECT *  FROM _Rank_Custom6 with (nolock)");
                    Rank_Custom6.Clear();
                    foreach (var data in rank1)
                    {
                        if (!Rank_Custom6.ContainsKey(data.CharID))
                        {
                            Rank_Custom6.TryAdd(data.CharID, data);
                        }
                    }
                    var rank7 = await connection.QueryAsync<_Rank_Custom1>("SELECT *  FROM _Rank_Custom7 with (nolock)");
                    Rank_Custom7.Clear();
                    foreach (var data in rank1)
                    {
                        if (!Rank_Custom7.ContainsKey(data.CharID))
                        {
                            Rank_Custom7.TryAdd(data.CharID, data);
                        }
                    }
                    var rank8 = await connection.QueryAsync<_Rank_Custom1>("SELECT *  FROM _Rank_Custom8 with (nolock)");
                    Rank_Custom8.Clear();
                    foreach (var data in rank1)
                    {
                        if (!Rank_Custom8.ContainsKey(data.CharID))
                        {
                            Rank_Custom8.TryAdd(data.CharID, data);
                        }
                    }
                    var rank9 = await connection.QueryAsync<_Rank_Custom1>("SELECT *  FROM _Rank_Custom9 with (nolock)");
                    Rank_Custom9.Clear();
                    foreach (var data in rank1)
                    {
                        if (!Rank_Custom9.ContainsKey(data.CharID))
                        {
                            Rank_Custom9.TryAdd(data.CharID, data);
                        }
                    }
                }
                //Log.Warning($"Ranks Loaded");
            }
            catch (Exception ex)
            {
                Log.Warning($"{ex.Message} - LoadCustomRanksFromSQL");
            }
        }
        public static async Task LoadRefRankCagetorys()
        {
            try
            {
                RankCategories.Clear();



                using (var connection = new SqlConnection(Program.Connectionstring))
                {
                    await connection.OpenAsync();


                    string query1 = "SELECT * FROM _RefRankCategories with (nolock) where Active = 1";
                    var result1 = await connection.QueryAsync<_RefRankCategories>(query1);
                    foreach (var item in result1)
                    {
                        if (!RankCategories.ContainsKey(item.ID))
                            RankCategories.TryAdd(item.ID, item);
                    }
                    //Log.Warning("_RefRankCategories loaded into cache. Total count: " + RankCategories.Count);
                }
            }
            catch (Exception ex)
            {
                Log.Warning($"Error _RefRankCategories tables: {ex.Message}");
            }
        }
        public static async Task LoadRefFellowPetRefObjID()
        {
            try
            {
                m_RefFellowPetRefObjID.Clear();



                using (var connection = new SqlConnection(Program.Connectionstring))
                {
                    await connection.OpenAsync();


                    string query1 = "SELECT * FROM _RefFellowPetRefObjID with (nolock)";
                    var result1 = await connection.QueryAsync<int>(query1);
                    foreach (var item in result1)
                    {
                        if (!m_RefFellowPetRefObjID.Contains(item))
                            m_RefFellowPetRefObjID.Add(item);
                    }
                    //Log.Warning("LoadRefFellowPetRefObjID loaded into cache. Total count: " + m_RefNewItemMall.Count);
                }
            }
            catch (Exception ex)
            {
                Log.Warning($"Error LoadRefFellowPetRefObjID tables: {ex.Message}");
            }
        }

        public static async Task LoadRefNewItemMall()
        {
            try
            {
                m_RefNewItemMall.Clear();



                using (var connection = new SqlConnection(Program.Connectionstring))
                {
                    await connection.OpenAsync();


                    string query1 = "SELECT * FROM _RefNewItemMall with (nolock) where Service = 1";
                    var result1 = await connection.QueryAsync<_RefNewItemMall>(query1);
                    foreach (var item in result1)
                    {
                        if (!m_RefNewItemMall.ContainsKey(item.ID))
                            m_RefNewItemMall.TryAdd(item.ID, item);
                    }
                    //Log.Warning("LoadRefNewItemMall loaded into cache. Total count: " + m_RefNewItemMall.Count);
                }
            }
            catch (Exception ex)
            {
                Log.Warning($"Error LoadRefNewItemMall tables: {ex.Message}");
            }
        }
        public static async Task LoadRefNewAvatarMall()
        {
            try
            {
                m_RefNewAvatarMall.Clear();



                using (var connection = new SqlConnection(Program.Connectionstring))
                {
                    await connection.OpenAsync();


                    string query1 = "SELECT * FROM _RefNewAvatarMall with (nolock) where Service = 1";
                    var result1 = await connection.QueryAsync<_RefNewAvatarMall>(query1);
                    foreach (var item in result1)
                    {
                        if (!m_RefNewAvatarMall.ContainsKey(item.ID))
                            m_RefNewAvatarMall.TryAdd(item.ID, item);
                    }
                    //Log.Warning("LoadRefNewAvatarMall loaded into cache. Total count: " + m_RefNewAvatarMall.Count);
                }
            }
            catch (Exception ex)
            {
                Log.Warning($"Error LoadRefNewAvatarMall tables: {ex.Message}");
            }
        }

        public static async Task LoadRefGlobalColor()
        {
            try
            {
                RefGlobalColor.Clear();



                using (var connection = new SqlConnection(Program.Connectionstring))
                {
                    await connection.OpenAsync();


                    string query1 = "SELECT GlobalItemID, Color FROM _RefGlobalColor with (nolock)";
                    var result1 = await connection.QueryAsync<(int GlobalItemID, string Color)>(query1);
                    foreach (var item in result1)
                    {
                        if (!RefGlobalColor.ContainsKey(item.GlobalItemID))
                            RefGlobalColor.TryAdd(item.GlobalItemID, item.Color);
                    }
                    //Log.Warning("LoadRefTitleNameNew loaded into cache. Total count: " + RefGlobalColor.Count);
                }
            }
            catch (Exception ex)
            {
                Log.Warning($"Error LoadRefTitleNameNew tables: {ex.Message}");
            }
        }
        public static async Task<bool> LoadRefEventSchedule()
        {
            const string querySelectAllRef = "SELECT ID, EventName, Day, Time FROM _RefEventSchedule with (nolock)";
            
            m_RefEventSchedule.Clear();

            int uniqueID = 1;

            
            using (var connection = new SqlConnection(Program.Connectionstring))
            {
                await connection.OpenAsync();

                
                using (var command = new SqlCommand(querySelectAllRef, connection))
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        var record = new _RefEventSchedule
                        {
                            ID = reader.GetInt32(0),
                            EventName = reader.GetString(1),
                            Day = reader.GetByte(2),
                            Time = reader.GetString(3)
                        };
                        m_RefEventSchedule[record.ID] = record;
                        uniqueID = record.ID + 1;
                    }
                }
            }

            //Log.Warning($"Loaded {m_RefEventSchedule.Count} RefEventSchedule");
            return true;
        }
        public static async Task LoadRefEventRegister()
        {
            try
            {
                m_RefEventRegister.Clear();
                
                

                using (var connection = new SqlConnection(Program.Connectionstring))
                {
                    await connection.OpenAsync();

                    
                    string query1 = "SELECT * FROM _RefEventRegister with (nolock)";
                    var result1 = await connection.QueryAsync<_RefEventRegister>(query1);
                    foreach (var item in result1)
                    {
                        if (!m_RefEventRegister.ContainsKey(item.ID))
                            m_RefEventRegister.TryAdd(item.ID, item);
                    }
                    //Log.Warning("LoadRefEventRegister loaded into cache. Total count: " + m_RefEventRegister.Count);
                }
            }
            catch (Exception ex)
            {
                Log.Warning($"Error LoadRefEventRegister tables: {ex.Message}");
            }
        }
        public static async Task LoadRefAttendanceReward()
        {
            try
            {
                m_AttendanceReward.Clear();
                
                

                using (var connection = new SqlConnection(Program.Connectionstring))
                {
                    await connection.OpenAsync();

                    
                    string query1 = "SELECT * FROM _RefAttendanceReward with (nolock)";
                    var result1 = await connection.QueryAsync<_RefAttendanceReward>(query1);
                    foreach (var item in result1)
                    {
                        if (!m_AttendanceReward.ContainsKey(item.ID))
                            m_AttendanceReward.TryAdd(item.ID, item);
                    }
                    //Log.Warning("LoadRefAttendanceReward loaded into cache. Total count: " + m_AttendanceReward.Count);
                }
            }
            catch (Exception ex)
            {
                Log.Warning($"Error LoadRefAttendanceReward tables: {ex.Message}");
            }
        }
        public static async Task LoadRefLoggerMobKill()
        {
            try
            {
                m_RefLoggerMobKill.Clear();
                
                

                using (var connection = new SqlConnection(Program.Connectionstring))
                {
                    await connection.OpenAsync();

                    
                    string query1 = "SELECT RefMobID FROM _RefLoggerMobKill with (nolock)";
                    var result1 = await connection.QueryAsync<int>(query1);
                    foreach (var item in result1)
                    {
                        if (!m_RefLoggerMobKill.Contains(item))
                            m_RefLoggerMobKill.Add(item);
                    }
                    //Log.Warning("LoadRefLoggerMobKill loaded into cache. Total count: " + m_RefLoggerMobKill.Count);
                }
            }
            catch (Exception ex)
            {
                Log.Warning($"Error LoadRefLoggerMobKill tables: {ex.Message}");
            }
        }
        public static async Task LoadRefFellowData()
        {
            try
            {
                m_RefFellowData.Clear();
                
                

                using (var connection = new SqlConnection(Program.Connectionstring))
                {
                    await connection.OpenAsync();

                    
                    string query1 = "SELECT * FROM _RefFellowPetSystem with (nolock)";
                    var result1 = await connection.QueryAsync<_RefFellowData>(query1);
                    foreach (var item in result1)
                    {
                        if (!m_RefFellowData.ContainsKey(item.PetNameStrID))
                            m_RefFellowData.TryAdd(item.PetNameStrID, item);
                    }
                    //Log.Warning("LoadRefFellowData loaded into cache. Total count: " + m_RefFellowData.Count);
                }
            }
            catch (Exception ex)
            {
                Log.Warning($"Error LoadRefFellowData tables: {ex.Message}");
            }
        }
        public static async Task LoadRefMapSettings()
        {
            try
            {
                m_RefEventMapSettings.Clear();
                
                

                using (var connection = new SqlConnection(Program.Connectionstring))
                {
                    await connection.OpenAsync();

                    
                    string query1 = "SELECT * FROM _RefMapSettings with (nolock)";
                    var result1 = await connection.QueryAsync<_RefMapSettings>(query1);
                    foreach (var item in result1)
                    {
                        if (!m_RefEventMapSettings.ContainsKey(item.RegionID))
                            m_RefEventMapSettings.TryAdd(item.RegionID, item);
                    }
                    //Log.Warning("LoadRefMapSettings loaded into cache. Total count: " + m_RefEventMapSettings.Count);
                }
            }
            catch (Exception ex)
            {
                Log.Warning($"Error LoadRefMapSettings tables: {ex.Message}");
            }
        }
        public static async Task LoadRefHideSkillEffect()
        {
            try
            {
                m_HideSkillEffects.Clear();
                
                

                using (var connection = new SqlConnection(Program.Connectionstring))
                {
                    await connection.OpenAsync();

                    
                    string query1 = "SELECT * FROM _RefHideSkillEffect with (nolock)";
                    var result1 = await connection.QueryAsync<_RefHideSkillEffect>(query1);
                    foreach (var item in result1)
                    {
                        if (!m_HideSkillEffects.ContainsKey(item.SkillID))
                            m_HideSkillEffects.TryAdd(item.SkillID, item);
                    }
                    //Log.Warning("LoadRefHideSkillEffect loaded into cache. Total count: " + m_HideSkillEffects.Count);
                }
            }
            catch (Exception ex)
            {
                Log.Warning($"Error LoadRefHideSkillEffect tables: {ex.Message}");
            }
        }
        public static async Task LoadRefAchievementsCondition()
        {
            try
            {
                m_RefAchievementsCondition.Clear();
                
                

                using (var connection = new SqlConnection(Program.Connectionstring))
                {
                    await connection.OpenAsync();

                    
                    string query1 = "SELECT * FROM _RefAchievementCondition with (nolock)";
                    var result1 = await connection.QueryAsync<_RefAchievementCondition>(query1);
                    foreach (var item in result1)
                    {
                        if (!m_RefAchievementsCondition.ContainsKey(item.ID))
                            m_RefAchievementsCondition.TryAdd(item.ID, item);
                    }
                    //Log.Warning("LoadRefAchievementsCondition loaded into cache. Total count: " + m_RefAchievementsCondition.Count);
                }
            }
            catch (Exception ex)
            {
                Log.Warning($"Error LoadRefAchievementsCondition tables: {ex.Message}");
            }
        }
        public static async Task LoadRefAchievements()
        {
            try
            {
                m_RefAchievements.Clear();
                
                

                using (var connection = new SqlConnection(Program.Connectionstring))
                {
                    await connection.OpenAsync();

                    
                    string query1 = "SELECT * FROM _RefAchievement with (nolock)";
                    var result1 = await connection.QueryAsync<_RefAchievement>(query1);
                    foreach (var item in result1)
                    {
                        if (!m_RefAchievements.ContainsKey(item.ID))
                            m_RefAchievements.TryAdd(item.ID, item);
                    }
                    //Log.Warning("LoadRefAchievements loaded into cache. Total count: " + m_RefAchievements.Count);
                }
            }
            catch (Exception ex)
            {
                Log.Warning($"Error LoadRefAchievements tables: {ex.Message}");
            }
        }
        public static async Task LoadRefTitleNameNew()
        {
            try
            {
                m_RefTitleNameNew.Clear();
                
                

                using (var connection = new SqlConnection(Program.Connectionstring))
                {
                    await connection.OpenAsync();

                    
                    string query1 = "SELECT TitleID, TitleName FROM _RefTitleNameNew with (nolock)";
                    var result1 = await connection.QueryAsync<(byte TitleID, string TitleName)>(query1);
                    foreach (var item in result1)
                    {
                        if (!m_RefTitleNameNew.ContainsKey(item.TitleID))
                            m_RefTitleNameNew.TryAdd(item.TitleID, item.TitleName);
                    }
                    //Log.Warning("LoadRefTitleNameNew loaded into cache. Total count: " + m_RefTitleNameNew.Count);
                }
            }
            catch (Exception ex)
            {
                Log.Warning($"Error LoadRefTitleNameNew tables: {ex.Message}");
            }
        }
        public static async Task LoadRefIconMediaPath()
        {
            try
            {
                m_RefIconsMediaPath.Clear();
                
                

                using (var connection = new SqlConnection(Program.Connectionstring))
                {
                    await connection.OpenAsync();

                    
                    string query1 = "SELECT IconID, MediaPath FROM _RefIconsMediaPath with (nolock)";
                    var result1 = await connection.QueryAsync<(int IconID, string MediaPath)>(query1);
                    foreach (var item in result1)
                    {
                        if (!m_RefIconsMediaPath.ContainsKey(item.IconID))
                            m_RefIconsMediaPath.TryAdd(item.IconID, item.MediaPath);
                    }
                    //Log.Warning("Ref Icon Media Patch loaded into cache. Total count: " + m_RefIconsMediaPath.Count);
                }
            }
            catch (Exception ex)
            {
                Log.Warning($"Error LoadRefIconMediaPath tables: {ex.Message}");
            }
        }
        public static async Task LoadSomeTables()
        {
            try
            {
                m_ActiveTitleColors.Clear();
                m_LeftCharIcons.Clear();
                m_ActiveTitleNameNew.Clear();

                using (var connection = new SqlConnection(Program.Connectionstring))
                {
                    await connection.OpenAsync();

                    string queryx1 = "SELECT CharName16, ColorCode FROM _ActiveNameColors with (nolock)";
                    var resultx1 = await connection.QueryAsync<(string CharName16, string ColorCode)>(queryx1);
                    foreach (var item in resultx1)
                    {
                        if (!m_ActiveNameColors.ContainsKey(item.CharName16))
                            m_ActiveNameColors.TryAdd(item.CharName16, item.ColorCode);
                    }

                    string query1 = "SELECT CharName16, ColorCode FROM _ActiveTitleColors with (nolock)";
                    var result1 = await connection.QueryAsync<(string CharName16, string ColorCode)>(query1);
                    foreach (var item in result1)
                    {
                        if (!m_ActiveTitleColors.ContainsKey(item.CharName16))
                            m_ActiveTitleColors.TryAdd(item.CharName16, item.ColorCode);
                    }
                    //Log.Warning("Active Title Colors loaded into cache. Total count: " + m_ActiveTitleColors.Count);


                    string query2 = "SELECT CharName16, IconID FROM _ActiveIconsLeftSide";
                    var result2 = await connection.QueryAsync<(string CharName16, int IconID)>(query2);
                    foreach (var item in result2)
                    {
                        if (!m_LeftCharIcons.ContainsKey(item.CharName16))
                            m_LeftCharIcons.TryAdd(item.CharName16, item.IconID);
                    }
                    //Log.Warning("Left Icons loaded into cache. Total count: " + m_LeftCharIcons.Count);


                    string query3 = "SELECT CharName16, IconID FROM _ActiveIconsRightSide";
                    var result3 = await connection.QueryAsync<(string CharName16, int IconID)>(query3);
                    foreach (var item in result3)
                    {
                        if (!m_RightCharIcons.ContainsKey(item.CharName16))
                            m_RightCharIcons.TryAdd(item.CharName16, item.IconID);
                    }
                    //Log.Warning("Right Icons loaded into cache. Total count: " + m_RightCharIcons.Count);


                    string query4 = "SELECT CharName16, RefTitleNameNewID FROM _ActiveTitleNameNew";
                    var result4 = await connection.QueryAsync<(string CharName16, byte RefTitleNameNewID)>(query4);
                    foreach (var item in result4)
                    {
                        if (!m_ActiveTitleNameNew.ContainsKey(item.CharName16))
                            m_ActiveTitleNameNew.TryAdd(item.CharName16, item.RefTitleNameNewID);
                    }
                    //Log.Warning("New Titles loaded into cache. Total count: " + m_ActiveTitleNameNew.Count);

                }
            }
            catch (Exception ex)
            {
                Log.Warning($"Error loading some tables: {ex.Message}");
            }
        }

    }
}
