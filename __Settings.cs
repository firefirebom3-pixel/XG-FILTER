using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Identity.Client;
using Serilog;

namespace JTGuard.Database.Models
{
   public class _serverSettings
    {
        public static bool AutoStart { get; set; }
        public static string AccountDB { get; set; }
        public static string LogDB { get; set; }
        public static string ShardDB { get; set; }
        public static bool RemoveCaptcha { get; set; }
        public static string CaptchaValue {get; set; }
        public static bool OldLogin {get; set; }
        public static bool OldExpBar {get; set; }
        public static bool OldAlchemy {get; set; }
        public static bool GrantNameButton {get; set; }
        public static bool IconManagerButton {get; set; }
        public static bool IconManagerRight {get; set; }
        public static bool TitleManager {get; set; }
        public static bool TitleManagerColor {get; set; }
        public static bool DynamicRanking {get; set; }
        public static bool UniqueHistory {get; set; }
        public static bool EventRegister {get; set; }
        public static bool EventSchedule {get; set; }
        public static bool Achievements {get; set; }
        public static bool SecondarySlot {get; set; }
        public static bool MoveSkillBoard {get; set; }
        public static bool ServerInfoSkill {get; set; }
        public static bool OldMainPopup {get; set; }
        public static bool HideOldTitleWhileNewTitle {get; set; }
        public static bool ItemComparison {get; set; }
        public static bool AutoSort {get; set; }
        public static bool PartyMemberViewer {get; set; }
        public static bool AutoSkillUpdate {get; set; }
        public static int MasteryLimit	{get; set; }
        public static int ServerMaxLevel	{get; set; }
        public static bool FixDamageText {get; set; }
        public static bool AutoStrInt {get; set; }
        public static bool PickupEffect {get; set; }
        public static bool PermanentAlchemy {get; set; }
        public static bool ShowGuildInJobMode {get; set; }
        public static bool UniqueTarget {get; set; }
        public static bool Macro {get; set; }
        public static bool SecondaryPassword {get; set; }
        public static bool NewCharInfo {get; set; }
        public static bool NewIdPw {get; set; }
        public static string FacebookURL {get; set; }
        public static string DiscordURL {get; set; }
        public static string WebsiteURL  {get; set; }
        public static bool Changelog   {get; set; }
        public static bool ShowChangelogFirstSpawn {get; set; }
        public static bool FixNewJobSuit   {get; set; }
        public static bool OldItemMall {get; set; }
        public static bool InsertCommaPrices   {get; set; }
        public static bool WriteCharacterBound {get; set; }
        public static bool NewItemMall {get; set; }
        public static bool EmojiSystem {get; set; }
        public static bool NewPartyMatch   {get; set; }
        public static bool NewJobUI    {get; set; }
        public static bool NewAlchemy  {get; set; }
        public static bool ShowOnlinePlayers   {get; set; }
        public static string ServerName  {get; set; }
        public static int FakePlayerCount	{get; set; }
        public static bool CheckStatus {get; set; }
        public static int HWID_LIMIT  {get; set; }
        public static int HWID_JOB_LIMIT  {get; set; }
        public static int AlchemyItemLinkMinLevel {get; set; }
        public static bool DisableReverseInJob {get; set; }
        public static int ReverseDelay    {get; set; }
        public static int MaxPlus {get; set; }
        public static bool DisableAcademy {get; set; }
        public static bool DisableAutoAttack   {get; set; }
        public static int AutoAttackMaxLevel  {get; set; }
        public static bool DisableTraceWhileJob {get; set; }
        public static int StallDelay  {get; set; }
        public static int StallLevel  {get; set; }
        public static int ExchangeDelay   {get; set; }
        public static int ExchangeLevel   {get; set; }
        public static int GuildInviteDelay    {get; set; }
        public static int UnionInviteDelay    {get; set; }
        public static int GlobalDelay {get; set; }
        public static int GlobalLevel {get; set; }
        public static int LiveItemDelay   {get; set; }
        public static int TradePetSpawnDelay  {get; set; }
        public static int RestartDelay    {get; set; }
        public static int ExitDelay   {get; set; }
        public static bool EnableItemTranslation {get; set; }
        public static int ItemTranslationPayment  {get; set; }
        public static int ItemTranslationPrice    {get; set; }
        public static int SHOW_CHAR_INFO_DELAY    {get; set; }
        public static bool NonClosePTForm { get; set; }
        public static int IP_LIMIT { get; set; }
        public static int IP_JOB_LIMIT { get; set; }
        public static bool DisableExchangeInFtw { get; set; }
        public static bool DisableExchangeInJobMode { get; set; }
        public static int JobZerkDelay { get; set; }
        public static int FtwZerkDelay { get; set; }
        public static bool AutoRepairHammerUsing { get; set; }
        public static bool EnableStatRecallGold { get; set; }
        public static int StatRecallGoldPrice { get; set; }
        public static bool EnableStatRecallSilk { get; set; }
        public static int StatRecallSilkPrice { get; set; }
        public static int FailAlchemyNoticeLevel { get; set; }
        public static bool EnableLuckySpinSilk { get; set; }
        public static int LuckySpinPrice { get; set; }
        public static int PlayTimeResetSilk { get; set; }
        public static int PlayTimeResetGold { get; set; }
        public static int HWID_TOWN_LIMIT { get; set; }
        public static bool HWID_TOWN_ON_OFF { get; set; }
        public static int HWID_FTW_LIMIT { get; set; }
        public static bool ASIA_PT_EU { get; set; }
        public static bool JOB_BLOCK_TIME { get; set; }
        public static string JOB_BLOCK_START { get; set; } = string.Empty;
        public static string JOB_BLOCK_STOP { get; set; } = string.Empty;
        
        // PLUS_LIMIT settings
        public static int WE_PLUS_LIMIT { get; set; }
        public static int SH_PLUS_LIMIT { get; set; }
        public static int AR_PLUS_LIMIT { get; set; }
        public static int AC_PLUS_LIMIT { get; set; }
        public static int DEVLI_LIMIT { get; set; }
        
        #region InitialServerSettingset
        public static async Task InitServerSettings()
        {
            try
            {
                using (var connection = new SqlConnection(Program.Connectionstring))
                {
                    await connection.OpenAsync();

                    var query = "SELECT SettingName, Value FROM __Settings WITH (NOLOCK)";
                    var settings = await connection.QueryAsync<(string SettingName, string Value)>(query);

                    if (settings != null)
                    {
                        var properties = typeof(_serverSettings).GetProperties();

                        foreach (var setting in settings)
                        {
                            var property = properties.FirstOrDefault(p => p.Name.Equals(setting.SettingName, StringComparison.OrdinalIgnoreCase));
                            if (property != null)
                            {
                                try
                                {
                                    if (property.PropertyType == typeof(int))
                                    {
                                        property.SetValue(null, int.Parse(setting.Value));
                                    }
                                    else if (property.PropertyType == typeof(bool))
                                    {
                                        if (bool.TryParse(setting.Value, out bool boolValue))
                                        {
                                            property.SetValue(null, boolValue);
                                        }
                                        else
                                        {
                                            Log.Error($"Invalid value for {setting.SettingName}: {setting.Value}");
                                        }
                                    }
                                    else if (property.PropertyType == typeof(string))
                                    {
                                        property.SetValue(null, setting.Value);
                                    }
                                    else if (property.PropertyType == typeof(byte))
                                    {
                                        property.SetValue(null, byte.Parse(setting.Value));
                                    }
                                    else if (property.PropertyType == typeof(long))
                                    {
                                        property.SetValue(null, long.Parse(setting.Value));
                                    }
                                    else if (property.PropertyType == typeof(decimal))
                                    {
                                        property.SetValue(null, decimal.Parse(setting.Value));
                                    }
                                    else
                                    {
                                        Log.Error($"Unsupported property type: {property.PropertyType}");
                                    }
                                }
                                catch (Exception ex)
                                {
                                    Log.Fatal($"Error setting value for {setting.SettingName}: {ex.Message}");
                                }

                                //Log.Information($"{setting.SettingName} => {setting.Value}");
                                //Log.Information("{setting.SettingName} => {setting.Value}", $"{setting.SettingName}", $"{setting.Value}");

                                //Log.Information("{0} - {1}:{2}", "Setting", setting.SettingName, setting.Value);
                            }
                            else
                            {
                                //Log.Fatal($"Unknown Setting: {setting.SettingName}  {setting.Value}");
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Fatal($"Error: An unexpected error occurred while creating server. {ex.Message}");
            }
        }
        #endregion
    }
}
