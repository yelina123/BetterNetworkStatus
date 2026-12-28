using CommunityToolkit.Mvvm.ComponentModel;

namespace BetterNetworkStatus.Models.ComponentSettings;

/// <summary>
/// 网络检测模式。
/// 注意：枚举值会以数字形式保存在用户的组件配置中，修改时需保持与旧版本兼容。
/// 旧版本的 Auto(0) 会自然映射为 Tcp，Icmp(1) 会自然映射为 Ping，Http(2) 会在加载时归一化为 Tcp。
/// </summary>
public enum NetworkDetectMode
{
    /// <summary>TCP 连接测试（默认）：检测目标端口能否建立 TCP 连接。</summary>
    Tcp = 0,

    /// <summary>Ping 测试：ICMP 回显。</summary>
    Ping = 1
}

public enum SignalDisplayStyle
{
    BarsOnly,
    BarsWithNumber,
    NumberOnly
}

public partial class BetterNetworkStatusSettings : ObservableObject
{
    [ObservableProperty]
    private string _pingUrl = "https://www.baidu.com";

    [ObservableProperty]
    private NetworkDetectMode _detectMode = NetworkDetectMode.Tcp;

    [ObservableProperty]
    private int _refreshIntervalSeconds = 2;

    /// <summary>默认仅显示信号条，不显示延迟毫秒数；需要在设置中手动切换才会显示数字。</summary>
    [ObservableProperty]
    private SignalDisplayStyle _displayStyle = SignalDisplayStyle.BarsOnly;

    [ObservableProperty]
    private bool _useMonochrome = false;

    [ObservableProperty]
    private int _goodThresholdMs = 50;

    /// <summary>超过该值视为「较差」，其余为「一般」。</summary>
    [ObservableProperty]
    private int _badThresholdMs = 300;
}