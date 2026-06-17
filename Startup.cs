using JTGuard.CommandManager;
using JTGuard.ServerManagers;
using JTGuard.SettingManager;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using System.Reflection;
public static class Program
{
    public static string Connectionstring { get; set; }
    public static string MainMachineIP { get; set; }

    public static string ProxyDb { get; set; }
    public static string GSPacketKey { get; set; } = "VENOM710632TEST";
    public static LoggingLevelSwitch LoggingLevelSwitch { get; } = new LoggingLevelSwitch();
    private static void Main()
    {
        var settings = new SettingsManager();
        ProxyDb = settings.Settings.ProxyDb;

        Connectionstring = $"data source={settings.Settings.Address};initial catalog={settings.Settings.ProxyDb};persist security info =True; User Id={settings.Settings.Username};Password={settings.Settings.Password};MultipleActiveResultSets=True;App=EntityFramework;Encrypt=False;Pooling=true;Max Pool Size={settings.Settings.MaximumPool};Min Pool Size={settings.Settings.MinimumPool};Connection Lifetime={settings.Settings.ConnectionLifetime};";
        MainMachineIP = settings.Settings.ServerIP;


        LoggingLevelSwitch.MinimumLevel = LogEventLevel.Debug;

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.ControlledBy(LoggingLevelSwitch)
            .WriteTo.Console(outputTemplate: "{Timestamp:HH:mm:ss} [{Level}] {Message}{NewLine}{Exception}")
            .CreateLogger();




        Console.WriteLine("╔════════════════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║                    NGUYEN VINH VSRO SĐT/ZALO 0399980069                    ║");
        Console.WriteLine("╚════════════════════════════════════════════════════════════════════════════╝");

        ServerManager.InitialServers();
        Console.Title = "JTGuard...";

        Console.WriteLine("╔════════════════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║             ███████ ██ ██      ███████ ████████ ███████ ██████             ║");
        Console.WriteLine("║             ██      ██ ██      ██         ██    ██      ██   ██            ║");
        Console.WriteLine("║             █████   ██ ██      █████      ██    █████   ██████             ║");
        Console.WriteLine("║             ██      ██ ██      ██         ██    ██      ██   ██            ║");
        Console.WriteLine("║             ██      ██ ███████ ███████    ██    ███████ ██   ██            ║");
        Console.WriteLine("╚════════════════════════════════════════════════════════════════════════════╝");

        CommandHandler commandHandler = new CommandHandler();
        try
        {
            while (true)
            {
                ///Log.Warning("Komut girin: ");
                var command = Console.ReadLine();
                if (string.IsNullOrEmpty(command))
                    continue;
                if (command.Equals("/exit", StringComparison.OrdinalIgnoreCase))
                {
                    Log.Warning("Programdan çıkılıyor...");
                    break; 
                   
                }
                commandHandler.ExecuteCommand(command);
            }
        }
        catch (Exception exception)
        {
            Log.Warning("Program.cs Main| {0}", exception.Message);
            Log.Warning("Program.cs Main| {0}", exception.StackTrace);
        }

        Console.WriteLine("╔════════════════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║             ███████ ██ ██      ███████ ████████ ███████ ██████             ║");
        Console.WriteLine("║             ██      ██ ██      ██         ██    ██      ██   ██            ║");
        Console.WriteLine("║             █████   ██ ██      █████      ██    █████   ██████             ║");
        Console.WriteLine("║             ██      ██ ██      ██         ██    ██      ██   ██            ║");
        Console.WriteLine("║             ██      ██ ███████ ███████    ██    ███████ ██   ██            ║");
        Console.WriteLine("╚════════════════════════════════════════════════════════════════════════════╝");
    }
    public static void PrintInColor(string message, ConsoleColor color)
    {
        var originalColor = Console.ForegroundColor;
        Console.ForegroundColor = color;
        Log.Warning(message);
        Console.ForegroundColor = originalColor;
    }
}