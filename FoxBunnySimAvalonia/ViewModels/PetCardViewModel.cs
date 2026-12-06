using Avalonia.Media.Imaging;
using FoxBunnySimCore.Model;

namespace FoxBunnySimAvalonia.ViewModels;

//a followed animal in the side panel
public class PetCardViewModel : ViewModelBase
{
    private const string EnergyFormat = "0.#";

    private double _energy;
    private double _threshold;
    private double _energyRatio;
    private double _spriteLeft;

    public PetCardViewModel(int animalId, string name, Species species,
        Action<PetCardViewModel> unselect, Action<PetCardViewModel> remove)
    {
        AnimalId = animalId;
        Name = name;
        IsFox = species == Species.Fox;
        UnselectCommand = new RelayCommand(() => unselect(this));
        RemoveCommand = new RelayCommand(() => remove(this));
    }

    public int AnimalId { get; }
    public string Name { get; }
    public bool IsFox { get; }
    public Bitmap SpriteSheet => IsFox ? FoxSheet : BunnySheet;

    public double SpriteLeft
    {
        get => _spriteLeft;
        private set => SetProperty(ref _spriteLeft, value);
    }

    public RelayCommand UnselectCommand { get; }
    public RelayCommand RemoveCommand { get; }

    public double EnergyRatio
    {
        get => _energyRatio;
        private set
        {
            if (SetProperty(ref _energyRatio, value))
            {
                OnPropertyChanged(nameof(IsEnergyMid));
                OnPropertyChanged(nameof(IsEnergyLow));
            }
        }
    }

    public bool IsEnergyMid => CellViewModel.IsMid(_energyRatio);
    public bool IsEnergyLow => CellViewModel.IsLow(_energyRatio);

    public string EnergyText => "Energy " + _energy.ToString(EnergyFormat) + " / " + _threshold.ToString(EnergyFormat);

    public void SetFrame(int frame)
    {
        SpriteLeft = SpriteLeftOf(frame + AnimalId);
    }

    public void Update(AnimalStatus status)
    {
        _energy = status.Energy;
        _threshold = status.Threshold;
        EnergyRatio = status.EnergyRatio;
        OnPropertyChanged(nameof(EnergyText));
    }
}
