using Avalonia.Media;
using Avalonia.Threading;
using ClassIsland.Core.Abstractions.Controls;
using ClassIsland.Core.Attributes;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using BetterNetworkStatus.Models.ComponentSettings;
using RoutedEventArgs = Avalonia.Interactivity.RoutedEventArgs;

namespace BetterNetworkStatus.Controls.Components;

[ComponentInfo(
    "28257767-8DEE-4F0B-8543-2527F837BF87",
    "迷你网络延迟",
    "\uEBE0",
    "用信号格小巧直观地显示网络延迟与连通状态"
)]
public partial class BetterNetworkStatusComponent : ComponentBase<BetterNetworkStatusSettings>, INotifyPropertyChanged
{
    private enum NetworkState
    {
        Unknown,
        Normal,
        Restricted,
        Offline
    }

    private const int ProbeTimeoutMs = 2000;
    private const string DefaultTarget = "https://www.baidu.com";

    private readonly DispatcherTimer _timer;
    private readonly SemaphoreSlim _checkSemaphore = new(1, 1);

    private static readonly IBrush InactiveBrush = new SolidColorBrush(Color.Parse("#80808080"));
    private static readonly IBrush ErrorBrush = new SolidColorBrush(Colors.Gray);
    private static readonly IBrush HollowStrokeBrush = new SolidColorBrush(Color.Parse("#9AA2AC"));
    private static readonly IBrush AmberBrush = new SolidColorBrush(Color.Parse("#FFB020"));
    private static readonly IBrush ExcellentBrush = new SolidColorBrush(Colors.LimeGreen);
    private static readonly IBrush NormalBrush = new SolidColorBrush(Colors.Orange);
    private static readonly IBrush PoorBrush = new SolidColorBrush(Colors.OrangeRed);
    private static readonly IBrush MonochromeBrush = new SolidColorBrush(Colors.White);

    private NetworkState _state = NetworkState.Unknown;
    private long _lastDelay;

    private IBrush _bar1Brush = InactiveBrush;
    private IBrush _bar2Brush = InactiveBrush;
    private IBrush _bar3Brush = InactiveBrush;
    private IBrush _signalBrush = ErrorBrush;
    private string _delayText = "--";
    private bool _showBars = true;
    private bool _showNumber;
    private bool _isRestricted;
    private bool _isOffline;

    public IBrush Bar1Brush
    {
        get => _bar1Brush;
        set { _bar1Brush = value; OnPropertyChanged(nameof(Bar1Brush)); }
    }

    public IBrush Bar2Brush
    {
        get => _bar2Brush;
        set { _bar2Brush = value; OnPropertyChanged(nameof(Bar2Brush)); }
    }

    public IBrush Bar3Brush
    {
        get => _bar3Brush;
        set { _bar3Brush = value; OnPropertyChanged(nameof(Bar3Brush)); }
    }

    /// <summary>信号条与数字使用的强调色（同时用于受限态的「!」徽标）。</summary>
    public IBrush SignalBrush
    {
        get => _signalBrush;
        set { _signalBrush = value; OnPropertyChanged(nameof(SignalBrush)); }
    }

    /// <summary>无网络时空心信号条的描边颜色。</summary>
    public IBrush HollowBrush => HollowStrokeBrush;

    public string DelayText
    {
        get => _delayText;
        set { _delayText = value; OnPropertyChanged(nameof(DelayText)); }
    }

    public bool ShowBars
    {
        get => _showBars;
        set
        {
            if (_showBars == value) return;
            _showBars = value;
            OnPropertyChanged(nameof(ShowBars));
            OnPropertyChanged(nameof(ShowSolidBars));
            OnPropertyChanged(nameof(ShowHollowBars));
        }
    }

    public bool ShowNumber
    {
        get => _showNumber;
        set
        {
            if (_showNumber == value) return;
            _showNumber = value;
            OnPropertyChanged(nameof(ShowNumber));
        }
    }

    /// <summary>正常 / 受限状态显示实心信号条。</summary>
    public bool ShowSolidBars => ShowBars && !IsOffline;

    /// <summary>无网络状态显示空心信号条。</summary>
    public bool ShowHollowBars => ShowBars && IsOffline;

    /// <summary>受限状态：TCP 不通但 Ping 通。</summary>
    public bool IsRestricted
    {
        get => _isRestricted;
        set
        {
            if (_isRestricted == value) return;
            _isRestricted = value;
            OnPropertyChanged(nameof(IsRestricted));
        }
    }

    public bool IsOffline
    {
        get => _isOffline;
        set
        {
            if (_isOffline == value) return;
            _isOffline = value;
            OnPropertyChanged(nameof(IsOffline));
            OnPropertyChanged(nameof(ShowSolidBars));
            OnPropertyChanged(nameof(ShowHollowBars));
        }
    }

    public new event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    public BetterNetworkStatusComponent()
    {
        InitializeComponent();

        _timer = new DispatcherTimer();
        _timer.Tick += OnTimerTicked;
    }

    private void Component_OnLoaded(object? sender, RoutedEventArgs e)
    {
        Settings.PropertyChanged += OnSettingsPropertyChanged;
        NormalizeDetectMode();
        RefreshVisuals();
        RestartTimer();
        _ = CheckNetworkStatusAsync();
    }

    private void Component_OnUnloaded(object? sender, RoutedEventArgs e)
    {
        Settings.PropertyChanged -= OnSettingsPropertyChanged;
        _timer.Stop();
    }

    /// <summary>旧版本保存的检测模式（如 Http）统一归一化为当前支持的枚举值。</summary>
    private void NormalizeDetectMode()
    {
        if (Settings is null) return;

        if (Settings.DetectMode != NetworkDetectMode.Tcp && Settings.DetectMode != NetworkDetectMode.Ping)
        {
            Settings.DetectMode = NetworkDetectMode.Tcp;
        }
    }

    private void OnSettingsPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(Settings.RefreshIntervalSeconds):
                RestartTimer();
                return;

            case nameof(Settings.DetectMode):
            case nameof(Settings.PingUrl):
                _ = CheckNetworkStatusAsync();
                return;

            case nameof(Settings.DisplayStyle):
            case nameof(Settings.UseMonochrome):
            case nameof(Settings.GoodThresholdMs):
            case nameof(Settings.BadThresholdMs):
                RefreshVisuals();
                return;
        }
    }

    private void RestartTimer()
    {
        _timer.Stop();
        var sec = Math.Clamp(Settings.RefreshIntervalSeconds, 1, 60);
        _timer.Interval = TimeSpan.FromSeconds(sec);
        _timer.Start();
    }

    private void OnTimerTicked(object? sender, EventArgs e)
    {
        _ = CheckNetworkStatusAsync();
    }

    private async Task CheckNetworkStatusAsync()
    {
        if (!await _checkSemaphore.WaitAsync(0))
        {
            return;
        }

        try
        {
            var target = string.IsNullOrWhiteSpace(Settings.PingUrl)
                ? DefaultTarget
                : Settings.PingUrl.Trim();
            var mode = Settings.DetectMode == NetworkDetectMode.Ping
                ? NetworkDetectMode.Ping
                : NetworkDetectMode.Tcp;

            if (mode == NetworkDetectMode.Tcp)
            {
                var tcp = await TryTcpConnectAsync(target);
                if (tcp.Success)
                {
                    SetStatus(NetworkState.Normal, tcp.Delay);
                    return;
                }

                // TCP 不通时补测 Ping：能 Ping 通说明只是 TCP 层受限
                var ping = await TryIcmpPingAsync(target);
                if (ping.Success)
                {
                    SetStatus(NetworkState.Restricted, ping.Delay);
                    return;
                }

                SetStatus(NetworkState.Offline, 0);
            }
            else
            {
                var ping = await TryIcmpPingAsync(target);
                if (ping.Success)
                {
                    SetStatus(NetworkState.Normal, ping.Delay);
                    return;
                }

                // ICMP 被屏蔽但 TCP 仍可用时，按正常显示（使用 TCP 延迟）
                var tcp = await TryTcpConnectAsync(target);
                if (tcp.Success)
                {
                    SetStatus(NetworkState.Normal, tcp.Delay);
                    return;
                }

                SetStatus(NetworkState.Offline, 0);
            }
        }
        catch
        {
            SetStatus(NetworkState.Offline, 0);
        }
        finally
        {
            _checkSemaphore.Release();
        }
    }

    private void SetStatus(NetworkState state, long delay)
    {
        _state = state;
        _lastDelay = delay;
        RefreshVisuals();
    }

    /// <summary>根据当前状态和设置刷新所有视觉属性。</summary>
    private void RefreshVisuals()
    {
        if (Settings is null) return;

        ShowBars = Settings.DisplayStyle != SignalDisplayStyle.NumberOnly;
        ShowNumber = Settings.DisplayStyle != SignalDisplayStyle.BarsOnly;

        var good = Math.Max(1, Settings.GoodThresholdMs);
        var bad = Math.Max(good, Settings.BadThresholdMs);

        switch (_state)
        {
            case NetworkState.Normal:
            {
                var level = GetLevel(_lastDelay, good, bad);
                var brush = Settings.UseMonochrome
                    ? MonochromeBrush
                    : level switch
                    {
                        3 => ExcellentBrush,
                        2 => NormalBrush,
                        _ => PoorBrush
                    };
                ApplyBars(level, brush);
                SignalBrush = brush;
                DelayText = $"{_lastDelay}ms";
                break;
            }
            case NetworkState.Restricted:
            {
                // 受限状态：用 Ping 延迟决定亮几格，但统一使用琥珀色 + 「!」徽标
                var level = GetLevel(_lastDelay, good, bad);
                ApplyBars(level, AmberBrush);
                SignalBrush = AmberBrush;
                DelayText = Settings.DisplayStyle == SignalDisplayStyle.NumberOnly
                    ? $"! {_lastDelay}ms"
                    : $"{_lastDelay}ms";
                break;
            }
            default:
            {
                ApplyBars(0, InactiveBrush);
                SignalBrush = ErrorBrush;
                DelayText = "--";
                break;
            }
        }

        IsRestricted = _state == NetworkState.Restricted;
        IsOffline = _state == NetworkState.Offline;
    }

    private static int GetLevel(long delay, int good, int bad)
    {
        if (delay < good) return 3;
        if (delay <= bad) return 2;
        return 1;
    }

    private void ApplyBars(int level, IBrush activeBrush)
    {
        Bar1Brush = level >= 1 ? activeBrush : InactiveBrush;
        Bar2Brush = level >= 2 ? activeBrush : InactiveBrush;
        Bar3Brush = level >= 3 ? activeBrush : InactiveBrush;
    }

    private async Task<ProbeResult> TryIcmpPingAsync(string target)
    {
        try
        {
            if (!TryParseTarget(target, out var host, out _))
            {
                return ProbeResult.Fail();
            }

            using var ping = new Ping();
            var reply = await ping.SendPingAsync(host, ProbeTimeoutMs);

            if (reply.Status == IPStatus.Success)
            {
                return ProbeResult.Ok(reply.RoundtripTime);
            }

            return ProbeResult.Fail();
        }
        catch
        {
            return ProbeResult.Fail();
        }
    }

    private async Task<ProbeResult> TryTcpConnectAsync(string target)
    {
        try
        {
            if (!TryParseTarget(target, out var host, out var port))
            {
                return ProbeResult.Fail();
            }

            using var client = new TcpClient();
            using var cts = new CancellationTokenSource(ProbeTimeoutMs);
            var stopwatch = Stopwatch.StartNew();
            await client.ConnectAsync(host, port, cts.Token);
            stopwatch.Stop();

            return ProbeResult.Ok(stopwatch.ElapsedMilliseconds);
        }
        catch
        {
            return ProbeResult.Fail();
        }
    }

    /// <summary>
    /// 解析检测目标：支持域名 / IP / host:port / 完整 URL。
    /// 未指定协议时默认 https（端口 443）；http 默认 80；显式端口优先。
    /// </summary>
    private static bool TryParseTarget(string target, out string host, out int port)
    {
        host = string.Empty;
        port = 443;

        target = target.Trim();
        if (target.Length == 0)
        {
            return false;
        }

        if (!target.Contains("://", StringComparison.Ordinal))
        {
            target = "https://" + target;
        }

        if (!Uri.TryCreate(target, UriKind.Absolute, out var uri) || string.IsNullOrWhiteSpace(uri.Host))
        {
            return false;
        }

        host = uri.DnsSafeHost;
        port = uri.Port > 0 ? uri.Port : 443;
        return true;
    }

    private sealed record ProbeResult(bool Success, long Delay)
    {
        public static ProbeResult Ok(long delay) => new(true, delay);
        public static ProbeResult Fail() => new(false, 0);
    }
}
