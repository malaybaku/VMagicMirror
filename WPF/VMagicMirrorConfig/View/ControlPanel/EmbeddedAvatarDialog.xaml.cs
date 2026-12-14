using MahApps.Metro.Controls;
using MahApps.Metro.Controls.Dialogs;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Input;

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
            Loaded += (_, _) =>
            {
                _window.PreviewKeyDown += OnWindowKeyDown;
                CloseButton.Focus();
            };
            Unloaded += (_, _) => _window.PreviewKeyDown -= OnWindowKeyDown;
        }

        private void OnWindowKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Escape) return;
            e.Handled = true;
            Close(null);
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
