using Baku.VMagicMirrorConfig.ViewModel;
using MahApps.Metro.Controls;
using System;
using System.ComponentModel;
using System.IO;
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
            if (!File.Exists(SpecialFilePath.PreferenceFilePath) && DataContext is MainWindowViewModel vm)
            {
                vm.StartupCompleted += StartGuide;
            }

            if (ModelResolver.Instance.Resolve<PreferenceSettingModel>().MinimizeOnLaunch.Value)
            {
                WindowState = WindowState.Minimized;
            }
        }

        private void StartGuide()
        {
            // A manual launch during startup supersedes the first-run prompt.
            if (DataContext is MainWindowViewModel vm) vm.StartupCompleted -= StartGuide;
            Guide.Start();
        }

        private void OnShowGuide(object sender, RoutedEventArgs e) => StartGuide();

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
