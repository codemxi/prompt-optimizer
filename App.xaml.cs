using System.Windows;

namespace PromptOptimizer;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (UpdateWorker.HandleStartup(e.Args, out var result))
        {
            Shutdown(result);
            return;
        }
        new MainWindow().Show();
    }
}
