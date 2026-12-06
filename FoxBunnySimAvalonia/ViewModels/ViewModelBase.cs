using Avalonia.Media.Imaging;
using Avalonia.Platform;
using CommunityToolkit.Mvvm.ComponentModel;

namespace FoxBunnySimAvalonia.ViewModels;

/// <summary>
/// Common base of the view models, the property change notification comes from the MVVM Toolkit.
/// </summary>
public abstract class ViewModelBase : ObservableObject
{
    //The animations are "sprite sheets" (Assets folder): the frames next to each other in one image. The view shows the
    //sheet in a clipped canvas of SpriteSize x SpriteSize, and the view model moves the sheet to the left (SpriteLeft).
    //The numbers have to match the sizes in the axaml and the images in the Assets folder.
    protected const int SpriteSize = 40;
    protected const int SpriteFrames = 24;

    //the images are loaded once and shared by every view model that shows them
    protected static Bitmap BunnySheet { get; } = LoadImage("bunny.png");
    protected static Bitmap FoxSheet { get; } = LoadImage("fox.png");
    protected static Bitmap GrassSheet { get; } = LoadImage("grass.png");

    private static Bitmap LoadImage(string asset)
    {
        return new Bitmap(AssetLoader.Open(new Uri("avares://FoxBunnySimAvalonia/Assets/" + asset)));
    }

    protected static double SpriteLeftOf(int frame)
    {
        int index = ((frame % SpriteFrames) + SpriteFrames) % SpriteFrames;
        return -index * SpriteSize;
    }
}
