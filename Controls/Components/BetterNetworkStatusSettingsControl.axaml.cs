using Avalonia.Interactivity;
using ClassIsland.Core.Abstractions.Controls;
using BetterNetworkStatus.Models.ComponentSettings;

namespace BetterNetworkStatus.Controls.Components;

public partial class BetterNetworkStatusSettingsControl : ComponentBase<BetterNetworkStatusSettings>
{
    public BetterNetworkStatusSettingsControl()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object? sender, RoutedEventArgs e)
    {
        if (Settings is null) return;

        // 兼容旧版本配置：Http / Auto 等旧枚举值归一化为当前支持的检测模式
        if (Settings.DetectMode != NetworkDetectMode.Tcp && Settings.DetectMode != NetworkDetectMode.Ping)
        {
            Settings.DetectMode = NetworkDetectMode.Tcp;
        }
    }
}
