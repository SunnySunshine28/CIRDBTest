using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Core;
using Avalonia.Data.Core.Plugins;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using CIRDB.ViewModels;
using CIRDB.Views;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Linq;
using System.Net.Http;

namespace CIRDB
{
    public partial class App : Application
    {
        private MainWindowViewModel _viewModel;

        public override void Initialize()
        {
            AvaloniaXamlLoader.Load(this);
        }

        public override void OnFrameworkInitializationCompleted()
        {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                DisableAvaloniaDataAnnotationValidation();
                var mainWindow = new MainWindow();
                desktop.MainWindow = mainWindow;
                _viewModel = new MainWindowViewModel(mainWindow);
                mainWindow.DataContext = _viewModel;

                desktop.Exit += OnAppExit;
            }

            base.OnFrameworkInitializationCompleted();
        }

        private void DisableAvaloniaDataAnnotationValidation()
        {
            // Get an array of plugins to remove
            var dataValidationPluginsToRemove =
                BindingPlugins.DataValidators.OfType<DataAnnotationsValidationPlugin>().ToArray();

            // remove each entry found
            foreach (var plugin in dataValidationPluginsToRemove)
            {
                BindingPlugins.DataValidators.Remove(plugin);
            }
        }

        private async void OnAppExit(object? sender, ControlledApplicationLifetimeExitEventArgs e)
        {
            if (_viewModel != null)
            {
                await _viewModel.OnApplicationShutdown();
            }
        }


    }
}