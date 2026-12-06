using Avalonia.Controls;

namespace FoxBunnySimAvalonia.Views;

//the dialog is bound to a ParametersViewModel, the App closes it when the view model asks for it
public partial class ParametersWindow : Window
{
    public ParametersWindow()
    {
        InitializeComponent();
    }
}
