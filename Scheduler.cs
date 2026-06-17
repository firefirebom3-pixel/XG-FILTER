using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using System.Timers;
using JTGuard.ServerManagers;
using Timer = System.Timers.Timer;
using Serilog;
namespace JTGuard.Database
{
    public static class Scheduler
    {

        private static Timer _schedulerTimer;

        public static void InitializeSchedulerTimer()
        {
            _schedulerTimer = new Timer(1000); // Her saniye kontrol
            _schedulerTimer.Elapsed += OnSchedulerTick;
            _schedulerTimer.AutoReset = true;
            _schedulerTimer.Enabled = true;
        }

        public static async void OnSchedulerTick(object sender, ElapsedEventArgs e)
        {
            await ProcessScheduler();
        }

        public static async Task ProcessScheduler()
        {
            try
            {
                using (SqlConnection sharedConnection = new SqlConnection(Program.Connectionstring))
                {
                    await sharedConnection.OpenAsync();
                    DateTime currentTime = DateTime.Now;
                    // DayOfWeek: Pazartesi=1, Pazar=7 olarak ayarlanır
                    int currentDay = ((int)currentTime.DayOfWeek == 0) ? 7 : (int)currentTime.DayOfWeek;
                    foreach (var job in RefManager._Scheduler.Where(j => j.Value.IsEnabled))
                    {
                        // Zaman ve tekrar kontrolü
                        if ((job.Value.Day == 0 || job.Value.Day == currentDay) &&
                            Math.Abs((job.Value.Time - currentTime.TimeOfDay).TotalMilliseconds) < 500) // 1 saniye toleransı
                        {
                            // Zaten çalışıyorsa atla
                            if (job.Value.IsRunning) continue;

                            job.Value.IsRunning = true; // Görev çalışıyor olarak işaretle

                            try
                            {
                                using (var command = sharedConnection.CreateCommand())
                                {
                                    command.CommandText = job.Value.Query;
                                    await command.ExecuteNonQueryAsync();
                                }

                                Log.Warning($"Executed job: {job.Value.Name}");
                            }
                            catch (Exception jobEx)
                            {
                                Log.Warning($"Error executing job {job.Value.Name}: {jobEx.Message}");
                            }
                            finally
                            {
                                job.Value.IsRunning = false; // Görevin bittiğini işaretle
                            }
                        }
                    }
                }

            }
            catch (Exception ex)
            {
                Log.Warning($"Error during ProcessScheduler: {ex.Message}");
            }
        }
    }
}
