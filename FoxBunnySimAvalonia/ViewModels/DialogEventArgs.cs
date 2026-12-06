using FoxBunnySimCore.Model;

namespace FoxBunnySimAvalonia.ViewModels;

//The view model asks the view to show a dialog. The view starts the dialog and puts the task of it into the
//event args, the view model waits for that task. (Dialogs of Avalonia are asynchronous.)

public class MessageEventArgs : EventArgs
{
    public MessageEventArgs(string title, string message, bool isError)
    {
        Title = title;
        Message = message;
        IsError = isError;
    }

    public string Title { get; }
    public string Message { get; }
    public bool IsError { get; }

    //finishes when the user closed the message
    public Task? Completion { get; set; }
}

public class ParametersEventArgs : EventArgs
{
    public ParametersEventArgs(SimulationParameters initial, bool isNewGame)
    {
        Initial = initial;
        IsNewGame = isNewGame;
    }

    public SimulationParameters Initial { get; }
    public bool IsNewGame { get; }

    //the chosen parameters, null if the dialog was cancelled
    public Task<SimulationParameters?>? Result { get; set; }
}

public class FileEventArgs : EventArgs
{
    public FileEventArgs(bool isSave)
    {
        IsSave = isSave;
    }

    public bool IsSave { get; }

    //the chosen path, null if the dialog was cancelled
    public Task<string?>? Result { get; set; }
}
