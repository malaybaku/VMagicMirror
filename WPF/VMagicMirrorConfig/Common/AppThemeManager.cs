using MaterialDesignThemes.Wpf;
using Microsoft.Win32;
using System;
using System.ComponentModel;
using System.Windows;
using ThemeManager = ControlzEx.Theming.ThemeManager;

namespace Baku.VMagicMirrorConfig
{
    internal sealed class AppThemeManager : IDisposable
    {
        private readonly Application _app;
        private readonly RProperty<AppAppearance> _appearance;
        private readonly PaletteHelper _palette = new();
        private readonly ResourceDictionary _darkColors = new()
        {
            Source = new Uri("/VMagicMirrorConfig;component/Resources/Themes/Dark.xaml", UriKind.Relative),
        };
        private BaseTheme? _appliedTheme;

        public AppThemeManager(Application app, RProperty<AppAppearance> appearance)
        {
            _app = app;
            _appearance = appearance;
            Apply();
            _appearance.PropertyChanged += OnAppearanceChanged;
            SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
        }

        public void Dispose()
        {
            _appearance.PropertyChanged -= OnAppearanceChanged;
            SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
        }

        private void OnAppearanceChanged(object? sender, PropertyChangedEventArgs e) => Apply();

        private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            _app.Dispatcher.InvokeAsync(() =>
            {
                if (_appearance.Value == AppAppearance.System)
                {
                    Apply();
                }
            });
        }

        internal static BaseTheme ResolveBaseTheme(AppAppearance appearance, Func<BaseTheme?> getSystemTheme)
            => appearance switch
            {
                AppAppearance.Light => BaseTheme.Light,
                AppAppearance.Dark => BaseTheme.Dark,
                _ => getSystemTheme() ?? BaseTheme.Light,
            };

        private void Apply()
        {
            var baseTheme = ResolveBaseTheme(_appearance.Value, Theme.GetSystemTheme);
            if (_appliedTheme == baseTheme)
            {
                return;
            }

            var dark = baseTheme == BaseTheme.Dark;
            ThemeManager.Current.ChangeTheme(_app, dark ? "Dark.Blue" : "Light.Blue");
            var theme = _palette.GetTheme();
            theme.SetBaseTheme(baseTheme);
            _palette.SetTheme(theme);

            // 先頭の言語辞書はそのままに、ライトの配色にダーク用の色を重ねる。
            var resources = _app.Resources;
            if (dark)
            {
                resources.MergedDictionaries.Add(_darkColors);
            }
            else
            {
                resources.MergedDictionaries.Remove(_darkColors);
            }

            // Dragablz の旧キー。SetTheme でブラシ自体が入れ替わるので毎回参照を更新する。
            resources["PrimaryHueMidBrush"] = resources["AccentForeground"];
            resources["MaterialDesignColumnHeader"] = resources["MaterialDesign.Brush.Header.Foreground"];
            resources["MaterialDesignBody"] = resources["MaterialDesign.Brush.Foreground"];
            resources["MaterialDesignPaper"] = resources["MaterialDesign.Brush.Background"];
            _appliedTheme = baseTheme;
        }
    }
}
