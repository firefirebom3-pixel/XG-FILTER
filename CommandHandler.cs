using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using JTGuard.ServerManagers;
using Serilog;

namespace JTGuard.CommandManager
{
    public class CommandHandler
    {
        // Bu sınıfta komutları işlemek için yöntemler bulunur
        public async void ExecuteCommand(string command)
        {
            try
            {
                if (command.Equals("start", StringComparison.OrdinalIgnoreCase))
                {
                    Log.Warning("Lütfen UserID'nizi girin:");
                    string userId = Console.ReadLine();
                    if (userId != null)
                    {
                        Log.Warning(userId);
                    }
                    else
                    {
                        Log.Warning("Geçersiz UserID!");
                    }
                    // Kullanıcıdan alınan UserID ile yapılacak işlemler buraya eklenebilir
                }
                else if (command.Equals("/reload", StringComparison.OrdinalIgnoreCase))
                {
                    await JTGuard.Database.Models._serverSettings.InitServerSettings();
                    await JTGuard.ServerManagers.RefManager.Initialize();
                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine("Reload SQL Thanh Cong..!");
                    Console.ResetColor();
                }
                else if (command.Equals("/clear", StringComparison.OrdinalIgnoreCase))
                {
                    Console.Clear();
                    Console.WriteLine("╔════════════════════════════════════════════════════════════════════════════╗");
                    Console.WriteLine("║                    NGUYEN VINH VSRO SĐT/ZALO 0399980069                    ║");
                    Console.WriteLine("╚════════════════════════════════════════════════════════════════════════════╝");
                    Console.WriteLine("╔════════════════════════════════════════════════════════════════════════════╗");
                    Console.WriteLine("║             ███████ ██ ██      ███████ ████████ ███████ ██████             ║");
                    Console.WriteLine("║             ██      ██ ██      ██         ██    ██      ██   ██            ║");
                    Console.WriteLine("║             █████   ██ ██      █████      ██    █████   ██████             ║");
                    Console.WriteLine("║             ██      ██ ██      ██         ██    ██      ██   ██            ║");
                    Console.WriteLine("║             ██      ██ ███████ ███████    ██    ███████ ██   ██            ║");
                    Console.WriteLine("╚════════════════════════════════════════════════════════════════════════════╝");
                }
                else
                {
                    Log.Warning("Bilinmeyen komut: {0}", command);
                }
            }
            catch (Exception EX)
            {
                Log.Warning(EX.Message);
            }
        }
    }

}
