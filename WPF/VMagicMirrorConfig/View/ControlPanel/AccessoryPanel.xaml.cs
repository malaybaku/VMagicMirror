using System.Windows.Controls;

namespace Baku.VMagicMirrorConfig.View
{
    public partial class AccessoryPanel : UserControl
    {
        public AccessoryPanel()
        {
            InitializeComponent();
        }

        private void OnImportClick(object sender, System.Windows.RoutedEventArgs e)
        {
            var button = (Button)sender;
            button.ContextMenu.PlacementTarget = button;
            button.ContextMenu.IsOpen = true;
        }
    }
}
