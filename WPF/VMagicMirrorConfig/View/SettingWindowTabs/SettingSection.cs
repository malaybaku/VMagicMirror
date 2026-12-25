using MaterialDesignThemes.Wpf;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Baku.VMagicMirrorConfig.View
{
    /// <summary>詳細設定の開閉可能なセクション。Resources/SettingStyles.xaml と組み合わせて使う。</summary>
    public sealed class SettingSection : Expander
    {
        public static readonly DependencyProperty IconKindProperty = DependencyProperty.Register(
            nameof(IconKind), typeof(PackIconKind), typeof(SettingSection));

        public PackIconKind IconKind
        {
            get => (PackIconKind)GetValue(IconKindProperty);
            set => SetValue(IconKindProperty, value);
        }

        // null は有効化の操作を持たないセクション。開閉や子要素の IsEnabled とは独立している。
        public static readonly DependencyProperty IsFeatureEnabledProperty = DependencyProperty.Register(
            nameof(IsFeatureEnabled), typeof(bool?), typeof(SettingSection),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        public bool? IsFeatureEnabled
        {
            get => (bool?)GetValue(IsFeatureEnabledProperty);
            set => SetValue(IsFeatureEnabledProperty, value);
        }

        public static readonly DependencyProperty ResetCommandProperty = DependencyProperty.Register(
            nameof(ResetCommand), typeof(ICommand), typeof(SettingSection));

        public ICommand? ResetCommand
        {
            get => (ICommand?)GetValue(ResetCommandProperty);
            set => SetValue(ResetCommandProperty, value);
        }
    }
}
