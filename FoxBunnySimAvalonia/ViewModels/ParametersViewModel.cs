using FoxBunnySimCore.Model;

namespace FoxBunnySimAvalonia.ViewModels;

//the dialog for a new game (with board size and starting animals) or for changing the rules of a running one
public class ParametersViewModel : ViewModelBase
{
    private const double MaxBunnyFraction = 0.5;
    private const double MaxFoxFraction = 0.25;

    private readonly SimulationParameters _initial;
    private readonly SliderViewModel? _bunnyCount;
    private readonly SliderViewModel? _foxCount;
    private readonly SliderViewModel _grassGrowth;
    private readonly SliderViewModel _bunnyReprod;
    private readonly SliderViewModel _foxReprod;
    private readonly SliderViewModel _foodEnergy;
    private readonly SliderViewModel _energyLoss;
    private readonly SliderViewModel _interval;
    private int _selectedSizeIndex;

    //true: accepted, false: cancelled
    public event EventHandler<bool>? CloseRequested;

    public ParametersViewModel(SimulationParameters initial, bool isNewGame)
    {
        _initial = initial;
        Result = initial;
        IsNewGame = isNewGame;
        Title = isNewGame ? "New simulation" : "Parameters";

        List<SliderViewModel> sliders = new List<SliderViewModel>();
        if (isNewGame)
        {
            _selectedSizeIndex = Math.Max(0, Array.IndexOf(GameBoard.AllowedSizes, initial.BoardSize));
            int cells = initial.BoardSize * initial.BoardSize;
            _bunnyCount = new SliderViewModel("Starting bunnies", 1, MaxCount(cells, MaxBunnyFraction), 1, "0", initial.BunnyCount);
            _foxCount = new SliderViewModel("Starting foxes", 1, MaxCount(cells, MaxFoxFraction), 1, "0", initial.FoxCount);
            sliders.Add(_bunnyCount);
            sliders.Add(_foxCount);
        }

        SimulationRules rules = initial.Rules;
        _grassGrowth = new SliderViewModel("Grass regrowth chance", 0, 100, 0.01, "P0", rules.GrassGrowth);
        _bunnyReprod = new SliderViewModel("Bunny reproduction threshold", 4, 40, 1, "0", rules.BunnyReprod);
        _foxReprod = new SliderViewModel("Fox reproduction threshold", 4, 60, 1, "0", rules.FoxReprod);
        _foodEnergy = new SliderViewModel("Energy gained from food", 1, 20, 0.5, "0.0", rules.FoodEnergy);
        _energyLoss = new SliderViewModel("Energy lost per step", 1, 6, 0.5, "0.0", rules.EnergyLoss);
        _interval = new SliderViewModel("Step interval (higher = slower)", 1, 20, 50, "0' ms'", rules.Interval);
        sliders.AddRange(new[] { _grassGrowth, _bunnyReprod, _foxReprod, _foodEnergy, _energyLoss, _interval });
        Sliders = sliders;

        BoardSizeLabels = GameBoard.AllowedSizes.Select(size => size + " x " + size).ToList();

        OkCommand = new RelayCommand(OnOk);
        CancelCommand = new RelayCommand(() => CloseRequested?.Invoke(this, false));
    }

    public string Title { get; }
    public bool IsNewGame { get; }
    public IReadOnlyList<SliderViewModel> Sliders { get; }
    public IReadOnlyList<string> BoardSizeLabels { get; }

    public SimulationParameters Result { get; private set; }

    public RelayCommand OkCommand { get; }
    public RelayCommand CancelCommand { get; }

    public int SelectedSizeIndex
    {
        get => _selectedSizeIndex;
        set
        {
            //the list box gives -1 while its selection is being replaced
            if (value < 0 || !SetProperty(ref _selectedSizeIndex, value))
                return;

            //a smaller board has room for fewer animals
            int cells = SelectedBoardSize * SelectedBoardSize;
            if (_bunnyCount != null)
                _bunnyCount.Maximum = MaxCount(cells, MaxBunnyFraction);
            if (_foxCount != null)
                _foxCount.Maximum = MaxCount(cells, MaxFoxFraction);
        }
    }

    private int SelectedBoardSize =>
        !IsNewGame || _selectedSizeIndex < 0 ? _initial.BoardSize : GameBoard.AllowedSizes[_selectedSizeIndex];

    private static int MaxCount(int cells, double fraction) => Math.Max(1, (int)(cells * fraction));

    private void OnOk()
    {
        SimulationRules rules = new SimulationRules(
            Interval: _interval.Value,
            GrassGrowth: _grassGrowth.Value,
            BunnyReprod: _bunnyReprod.Value,
            FoxReprod: _foxReprod.Value,
            FoodEnergy: _foodEnergy.Value,
            EnergyLoss: _energyLoss.Value);

        Result = new SimulationParameters
        {
            BoardSize = SelectedBoardSize,
            BunnyCount = _bunnyCount == null ? _initial.BunnyCount : (int)_bunnyCount.Value,
            FoxCount = _foxCount == null ? _initial.FoxCount : (int)_foxCount.Value,
            Rules = rules
        };
        CloseRequested?.Invoke(this, true);
    }
}
