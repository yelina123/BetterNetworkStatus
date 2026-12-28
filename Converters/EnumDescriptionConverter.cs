using Avalonia.Data.Converters;
using System;
using System.Globalization;
using BetterNetworkStatus.Models.ComponentSettings;

namespace BetterNetworkStatus.Converters;

public class EnumDescriptionConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value switch
        {
            NetworkDetectMode.Tcp => "TCP 测试（默认）",
            NetworkDetectMode.Ping => "Ping 测试（ICMP）",
            SignalDisplayStyle.BarsOnly => "仅信号条（不显示延迟数字）",
            SignalDisplayStyle.BarsWithNumber => "信号条 + 延迟数字",
            SignalDisplayStyle.NumberOnly => "仅延迟数字",
            _ => value?.ToString() ?? string.Empty
        };
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}