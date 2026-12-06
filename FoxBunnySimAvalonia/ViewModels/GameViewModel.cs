using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using FoxBunnySimCore.Model;

namespace FoxBunnySimAvalonia.ViewModels;

public class GameViewModel : ViewModelBase, IDisposable
{
    #region Constants

    public const string WindowTitle = "Fox and bunny simulation";
    public const string HintText = "Select a bunny or a fox, then click an empty tile to add one   |   Click an animal to follow it in the side panel   |   The simulation pauses while you add or remove";

    private const int AnimationIntervalMs = 100;

    //the chart is drawn on a canvas of this logical size, the view stretches it
    private const double ChartWidth = 400;
    private const double ChartHeight = 200;
    private const string EmptyPath = "M 0,0";

    private static readonly string[] PetNames =
    {
        "Biscuit", "Clover", "Pepper", "Maple", "Nutmeg", "Willow", "Bramble", "Juniper", "Pip", "Thistle",
        "Hazel", "Acorn", "Poppy", "Rusty", "Ember", "Sage", "Misty", "Fennel", "Basil", "Ziggy"
    };

    #endregion

    #region Fields

    private readonly Random _random = new Random();

    private GameModel? _model;
    private SimulationParameters _newGameDefaults = new SimulationParameters();
    private bool _gameOver;
    private bool _busy;
    private GameModel? _interactionModel;
    private bool _resumeAfterInteraction;
    //the species selected in the palette, null if none: then a click on a tile follows the animal on it
    private Species? _placing;

    private ObservableCollection<CellViewModel> _cells = new ObservableCollection<CellViewModel>();
    private int _boardSize = 1;
    private string _statusText = "No simulation loaded";
    private string _bunnyText = "";
    private string _foxText = "";
    private string _runText = "Start";
    private bool _isEditingEnabled;
    private int _frame;
    private double _bunnySpriteLeft;
    private double _foxSpriteLeft;
    private string _bunnyPath = EmptyPath;
    private string _foxPath = EmptyPath;
    private IReadOnlyList<string> _chartLabels = Array.Empty<string>();
    private string _chartStepText = "";
    private readonly DispatcherTimer _animationTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(AnimationIntervalMs) };

    #endregion

    #region Events

    //the view answers these: it shows the message / the parameters dialog / closes the window
    public event EventHandler<MessageEventArgs>? MessageRequested;
    public event EventHandler<ParametersEventArgs>? ParametersRequested;
    public event EventHandler<FileEventArgs>? FileRequested;
    public event EventHandler? ExitRequested;

    #endregion

    #region Construction

    public GameViewModel()
    {
        NewGameCommand = new RelayCommand(OnNewGame, () => !_busy);
        ChangeParametersCommand = new RelayCommand(OnChangeParameters, () => _isEditingEnabled);
        ExitCommand = new RelayCommand(() => ExitRequested?.Invoke(this, EventArgs.Empty));
        RunCommand = new RelayCommand(OnRun, () => _isEditingEnabled);
        StepCommand = new RelayCommand(OnStep, () => _isEditingEnabled && _model != null && !_model.IsTimerRunning);
        LoadCommand = new RelayCommand(OnLoad, () => !_busy);
        SaveCommand = new RelayCommand(OnSave, () => _isEditingEnabled);
        SelectBunnyCommand = new RelayCommand(() => OnSelectSpecies(Species.Bunny), () => _isEditingEnabled);
        SelectFoxCommand = new RelayCommand(() => OnSelectSpecies(Species.Fox), () => _isEditingEnabled);

        UpdateStatus();
        UpdateControls();

        _animationTimer.Tick += OnAnimationTick;
        _animationTimer.Start();
    }

    #endregion

    #region Properties for the view

    public ObservableCollection<PetCardViewModel> PetCards { get; } = new ObservableCollection<PetCardViewModel>();

    public ObservableCollection<CellViewModel> Cells
    {
        get => _cells;
        private set => SetProperty(ref _cells, value);
    }

    public int BoardSize
    {
        get => _boardSize;
        private set => SetProperty(ref _boardSize, value);
    }

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public string BunnyText
    {
        get => _bunnyText;
        private set => SetProperty(ref _bunnyText, value);
    }

    public string FoxText
    {
        get => _foxText;
        private set => SetProperty(ref _foxText, value);
    }

    //Start / Pause / Resume
    public string RunText
    {
        get => _runText;
        private set => SetProperty(ref _runText, value);
    }

    //false while there is no game, the game is over or a file operation is running
    public bool IsEditingEnabled
    {
        get => _isEditingEnabled;
        private set => SetProperty(ref _isEditingEnabled, value);
    }

    public bool IsPlacingBunny => _placing == Species.Bunny;
    public bool IsPlacingFox => _placing == Species.Fox;

    public bool ShowPetHint => _model != null && PetCards.Count == 0;

    //the animations in the palette
    public Bitmap BunnySpriteSheet => BunnySheet;
    public Bitmap FoxSpriteSheet => FoxSheet;

    public double BunnySpriteLeft
    {
        get => _bunnySpriteLeft;
        private set => SetProperty(ref _bunnySpriteLeft, value);
    }

    public double FoxSpriteLeft
    {
        get => _foxSpriteLeft;
        private set => SetProperty(ref _foxSpriteLeft, value);
    }

    //the chart: two lines (in the geometry mini language of Avalonia), the labels of the vertical axis from the top and
    //the current step
    public string BunnyPath
    {
        get => _bunnyPath;
        private set => SetProperty(ref _bunnyPath, value);
    }

    public string FoxPath
    {
        get => _foxPath;
        private set => SetProperty(ref _foxPath, value);
    }

    public IReadOnlyList<string> ChartLabels
    {
        get => _chartLabels;
        private set => SetProperty(ref _chartLabels, value);
    }

    public string ChartStepText
    {
        get => _chartStepText;
        private set => SetProperty(ref _chartStepText, value);
    }

    #endregion

    #region Commands

    public RelayCommand NewGameCommand { get; }
    public RelayCommand ChangeParametersCommand { get; }
    public RelayCommand ExitCommand { get; }
    public RelayCommand RunCommand { get; }
    public RelayCommand StepCommand { get; }
    public RelayCommand LoadCommand { get; }
    public RelayCommand SaveCommand { get; }

    //select (or deselect) the species to add to the board
    public RelayCommand SelectBunnyCommand { get; }
    public RelayCommand SelectFoxCommand { get; }

    #endregion

    #region State

    private void SetModel(GameModel model)
    {
        DisposeModel();

        _model = model;
        _model.GameAdvanced += OnGameAdvanced;
        _model.GameOver += OnGameOver;

        _gameOver = false;
        _placing = null;
        _interactionModel = null;
        RaisePlacingChanged();
        PetCards.Clear();
        BoardSize = model.GameBoardSize;
        Cells = CreateCells(model.GameBoardSize);
        UpdateChart();
        RefreshBoard();
        UpdateStatus();
        UpdateControls();
        OnPropertyChanged(nameof(ShowPetHint));
    }

    private ObservableCollection<CellViewModel> CreateCells(int size)
    {
        List<CellViewModel> cells = new List<CellViewModel>(size * size);
        //row by row, the board panel fills its grid in this order
        for (int x = 0; x < size; x++)
        {
            for (int y = 0; y < size; y++)
                cells.Add(new CellViewModel(new Position(x, y), this));
        }
        return new ObservableCollection<CellViewModel>(cells);
    }

    private void DisposeModel()
    {
        if (_model == null)
            return;

        _model.GameAdvanced -= OnGameAdvanced;
        _model.GameOver -= OnGameOver;
        _model.Dispose();
        _model = null;
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        UpdateControls();
    }

    private void UpdateControls()
    {
        bool running = _model != null && _model.IsTimerRunning;

        RunText = running ? "Pause" : _model != null && _model.GameTime > 0 ? "Resume" : "Start";
        IsEditingEnabled = _model != null && !_gameOver && !_busy;

        NewGameCommand.RaiseCanExecuteChanged();
        ChangeParametersCommand.RaiseCanExecuteChanged();
        RunCommand.RaiseCanExecuteChanged();
        StepCommand.RaiseCanExecuteChanged();
        LoadCommand.RaiseCanExecuteChanged();
        SaveCommand.RaiseCanExecuteChanged();
        SelectBunnyCommand.RaiseCanExecuteChanged();
        SelectFoxCommand.RaiseCanExecuteChanged();
    }

    private void UpdateStatus()
    {
        if (_model == null)
        {
            StatusText = "No simulation loaded";
            BunnyText = "";
            FoxText = "";
            return;
        }

        Population current = _model.History[_model.History.Count - 1];
        StatusText = "Step " + _model.GameTime;
        BunnyText = "Bunnies " + current.Bunnies;
        FoxText = "Foxes " + current.Foxes;
    }

    private void RefreshView()
    {
        RefreshPets();
        RefreshBoard();
        UpdateChart();
        UpdateStatus();
    }

    //asks the model for what is on the board and hands it to the cells
    private void RefreshBoard()
    {
        if (_model == null)
            return;

        Dictionary<Position, AnimalStatus> animals = _model.GetAnimalStatuses().ToDictionary(animal => animal.Pos);
        HashSet<int> selected = new HashSet<int>(PetCards.Select(card => card.AnimalId));

        foreach (CellViewModel cell in Cells)
        {
            cell.HasGrass = _model.IsGrassAt(cell.Position);
            if (animals.TryGetValue(cell.Position, out AnimalStatus animal))
                cell.SetAnimal(animal, selected.Contains(animal.Id));
            else
                cell.ClearAnimal();
        }
    }

    #region Animation and chart

    //the next frame of every animation that is on the screen
    private void OnAnimationTick(object? sender, EventArgs e)
    {
        _frame++;
        BunnySpriteLeft = SpriteLeftOf(_frame);
        FoxSpriteLeft = SpriteLeftOf(_frame);

        foreach (CellViewModel cell in Cells)
        {
            if (cell.HasAnimal)
                cell.SetFrame(_frame);
        }
        foreach (PetCardViewModel card in PetCards)
            card.SetFrame(_frame);
    }

    //turns the history of the populations into the lines of the chart
    private void UpdateChart()
    {
        if (_model == null)
        {
            BunnyPath = EmptyPath;
            FoxPath = EmptyPath;
            ChartLabels = Array.Empty<string>();
            ChartStepText = "";
            return;
        }

        IReadOnlyList<Population> history = _model.History;
        int max = 1;
        foreach (Population population in history)
            max = Math.Max(max, Math.Max(population.Bunnies, population.Foxes));

        BunnyPath = BuildPath(history, max, population => population.Bunnies);
        FoxPath = BuildPath(history, max, population => population.Foxes);
        ChartLabels = Enumerable.Range(0, 5).Select(i => (max * (4 - i) / 4).ToString()).ToList();
        ChartStepText = "Step " + Math.Max(history.Count - 1, 0);
    }

    private static string BuildPath(IReadOnlyList<Population> history, int max, Func<Population, int> value)
    {
        int count = history.Count;
        if (count < 2)
            return EmptyPath;

        StringBuilder path = new StringBuilder();
        for (int i = 0; i < count; i++)
        {
            double x = ChartWidth * i / (count - 1);
            double y = ChartHeight - ChartHeight * value(history[i]) / max;
            path.Append(i == 0 ? "M " : " L ")
                .Append(x.ToString("0.##", CultureInfo.InvariantCulture)).Append(',')
                .Append(y.ToString("0.##", CultureInfo.InvariantCulture));
        }
        return path.ToString();
    }

    #endregion

    //the model ticks on a timer thread, this is how we get back to the UI thread
    private static void RunOnUiThread(Action action)
    {
        Dispatcher.UIThread.Post(action);
    }

    #endregion

    #region Pausing for dialogs and interactions

    private bool PauseForDialog()
    {
        if (_model == null || !_model.IsTimerRunning)
            return false;

        _model.PauseGame();
        UpdateControls();
        return true;
    }

    private void ResumeAfterDialog(bool wasRunning, GameModel? modelBefore)
    {
        if (wasRunning && _model != null && _model == modelBefore && !_gameOver && !_model.IsGameOver)
            _model.ResumeGame();
        UpdateControls();
    }

    private bool BeginInteraction()
    {
        if (_model == null || _gameOver || _busy || _interactionModel != null)
            return false;

        _interactionModel = _model;
        _resumeAfterInteraction = PauseForDialog();
        return true;
    }

    private void EndInteraction()
    {
        if (_interactionModel == null)
            return;

        GameModel model = _interactionModel;
        _interactionModel = null;
        ResumeAfterDialog(_resumeAfterInteraction, model);
    }

    #endregion

    #region Game menu

    //the first thing the application does: ask for the parameters of a new game
    public async Task PromptNewGameAsync()
    {
        SimulationParameters? parameters = await AskParametersAsync(_newGameDefaults, true);
        if (parameters == null)
            return;

        _newGameDefaults = parameters;
        SetModel(GameModel.CreateNew(parameters));
    }

    private async void OnNewGame()
    {
        CancelPlacement();
        GameModel? before = _model;
        bool wasRunning = PauseForDialog();
        await PromptNewGameAsync();
        ResumeAfterDialog(wasRunning, before);
    }

    private async void OnChangeParameters()
    {
        if (_model == null)
            return;

        CancelPlacement();

        GameModel? before = _model;
        bool wasRunning = PauseForDialog();
        SimulationParameters? parameters = await AskParametersAsync(_model.GetParameters(), false);
        if (parameters != null)
            _model.ApplyParameters(parameters);
        ResumeAfterDialog(wasRunning, before);
    }

    #endregion

    #region Running the simulation

    private void OnRun()
    {
        if (_model == null)
            return;

        //leaving the placement resumes a simulation that was running before, that is what the user asked for
        bool wasPlacing = _placing != null;
        CancelPlacement();
        if (wasPlacing && _model.IsTimerRunning)
        {
            UpdateControls();
            return;
        }

        if (_model.IsTimerRunning)
            _model.PauseGame();
        else
            _model.ResumeGame();
        UpdateControls();
    }

    private void OnStep()
    {
        CancelPlacement();
        if (_model != null && !_model.IsTimerRunning)
            _model.Step(this, EventArgs.Empty);
    }

    private void OnGameAdvanced(object? sender, EventArgs e)
    {
        RunOnUiThread(() =>
        {
            if (sender == _model)
                RefreshView();
        });
    }

    private void OnGameOver(object? sender, EventArgs e)
    {
        RunOnUiThread(() =>
        {
            if (sender == _model)
                ShowGameOver();
        });
    }

    private async void ShowGameOver()
    {
        if (_model == null)
            return;

        _gameOver = true;
        CancelPlacement();
        RefreshView();
        UpdateControls();

        Population last = _model.History[_model.History.Count - 1];
        string who = last.Bunnies == 0 && last.Foxes == 0 ? "Both species" : last.Bunnies == 0 ? "The bunnies" : "The foxes";
        await ShowMessageAsync("Game over", who + " died out. Both species survived " + _model.GameTime + " steps.", false);
    }

    #endregion

    #region Dialogs

    private async Task<SimulationParameters?> AskParametersAsync(SimulationParameters initial, bool isNewGame)
    {
        ParametersEventArgs args = new ParametersEventArgs(initial, isNewGame);
        ParametersRequested?.Invoke(this, args);
        return args.Result == null ? null : await args.Result;
    }

    private async Task ShowMessageAsync(string title, string message, bool isError)
    {
        MessageEventArgs args = new MessageEventArgs(title, message, isError);
        MessageRequested?.Invoke(this, args);
        if (args.Completion != null)
            await args.Completion;
    }

    private async Task<string?> AskPathAsync(bool isSave)
    {
        FileEventArgs args = new FileEventArgs(isSave);
        FileRequested?.Invoke(this, args);
        return args.Result == null ? null : await args.Result;
    }

    #endregion

    #region Files

    private async void OnLoad()
    {
        CancelPlacement();
        GameModel? before = _model;
        bool wasRunning = PauseForDialog();
        try
        {
            string? path = await AskPathAsync(false);
            if (path == null)
                return;

            SetBusy(true);
            try
            {
                SetModel(await GameModel.LoadAsync(path));
            }
            catch (GameFileException ex)
            {
                await ShowMessageAsync("Loading failed", ex.Message, true);
            }
            finally
            {
                SetBusy(false);
            }
        }
        finally
        {
            ResumeAfterDialog(wasRunning, before);
        }
    }

    private async void OnSave()
    {
        if (_model == null)
            return;

        CancelPlacement();

        GameModel model = _model;
        bool wasRunning = PauseForDialog();
        try
        {
            string? path = await AskPathAsync(true);
            if (path == null)
                return;

            SetBusy(true);
            try
            {
                await model.SaveAsync(path);
            }
            catch (GameFileException ex)
            {
                await ShowMessageAsync("Saving failed", ex.Message, true);
            }
            finally
            {
                SetBusy(false);
            }
        }
        finally
        {
            ResumeAfterDialog(wasRunning, model);
        }
    }

    #endregion

    #region Adding, following and removing animals

    //click on the palette: select the species, or deselect it if it is selected already
    private void OnSelectSpecies(Species species)
    {
        if (_placing == species)
        {
            CancelPlacement();
            return;
        }

        //the first selection pauses the simulation
        if (_placing == null && !BeginInteraction())
            return;

        _placing = species;
        RaisePlacingChanged();
    }

    private void CancelPlacement()
    {
        if (_placing == null)
            return;

        _placing = null;
        EndInteraction();
        RaisePlacingChanged();
    }

    private void RaisePlacingChanged()
    {
        OnPropertyChanged(nameof(IsPlacingBunny));
        OnPropertyChanged(nameof(IsPlacingFox));
    }

    //click on a tile: add the selected animal if the tile is empty, otherwise follow the animal on it
    internal void ClickCell(CellViewModel cell)
    {
        if (_placing == null)
        {
            FollowAnimalAt(cell.Position);
            return;
        }

        if (_model != null && !cell.HasAnimal && _model.PlaceAnimal(cell.Position, _placing.Value))
            RefreshView();
    }

    internal void FollowAnimalAt(Position pos)
    {
        if (_model == null || _gameOver || _busy)
            return;

        AnimalStatus? animal = _model.FindAnimal(pos);
        if (animal == null || PetCards.Any(existing => existing.AnimalId == animal.Value.Id))
            return;

        PetCardViewModel card = new PetCardViewModel(animal.Value.Id, PickName(), animal.Value.Species, OnPetUnselect, OnPetRemove);
        card.Update(animal.Value);
        PetCards.Add(card);
        SelectionChanged();
    }

    private void RefreshPets()
    {
        if (_model == null || PetCards.Count == 0)
            return;

        bool removed = false;
        for (int i = PetCards.Count - 1; i >= 0; i--)
        {
            //null if the animal is not alive anymore
            AnimalStatus? status = _model.GetStatus(PetCards[i].AnimalId);
            if (status == null)
            {
                PetCards.RemoveAt(i);
                removed = true;
            }
            else
            {
                PetCards[i].Update(status.Value);
            }
        }

        if (removed)
            SelectionChanged();
    }

    private void OnPetUnselect(PetCardViewModel card)
    {
        PetCards.Remove(card);
        SelectionChanged();
    }

    private void OnPetRemove(PetCardViewModel card)
    {
        CancelPlacement();
        if (!BeginInteraction())
            return;

        if (_model != null && _model.RemoveAnimal(card.AnimalId))
            RefreshView();
        EndInteraction();
    }

    private void SelectionChanged()
    {
        HashSet<int> selected = new HashSet<int>(PetCards.Select(card => card.AnimalId));
        foreach (CellViewModel cell in Cells)
            cell.IsSelected = cell.HasAnimal && selected.Contains(cell.AnimalId);
        OnPropertyChanged(nameof(ShowPetHint));
    }

    private string PickName()
    {
        List<string> free = PetNames.Where(name => PetCards.All(card => card.Name != name)).ToList();
        IList<string> pool = free.Count > 0 ? free : PetNames;
        return pool[_random.Next(pool.Count)];
    }

    #endregion

    #region Closing

    public void Dispose()
    {
        _animationTimer.Stop();
        _animationTimer.Tick -= OnAnimationTick;
        DisposeModel();
    }

    #endregion
}
