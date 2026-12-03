using System.Windows;

namespace ThinkGeo.UI.Wpf.HowDoI
{
    public partial class App : Application
    {
        public App()
        {
            DispatcherUnhandledException += (sender, e) =>
            {
                e.Handled = true;
                MessageBox.Show(e.Exception.Message, string.Empty, MessageBoxButton.OK, MessageBoxImage.Error);
            };
        }

        /// <summary>
        /// <c>--export-catalog &lt;folder&gt;</c> writes the catalog as <c>samples.json</c>
        /// into the gallery's folder and exits: the file the documentation server
        /// and AI assistants read, so they find a sample by the same titles, API
        /// names and aliases the gallery's own search does.
        /// <c>--sample &lt;name&gt;</c> opens the gallery on one sample, named by its
        /// class name or its title: for recording animations, tests and links from
        /// the documentation.
        /// </summary>
        protected override void OnStartup(StartupEventArgs e)
        {
            if (e.Args.Length == 2 && e.Args[0] == "--export-catalog")
            {
                Shutdown(SampleCatalogExport.Write(e.Args[1]));
                return;
            }

            base.OnStartup(e);
            var window = new MainWindow();
            window.Show();
            if (e.Args.Length == 2 && e.Args[0] == "--sample" && !window.OpenSample(e.Args[1]))
            {
                MessageBox.Show($"No sample is named \"{e.Args[1]}\".", string.Empty, MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}
