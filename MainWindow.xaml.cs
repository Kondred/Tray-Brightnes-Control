using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace BrightnessControl;

public partial class MainWindow : Window
{
    private List<MonitorViewModel> _viewModels = new();
    private bool _suppressMasterUpdate;
    private DispatcherTimer? _masterDebounce;
    private readonly Dictionary<MonitorViewModel, DispatcherTimer> _monitorDebounces = new();

    public MainWindow()
    {
        InitializeComponent();
        LoadMonitors();
    }

    public void LoadMonitors()
    {
        var monitors = MonitorApi.GetMonitors();
        _viewModels = monitors.Select(m => new MonitorViewModel(m)).ToList();
        MonitorList.ItemsSource = _viewModels;
        UpdateMasterSlider();
    }

    private void UpdateMasterSlider()
    {
        if (_viewModels.Count == 0) return;
        _suppressMasterUpdate = true;
        int avg = (int)_viewModels.Average(vm => vm.BrightnessPercent);
        MasterSlider.Value = avg;
        MasterValueText.Text = $"{avg}%";
        _suppressMasterUpdate = false;
    }

    private void MasterSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_suppressMasterUpdate || MasterValueText == null) return;
        int percent = (int)e.NewValue;
        MasterValueText.Text = $"{percent}%";

        foreach (var vm in _viewModels)
            vm.BrightnessPercent = percent;

        _masterDebounce?.Stop();
        _masterDebounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(30) };
        _masterDebounce.Tick += (_, _) =>
        {
            _masterDebounce.Stop();
            Task.Run(() =>
            {
                foreach (var vm in _viewModels)
                {
                    int val = MonitorApi.PercentToValue(vm.Monitor, vm.BrightnessPercent);
                    MonitorApi.SetBrightness(vm.Monitor, val);
                }
            });
        };
        _masterDebounce.Start();
    }

    private void MonitorSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (sender is not Slider slider || slider.Tag is not MonitorViewModel vm) return;
        int percent = (int)e.NewValue;

        if (_monitorDebounces.TryGetValue(vm, out var timer))
            timer.Stop();

        var debounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(30) };
        _monitorDebounces[vm] = debounce;
        debounce.Tick += (_, _) =>
        {
            debounce.Stop();
            int val = MonitorApi.PercentToValue(vm.Monitor, percent);
            Task.Run(() => MonitorApi.SetBrightness(vm.Monitor, val));
        };
        debounce.Start();
        UpdateMasterSlider();
    }

    private void PresetButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button btn || btn.Tag is not string tag) return;
        int percent = int.Parse(tag);

        _suppressMasterUpdate = true;
        MasterSlider.Value = percent;
        MasterValueText.Text = $"{percent}%";
        _suppressMasterUpdate = false;

        foreach (var vm in _viewModels)
            vm.BrightnessPercent = percent;

        Task.Run(() =>
        {
            foreach (var vm in _viewModels)
            {
                int val = MonitorApi.PercentToValue(vm.Monitor, percent);
                MonitorApi.SetBrightness(vm.Monitor, val);
            }
        });
    }

    private void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        MonitorApi.Cleanup(_viewModels.Select(vm => vm.Monitor));
        LoadMonitors();
    }

    private void Window_Deactivated(object sender, EventArgs e)
    {
        Hide();
    }

    public void ShowAtTray()
    {
        var workArea = SystemParameters.WorkArea;
        Left = workArea.Right - Width - 8;
        Top = workArea.Bottom - ActualHeight - 8;
        Show();
        Activate();
    }

    protected override void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);
        var workArea = SystemParameters.WorkArea;
        Left = workArea.Right - Width - 8;
        Top = workArea.Bottom - ActualHeight - 8;
    }
}
