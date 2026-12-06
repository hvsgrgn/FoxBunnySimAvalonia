using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using FoxBunnySimCore.Model;
using FoxBunnySimAvalonia.ViewModels;
using FoxBunnySimAvalonia.Views;
using MsBox.Avalonia;
using MsBox.Avalonia.Enums;

namespace FoxBunnySimAvalonia;

public partial class App : Application
{
    private Window? _mainWindow;
    private GameViewModel? _viewModel;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    //the App creates the view model and the window and answers the dialog requests of the view model
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            _viewModel = new GameViewModel();
            _viewModel.MessageRequested += OnMessageRequested;
            _viewModel.ParametersRequested += OnParametersRequested;
            _viewModel.FileRequested += OnFileRequested;
            _viewModel.ExitRequested += (sender, e) => desktop.Shutdown();

            _mainWindow = new MainWindow { DataContext = _viewModel };
            //the first dialog needs the window on the screen, so it waits until the window is open
            _mainWindow.Opened += async (sender, e) => await _viewModel.PromptNewGameAsync();

            desktop.MainWindow = _mainWindow;
            desktop.Exit += (sender, e) => _viewModel.Dispose();
        }

        base.OnFrameworkInitializationCompleted();
    }

    #region Dialogs

    private void OnMessageRequested(object? sender, MessageEventArgs e)
    {
        Icon icon = e.IsError ? Icon.Error : Icon.Info;
        var messageBox = MessageBoxManager.GetMessageBoxStandard(e.Title, e.Message, ButtonEnum.Ok, icon);
        e.Completion = messageBox.ShowWindowDialogAsync(_mainWindow);
    }

    private void OnParametersRequested(object? sender, ParametersEventArgs e)
    {
        e.Result = ShowParametersAsync(e);
    }

    private async Task<SimulationParameters?> ShowParametersAsync(ParametersEventArgs e)
    {
        ParametersViewModel viewModel = new ParametersViewModel(e.Initial, e.IsNewGame);
        ParametersWindow dialog = new ParametersWindow { DataContext = viewModel };
        viewModel.CloseRequested += (sender, accepted) => dialog.Close(accepted);

        bool accepted = await dialog.ShowDialog<bool>(_mainWindow!);
        return accepted ? viewModel.Result : null;
    }

    private void OnFileRequested(object? sender, FileEventArgs e)
    {
        e.Result = PickFileAsync(e.IsSave);
    }

    private async Task<string?> PickFileAsync(bool isSave)
    {
        FilePickerFileType simFiles = new FilePickerFileType("Simulation files") { Patterns = new[] { "*.sim" } };
        IStorageProvider storage = _mainWindow!.StorageProvider;

        if (isSave)
        {
            IStorageFile? file = await storage.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Save simulation",
                DefaultExtension = "sim",
                FileTypeChoices = new[] { simFiles }
            });
            return file?.TryGetLocalPath();
        }

        IReadOnlyList<IStorageFile> files = await storage.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Open simulation",
            AllowMultiple = false,
            FileTypeFilter = new[] { simFiles }
        });
        return files.Count > 0 ? files[0].TryGetLocalPath() : null;
    }

    #endregion
}
