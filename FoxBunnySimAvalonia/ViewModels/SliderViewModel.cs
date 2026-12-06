namespace FoxBunnySimAvalonia.ViewModels;

//one row of the parameters dialog: a slider over whole positions, the real value is position * step
public class SliderViewModel : ViewModelBase
{
    private readonly double _step;
    private readonly string _format;
    private double _position;
    private double _maximum;

    public SliderViewModel(string label, int minimum, int maximum, double step, string format, double value)
    {
        Label = label;
        Minimum = minimum;
        _maximum = maximum;
        _step = step;
        _format = format;
        _position = Math.Clamp(Math.Round(value / step), minimum, maximum);
    }

    public string Label { get; }
    public double Minimum { get; }

    public double Maximum
    {
        get => _maximum;
        set
        {
            if (!SetProperty(ref _maximum, value))
                return;

            if (_position > _maximum)
                Position = _maximum;
        }
    }

    public double Position
    {
        get => _position;
        set
        {
            if (SetProperty(ref _position, value))
            {
                OnPropertyChanged(nameof(Value));
                OnPropertyChanged(nameof(DisplayValue));
            }
        }
    }

    public double Value => Math.Round(_position * _step, 4);
    public string DisplayValue => Value.ToString(_format);
}
