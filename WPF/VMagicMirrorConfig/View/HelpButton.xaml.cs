using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Baku.VMagicMirrorConfig.View
{
    // DataContext に説明文を指定する。
    public partial class HelpButton : Button
    {
        public HelpButton() => InitializeComponent();

        private async void OnHelpButtonClicked(object sender, RoutedEventArgs e)
        {
            // ボタンクリック時に閉じるToolTipを、クリック操作でも確認できるよう開き直す
            await Task.Delay(16);
            if (ToolTip is ToolTip tooltip)
            {
                tooltip.PlacementTarget = this;
                tooltip.IsOpen = true;
            }
        }

        private void OnHelpButtonMouseLeave(object sender, MouseEventArgs e)
        {
            if (ToolTip is ToolTip tooltip)
            {
                tooltip.IsOpen = false;
            }
        }
    }
}
