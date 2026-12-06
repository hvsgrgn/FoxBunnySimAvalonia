using Avalonia.Media.Imaging;
using FoxBunnySimCore.Model;

namespace FoxBunnySimAvalonia.ViewModels;

//one field of the board: the view shows it as a tile with optional grass and an optional animal
public class CellViewModel : ViewModelBase
{
    //the tile animation of the neighbouring cells is shifted, so the animals do not move in sync
    private const int FrameStaggerX = 3;
    private const double HighLimit = 0.6;
    private const double MidLimit = 0.3;

    private readonly GameViewModel _owner;
    private bool _hasGrass;
    private Species _species = Species.None;
    private double _energyRatio;
    private int _animalId;
    private bool _isSelected;
    private double _spriteLeft;

    public CellViewModel(Position position, GameViewModel owner)
    {
        _owner = owner;
        Position = position;
        FrameOffset = position.X * FrameStaggerX + position.Y;

        ClickCommand = new RelayCommand(() => _owner.ClickCell(this));
    }

    public Position Position { get; }
    //the position of the animation of the animal on the cell
    public double SpriteLeft
    {
        get => _spriteLeft;
        private set => SetProperty(ref _spriteLeft, value);
    }

    private int FrameOffset { get; }

    //click on the cell: places the selected animal here, or follows the animal that is here
    public RelayCommand ClickCommand { get; }

    public bool HasGrass
    {
        get => _hasGrass;
        set => SetProperty(ref _hasGrass, value);
    }

    public Species Species => _species;
    public bool HasAnimal => _species != Species.None;
    public bool IsFox => _species == Species.Fox;

    //the animation of the animal on the cell
    public Bitmap SpriteSheet => IsFox ? FoxSheet : BunnySheet;

    public Bitmap GrassImage => GrassSheet;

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

    public bool IsEnergyMid => IsMid(_energyRatio);
    public bool IsEnergyLow => IsLow(_energyRatio);

    public int AnimalId => _animalId;

    //well fed / getting hungry / about to starve, the bars change color by it
    public static bool IsMid(double ratio) => ratio >= MidLimit && ratio < HighLimit;
    public static bool IsLow(double ratio) => ratio < MidLimit;

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }

    public void SetFrame(int frame)
    {
        SpriteLeft = SpriteLeftOf(frame + FrameOffset);
    }

    public void SetAnimal(AnimalStatus animal, bool isSelected)
    {
        if (SetProperty(ref _species, animal.Species, nameof(Species)))
        {
            OnPropertyChanged(nameof(HasAnimal));
            OnPropertyChanged(nameof(IsFox));
            OnPropertyChanged(nameof(SpriteSheet));
        }
        _animalId = animal.Id;
        EnergyRatio = animal.EnergyRatio;
        IsSelected = isSelected;
    }

    public void ClearAnimal()
    {
        if (SetProperty(ref _species, Species.None, nameof(Species)))
        {
            OnPropertyChanged(nameof(HasAnimal));
            OnPropertyChanged(nameof(IsFox));
            OnPropertyChanged(nameof(SpriteSheet));
        }
        _animalId = 0;
        EnergyRatio = 0;
        IsSelected = false;
    }
}
