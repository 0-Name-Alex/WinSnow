using System.IO;
using System.IO.Pipes;
using System.Windows;
using WinSnow.Models;
using WinSnow.Services;

namespace WinSnow;

public partial class App : System.Windows.Application
{
    private const string MutexName = "WinSnow_SingleInstance_Mutex";
    private const string PipeName = "WinSnow_Command_Pipe";

    private Mutex? _mutex;
    private CancellationTokenSource? _pipeCts;
    private AppSettings _settings = null!;
    private SnowOverlayManager _overlayManager = null!;
    private TrayService _trayService = null!;
    private WeatherService _weatherService = null!;
    private SettingsWindow? _settingsWindow;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _mutex = new Mutex(true, MutexName, out bool isNewInstance);
        if (!isNewInstance)
        {
            string cmd = e.Args.Length > 0 ? string.Join(" ", e.Args) : "--settings";
            SendCommandToRunningInstance(cmd);
            Shutdown();
            return;
        }

        _settings = AppSettings.Load();
        ApplyStartupArgs(e.Args);

        _overlayManager = new SnowOverlayManager(_settings);
        _trayService = new TrayService(_settings);
        _weatherService = new WeatherService(
            () => _settings.AutoWeatherEnabled,
            () => _settings.WeatherLocation,
            OnWeatherResult);

        _trayService.ToggleSnowRequested += ToggleSnow;
        _trayService.RollSnowballRequested += () => _overlayManager.SpawnSnowball();
        _trayService.StackSnowballsRequested += () => _overlayManager.TryStackSnowballs();
        _trayService.BuildSnowmanRequested += () => _overlayManager.SpawnSnowman();
        _trayService.BuildStrongSnowmanRequested += () => _overlayManager.SpawnSnowman(1.55);
        _trayService.SummonSantaRequested += () => _overlayManager.SummonSanta();
        _trayService.SpawnGingerbreadRequested += () => _overlayManager.SpawnGingerbreadMan();
        _trayService.ClearSnowmenRequested += () => _overlayManager.ClearSnowmen();
        _trayService.ClearPilesRequested += () => _overlayManager.ClearPiles();
        _trayService.OpenSettingsRequested += ShowSettingsWindow;
        _trayService.ExitRequested += ExitApp;

        _overlayManager.Start();
        _trayService.RefreshState();
        _weatherService.UpdateSchedule();

        StartPipeServer();
    }

    private void ApplyStartupArgs(string[] args)
    {
        foreach (var arg in args)
        {
            switch (arg.ToLowerInvariant())
            {
                case "--on":
                    _settings.Enabled = true;
                    break;
                case "--off":
                    _settings.Enabled = false;
                    break;
                case "--toggle":
                    _settings.Enabled = !_settings.Enabled;
                    break;
            }
        }
    }

    private void ToggleSnow()
    {
        _settings.Enabled = !_settings.Enabled;
        _settings.Save();
        _trayService.RefreshState();
        _settingsWindow?.RefreshFromSettings();
    }

    private void OnWeatherResult(bool isSnowing, string summary)
    {
        Dispatcher.BeginInvoke(() =>
        {
            if (_settings.AutoWeatherEnabled)
            {
                _settings.Enabled = isSnowing;
                _settings.Save();
                _trayService.RefreshState();
                _settingsWindow?.RefreshFromSettings();
            }
            _settingsWindow?.SetWeatherStatus(summary);
        });
    }

    private void ShowSettingsWindow()
    {
        if (_settingsWindow == null)
        {
            _settingsWindow = new SettingsWindow(_settings, _overlayManager, _trayService, _weatherService);
            _settingsWindow.Closing += (_, args) =>
            {
                args.Cancel = true;
                _settingsWindow.Hide();
            };
        }

        _settingsWindow.RefreshFromSettings();
        _settingsWindow.Show();
        _settingsWindow.Activate();
    }

    private void StartPipeServer()
    {
        _pipeCts = new CancellationTokenSource();
        var token = _pipeCts.Token;

        Task.Run(async () =>
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    using var server = new NamedPipeServerStream(PipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
                    await server.WaitForConnectionAsync(token);
                    using var reader = new StreamReader(server);
                    string? cmd = await reader.ReadLineAsync(token);
                    if (!string.IsNullOrWhiteSpace(cmd))
                    {
                        _ = Dispatcher.BeginInvoke(() => HandleRemoteCommand(cmd.Trim()));
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch
                {
                    await Task.Delay(200, token);
                }
            }
        }, token);
    }

    private void HandleRemoteCommand(string cmd)
    {
        switch (cmd.ToLowerInvariant())
        {
            case "--on":
                _settings.Enabled = true;
                _settings.Save();
                _trayService.RefreshState();
                _settingsWindow?.RefreshFromSettings();
                break;
            case "--off":
                _settings.Enabled = false;
                _settings.Save();
                _trayService.RefreshState();
                _settingsWindow?.RefreshFromSettings();
                break;
            case "--toggle":
                ToggleSnow();
                break;
            case "--clear":
                _overlayManager.ClearPiles();
                break;
            case "--snowman":
                _overlayManager.SpawnSnowman();
                break;
            case "--snowball":
                _overlayManager.SpawnSnowball();
                break;
            case "--santa":
                _overlayManager.SummonSanta();
                break;
            case "--gingerbread":
                _overlayManager.SpawnGingerbreadMan();
                break;
            case "--settings":
            default:
                ShowSettingsWindow();
                break;
        }
    }

    private static void SendCommandToRunningInstance(string cmd)
    {
        try
        {
            using var client = new NamedPipeClientStream(".", PipeName, PipeDirection.Out);
            client.Connect(1000);
            using var writer = new StreamWriter(client) { AutoFlush = true };
            writer.WriteLine(cmd);
        }
        catch
        {
            // Ignore if pipe is unavailable
        }
    }

    private void ExitApp()
    {
        _pipeCts?.Cancel();
        _weatherService.Dispose();
        _trayService.Dispose();
        _overlayManager.Dispose();
        _mutex?.ReleaseMutex();
        _mutex?.Dispose();
        Shutdown();
    }
}
