using MarstekOverlay.Desktop.ViewModels;

using System.Windows;
using System.Windows.Media.Imaging;

namespace MarstekOverlay.Desktop.Views;

public partial class AboutWindow : Window
{
    private static readonly Uri AppIcon = new("pack://application:,,,/Assets/App.ico");

    public AboutWindow(AboutViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;

        // An image of an icon file shows its first frame, which is the smallest.
        Logo.Source = BitmapDecoder.Create(AppIcon, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames.MaxBy(frame => frame.PixelWidth);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        this.UseDarkTitleBar();
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
