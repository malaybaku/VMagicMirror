using MahApps.Metro.Controls.Dialogs;

namespace Baku.VMagicMirrorConfig.View
{
    public partial class SaveLoadMetroDialog : BaseMetroDialog
    {
        public SaveLoadMetroDialog()
        {
            // MahApps checks the dialog's own settings when Unity requests the main window to close.
            DialogSettings.OwnerCanCloseWithDialog = true;
            InitializeComponent();
        }
    }
}
