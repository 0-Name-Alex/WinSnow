using System.Windows;
using WinSnow.Models;
using WinSnow.Services;

namespace WinSnow;

public partial class SettingsWindow : Window
{
    private readonly AppSettings _settings;
    private readonly SnowOverlayManager _overlayManager;
    private readonly TrayService _trayService;
    private readonly WeatherService _weatherService;
    private bool _initializing = true;

    public SettingsWindow(
        AppSettings settings,
        SnowOverlayManager overlayManager,
        TrayService trayService,
        WeatherService weatherService)
    {
        InitializeComponent();
        _settings = settings;
        _overlayManager = overlayManager;
        _trayService = trayService;
        _weatherService = weatherService;

        LoadValues();
        _initializing = false;
    }

    public void RefreshFromSettings()
    {
        _initializing = true;
        LoadValues();
        _initializing = false;
    }

    public void SetWeatherStatus(string status)
    {
        Dispatcher.BeginInvoke(() => WeatherStatusText.Text = status);
    }

    private void LoadValues()
    {
        EnableCheck.IsChecked = _settings.Enabled;
        MultiMonitorCheck.IsChecked = _settings.MultiMonitor;

        RateSlider.Value = _settings.SnowRate;
        SizeSlider.Value = _settings.FlakeSize;
        OpacitySlider.Value = _settings.DensityOpacity;
        SpeedSlider.Value = _settings.FallSpeed;
        WindSlider.Value = _settings.Wind;

        SettleWindowsCheck.IsChecked = _settings.SettleOnWindows;
        PileBottomCheck.IsChecked = _settings.PileAtBottom;
        PileHeightSlider.Value = _settings.MaxPileHeight;
        CursorPartCheck.IsChecked = _settings.CursorParting;
        CursorShovelCheck.IsChecked = _settings.CursorShoveling;
        IciclesCheck.IsChecked = _settings.EnableIcicles;
        LightsCheck.IsChecked = _settings.EnableChristmasLights;
        StarCheck.IsChecked = _settings.EnableHangingStar;
        CabinCheck.IsChecked = _settings.EnableCabin;
        SoundsCheck.IsChecked = _settings.EnableSounds;

        AutoWeatherCheck.IsChecked = _settings.AutoWeatherEnabled;
        CityBox.Text = _settings.WeatherLocation;

        UpdateLabels();
    }

    private void UpdateLabels()
    {
        RateVal.Text = $"{_settings.SnowRate:P0}";
        SizeVal.Text = $"{_settings.FlakeSize:P0}";
        OpacityVal.Text = $"{_settings.DensityOpacity:P0}";
        SpeedVal.Text = $"{_settings.FallSpeed:P0}";
        WindVal.Text = _settings.Wind switch
        {
            < -0.05 => $"Left ({Math.Abs(_settings.Wind):P0})",
            > 0.05 => $"Right ({_settings.Wind:P0})",
            _ => "Calm"
        };
        PileHeightVal.Text = $"{_settings.MaxPileHeight:0} px";
    }

    private void OnSettingChanged(object sender, RoutedEventArgs e)
    {
        if (_initializing) return;

        _settings.Enabled = EnableCheck.IsChecked == true;
        _settings.SnowRate = RateSlider.Value;
        _settings.FlakeSize = SizeSlider.Value;
        _settings.DensityOpacity = OpacitySlider.Value;
        _settings.FallSpeed = SpeedSlider.Value;
        _settings.Wind = WindSlider.Value;
        _settings.SettleOnWindows = SettleWindowsCheck.IsChecked == true;
        _settings.PileAtBottom = PileBottomCheck.IsChecked == true;
        _settings.MaxPileHeight = PileHeightSlider.Value;
        _settings.CursorParting = CursorPartCheck.IsChecked == true;
        _settings.CursorShoveling = CursorShovelCheck.IsChecked == true;
        _settings.EnableIcicles = IciclesCheck.IsChecked == true;
        _settings.EnableChristmasLights = LightsCheck.IsChecked == true;
        _settings.EnableHangingStar = StarCheck.IsChecked == true;
        _settings.EnableCabin = CabinCheck.IsChecked == true;
        _settings.EnableSounds = SoundsCheck.IsChecked == true;

        UpdateLabels();
        _settings.Save();
        _trayService.RefreshState();
    }

    private void OnMultiMonitorChanged(object sender, RoutedEventArgs e)
    {
        if (_initializing) return;
        _settings.MultiMonitor = MultiMonitorCheck.IsChecked == true;
        _settings.Save();
        _overlayManager.RebuildOverlays();
    }

    private void OnWeatherSettingChanged(object sender, RoutedEventArgs e)
    {
        if (_initializing) return;
        _settings.AutoWeatherEnabled = AutoWeatherCheck.IsChecked == true;
        _settings.Save();
        _weatherService.UpdateSchedule();
    }

    private void OnCityChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        if (_initializing) return;
        _settings.WeatherLocation = CityBox.Text;
        _settings.Save();
    }

    private async void OnCheckWeatherClicked(object sender, RoutedEventArgs e)
    {
        WeatherStatusText.Text = "Checking weather...";
        var (_, summary) = await _weatherService.CheckNowAsync();
        WeatherStatusText.Text = summary;
    }

    private void OnRollSnowballClicked(object sender, RoutedEventArgs e)
    {
        _overlayManager.SpawnSnowball();
    }

    private void OnStackSnowballsClicked(object sender, RoutedEventArgs e)
    {
        _overlayManager.TryStackSnowballs();
    }

    private void OnSummonSantaClicked(object sender, RoutedEventArgs e)
    {
        _overlayManager.SummonSanta();
    }

    private void OnBuildSnowmanClicked(object sender, RoutedEventArgs e)
    {
        _overlayManager.SpawnSnowman();
    }

    private void OnBuildStrongSnowmanClicked(object sender, RoutedEventArgs e)
    {
        _overlayManager.SpawnSnowman(1.55);
    }

    private void OnGingerbreadClicked(object sender, RoutedEventArgs e)
    {
        _overlayManager.SpawnGingerbreadMan();
    }

    private void OnClearSnowmenClicked(object sender, RoutedEventArgs e)
    {
        _overlayManager.ClearSnowmen();
    }

    private void OnClearClicked(object sender, RoutedEventArgs e)
    {
        _overlayManager.ClearPiles();
    }
}
