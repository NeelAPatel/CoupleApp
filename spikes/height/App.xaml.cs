using Microsoft.UI.Xaml;
namespace HeightSpike;
public partial class App : Application
{
    private Panel? panel;
    private Controls? controls;
    public App() { InitializeComponent(); UnhandledException += (_, e) => System.IO.File.AppendAllText(System.IO.Path.Combine(AppContext.BaseDirectory, "crash.log"), e.Message + "\n" + e.Exception + "\n"); }
    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        var argv = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(argv, "--mode");
        int mode = index >= 0 && index + 1 < argv.Length && int.TryParse(argv[index + 1], out int parsed) && parsed is >= 1 and <= 4 ? parsed : 1;
        panel = new Panel();
        controls = new Controls(panel, mode);
        controls.Activate();
        panel.SetMode(mode);
    }
}
