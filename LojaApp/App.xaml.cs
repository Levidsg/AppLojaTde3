using LojaApp.Services;

namespace LojaApp;

public partial class App : Application
{
    public static DatabaseService Db { get; private set; } = null!;

    public App()
    {
        InitializeComponent();
        Db = new DatabaseService(Path.Combine(FileSystem.AppDataDirectory, "loja.db3"));
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(new NavigationPage(new MainPage()));
    }
}
