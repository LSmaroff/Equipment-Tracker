using System.Threading;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Threading;
using EquipmentTracking.App.Services;

namespace EquipmentTracking.Tests;

// WPF allows one Application per process and it cannot be recreated after
// shutdown, so every rendered-layout test shares this resource-only host on a
// single STA thread. It never runs application startup or touches operational data.
internal static class WpfUiTestHost
{
    private static readonly Lazy<Dispatcher> HostDispatcher = new(Start, LazyThreadSafetyMode.ExecutionAndPublication);

    public static void Run(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        var operation = HostDispatcher.Value.InvokeAsync(action);
        Assert.True(operation.Task.Wait(TimeSpan.FromSeconds(60)), "WPF layout test did not complete.");
        operation.Task.GetAwaiter().GetResult();
    }

    private static Dispatcher Start()
    {
        Dispatcher? dispatcher = null;
        Exception? failure = null;
        using var ready = new ManualResetEventSlim();
        var thread = new Thread(() =>
        {
            try
            {
                var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
                using (var stream = File.OpenRead(Path.Combine(root, "src", "EquipmentTracking.App", "Themes", "LayoutStyles.xaml")))
                {
                    _ = new Application
                    {
                        Resources = (ResourceDictionary)XamlReader.Load(stream),
                        ShutdownMode = ShutdownMode.OnExplicitShutdown
                    };
                }

                new ThemeService().Apply("Dark");
                dispatcher = Dispatcher.CurrentDispatcher;
            }
            catch (Exception ex)
            {
                failure = ex;
            }
            finally
            {
                ready.Set();
            }

            if (failure is null)
            {
                Dispatcher.Run();
            }
        }) { IsBackground = true, Name = "WPF UI test host" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        ready.Wait();
        if (failure is not null)
        {
            throw new InvalidOperationException("The WPF UI test host could not start.", failure);
        }

        return dispatcher!;
    }
}
