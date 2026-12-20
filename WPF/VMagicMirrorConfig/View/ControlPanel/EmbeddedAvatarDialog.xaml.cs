using MahApps.Metro.Controls;
using MahApps.Metro.Controls.Dialogs;
using System.Windows;
using System.Windows.Documents;

namespace Baku.VMagicMirrorConfig.View
{
    public partial class EmbeddedAvatarDialog : BaseMetroDialog
    {
        private readonly MetroWindow _window;
        private bool _closing;
        public EmbeddedAvatarInfo? Selection { get; private set; }

        public EmbeddedAvatarDialog(MetroWindow window, EmbeddedAvatarInfo[] avatars)
            : base(window, new MetroDialogSettings { AnimateHide = false, OwnerCanCloseWithDialog = true })
        {
            InitializeComponent();
            _window = window;
            Avatars.ItemsSource = avatars;
            Loaded += (_, _) => CloseButton.Focus();
        }

        private void CloseClicked(object sender, RoutedEventArgs e) => Close(null);

        private void LoadClicked(object sender, RoutedEventArgs e)
            => Close(((FrameworkElement)sender).DataContext as EmbeddedAvatarInfo);

        private void SourceClicked(object sender, RoutedEventArgs e)
        {
            if (((Hyperlink)sender).DataContext is EmbeddedAvatarInfo { HasSource: true } avatar)
            {
                UrlNavigate.Open(avatar.SourceUrl);
            }
        }

        private async void Close(EmbeddedAvatarInfo? selection)
        {
            if (_closing) return;
            _closing = true;
            Selection = selection;
            await _window.HideMetroDialogAsync(this, DialogSettings);
        }
    }
}
