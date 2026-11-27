using System.Threading.Tasks;
using System.Windows;
using PdfToAvif.Interop;

namespace PdfToAvif;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Red de seguridad: evita que una excepción no controlada cierre la aplicación
        // sin ninguna explicación para el usuario.
        DispatcherUnhandledException += (_, args) =>
        {
            MessageBox.Show(
                args.Exception.Message,
                "Error inesperado",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            args.Handled = true;
        };

        TaskScheduler.UnobservedTaskException += (_, args) => args.SetObserved();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // No-op si pdfium nunca se inicializó; nunca propaga excepciones.
        PdfiumInterop.Shutdown();
        base.OnExit(e);
    }
}
