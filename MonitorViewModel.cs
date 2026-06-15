using System.ComponentModel;
using System.Windows;

namespace BrightnessControl;

public class MonitorViewModel : INotifyPropertyChanged
{
    private readonly MonitorInfo _monitor;
    private int _brightnessPercent;

    public MonitorViewModel(MonitorInfo monitor)
    {
        _monitor = monitor;
        _brightnessPercent = MonitorApi.GetBrightnessPercent(monitor);
    }

    public MonitorInfo Monitor => _monitor;

    public string DisplayName => _monitor.SupportsDdc
        ? $"{_monitor.Name} — {_monitor.DevicePath}"
        : $"{_monitor.Name} (no DDC)";

    public int BrightnessPercent
    {
        get => _brightnessPercent;
        set
        {
            if (_brightnessPercent == value) return;
            _brightnessPercent = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(BrightnessPercent)));
        }
    }

    public Visibility NoDdcVisibility => _monitor.SupportsDdc ? Visibility.Collapsed : Visibility.Visible;

    public event PropertyChangedEventHandler? PropertyChanged;
}
