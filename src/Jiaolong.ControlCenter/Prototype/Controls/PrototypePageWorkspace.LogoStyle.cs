using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Jiaolong_ControlCenter.Prototype.Controls;

public sealed partial class PrototypePageWorkspace
{
    private string appliedLogoStyle = "explore";
    private bool synchronizingLogoStyle;
    private string appliedTrayTheme = "dark";
    private bool synchronizingTrayTheme;

    private void RefreshLogoStyleSetting() => RenderLogoStyleSetting(preferences.Load().LogoStyle);
    private void RefreshTrayThemeSetting() => SyncTrayTheme(preferences.Load().TrayTheme);

    public void SyncTrayTheme(string theme)
    {
        if (SettingsTrayThemeSelector is null) return;
        string normalized = string.Equals(theme, "light", StringComparison.OrdinalIgnoreCase) ? "light" : "dark";
        appliedTrayTheme = normalized;
        synchronizingTrayTheme = true;
        try
        {
            SettingsTrayThemeSelector.SelectedIndex = normalized == "light" ? 1 : 0;
        }
        finally
        {
            synchronizingTrayTheme = false;
        }
    }

    private void OnSettingsTrayThemeChanged(object sender, SelectionChangedEventArgs args)
    {
        if (synchronizingTrayTheme || SettingsTrayThemeSelector.SelectedItem is not ComboBoxItem { Tag: string theme } || theme is not ("dark" or "light")) return;
        if (theme == appliedTrayTheme)
        {
            SyncTrayTheme(appliedTrayTheme);
            return;
        }
        string savedTheme;
        try
        {
            savedTheme = preferences.Update(current => current with { TrayTheme = theme }).TrayTheme;
        }
        catch (Exception)
        {
            SyncTrayTheme(appliedTrayTheme);
            SettingsStatusText.Text = "保存快捷控制台主题失败，请重试";
            SettingsStatusText.Visibility = Visibility.Visible;
            Jiaolong_ControlCenter.Services.StatusIslandHub.Show("保存快捷控制台主题失败，请重试", Jiaolong_ControlCenter.Services.StatusIslandTone.Warning, autoHide: true);
            return;
        }
        SyncTrayTheme(savedTheme);
        if (SettingsStatusText.Text == "保存快捷控制台主题失败，请重试") SettingsStatusText.Visibility = Visibility.Collapsed;
        TrayThemeChanged?.Invoke(savedTheme);
    }

    private void RenderLogoStyleSetting(string style)
    {
        appliedLogoStyle = style;
        synchronizingLogoStyle = true;
        try
        {
            SettingsLogoStyleSelector.SelectedIndex = style == "classic" ? 1 : 0;
        }
        finally
        {
            synchronizingLogoStyle = false;
        }
    }

    private void OnSettingsLogoStyleChanged(object sender, SelectionChangedEventArgs args)
    {
        if (synchronizingLogoStyle || SettingsLogoStyleSelector.SelectedItem is not ComboBoxItem { Tag: string style } || style is not ("explore" or "classic")) return;
        if (style == appliedLogoStyle)
        {
            RenderLogoStyleSetting(appliedLogoStyle);
            return;
        }
        string savedStyle;
        try
        {
            savedStyle = preferences.Update(current => current with { LogoStyle = style }).LogoStyle;
        }
        catch (Exception)
        {
            RenderLogoStyleSetting(appliedLogoStyle);
            SettingsStatusText.Text = "保存 Logo 样式失败，请重试";
            SettingsStatusText.Visibility = Visibility.Visible;
            return;
        }
        RenderLogoStyleSetting(savedStyle);
        if (SettingsStatusText.Text == "保存 Logo 样式失败，请重试") SettingsStatusText.Visibility = Visibility.Collapsed;
        LogoStyleChanged?.Invoke(savedStyle);
    }
}
