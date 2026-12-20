using Baku.VMagicMirrorConfig.ViewModel;
using MahApps.Metro.Controls;
using System;
using System.ComponentModel;
using System.Windows;

namespace Baku.VMagicMirrorConfig.View
{
    public partial class MainWindow : MetroWindow
    {
        public MainWindow()
        {
            InitializeComponent();

            if (DesignerProperties.GetIsInDesignMode(this))
            {
                return;
            }

            Guide.Attach(this);
            if (DataContext is MainWindowViewModel { ShowGuideOnStartup: true } vm)
            {
                vm.StartupCompleted += StartFirstRunGuide;
            }

            if (ModelResolver.Instance.Resolve<PreferenceSettingModel>().MinimizeOnLaunch.Value)
            {
                WindowState = WindowState.Minimized;
            }
        }

        private void StartFirstRunGuide() => StartGuide(confirmLanguage: true);

        private void OnShowGuide(object sender, RoutedEventArgs e) => StartGuide(confirmLanguage: false);

        private void StartGuide(bool confirmLanguage)
        {
            // A manual launch during startup supersedes the first-run prompt.
            if (DataContext is MainWindowViewModel vm) vm.StartupCompleted -= StartFirstRunGuide;
            Guide.Start(confirmLanguage);
        }

        protected override void OnContentRendered(EventArgs e)
        {
            base.OnContentRendered(e);
            (DataContext as IWindowViewModel)?.Initialize();
            (Application.Current as App)?.RaiseWindowInitialized();
        }

        protected override void OnClosed(EventArgs e)
        {
            Guide.Stop();
            base.OnClosed(e);
            (DataContext as IDisposable)?.Dispose();
        }
    }
}
