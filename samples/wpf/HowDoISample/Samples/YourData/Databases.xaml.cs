using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;
using ThinkGeo.UI.Wpf;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// Draw a table from a database - SQLite, GeoPackage, Esri file geodatabase, PostgreSQL / PostGIS or SQL Server - where only the connection line differs.
    /// </summary>
    public partial class Databases
    {
        // One basemap source for the life of the sample: a restyle keeps the sources it
        // recognizes, so the basemap holds still while the data above it changes.
        private readonly ThinkGeoVectorTileSource _cloud =
            new ThinkGeoVectorTileSource(SampleShared.CloudApiKey) { VectorTileCache = new FileTileCache(SampleShared.VectorTileCacheFolder) };

        private FeatureSourceVectorTileSource _current;
        private int _request;

        public Databases()
        {
            InitializeComponent();
            Map.MapUnit = GeographyUnit.Meter;
        }

        private async void Map_Loaded(object sender, RoutedEventArgs e)
        {
            await ShowChosenAsync();
        }

        private async void Database_Checked(object sender, RoutedEventArgs e)
        {
            if (IsLoaded) await ShowChosenAsync();
        }

        /// <summary>
        /// The chosen table, cut into tiles and drawn over the basemap. Its bounds are read off
        /// the UI thread - for the two servers that is a network round trip - and a click on
        /// another database while one is still answering wins.
        /// </summary>
        private async Task ShowChosenAsync()
        {
            var request = ++_request;
            var style = new MapStyle();
            style.AddStyle(ThinkGeoVectorStyles.Dark, _cloud);
            FeatureSourceVectorTileSource data = null;
            RectangleShape bounds = null;

            try
            {
                var source = OpenChosen();
                bounds = await Task.Run(() =>
                {
                    source.Open();
                    var box = source.GetBoundingBox();
                    source.Close();
                    return box;
                });
                if (request != _request) return;

                data = new FeatureSourceVectorTileSource();
                data.FeatureSources.Add("data", source);
                // Past zoom 8 the level-8 tile is reused instead of querying the server's
                // whole-country polygons again at every zoom.
                if (DbPostgres.IsChecked == true)
                {
                    data.MaxDataZoom = 8;
                }

                style.AddStyle((string)Resources["StyleJson"], data);
                Status.Foreground = Brushes.LightGreen;
                Status.Text = source.GetType().Name;
            }
            catch (Exception exception)
            {
                if (request != _request) return;

                // Drivers wrap the real reason, so unwrap to it.
                while (exception.InnerException != null)
                {
                    exception = exception.InnerException;
                }

                Status.Foreground = Brushes.Salmon;
                Status.Text = "Unavailable: " + exception.Message.Split('\n')[0];
            }

            // Restyle in place: a new basemap starts from an empty scene, which flashes.
            var retired = _current;
            _current = data;
            if (Map.Basemap == null)
            {
                Map.Basemap = new GpuBasemap(style);
            }
            else
            {
                await Map.Basemap.SetStyleAsync(style);
            }

            if (request == _request)
            {
                if (bounds != null && bounds.Width > 0 && bounds.Height > 0)
                {
                    bounds.ScaleUp(20);
                    Map.CenterPoint = bounds.GetCenterPoint();
                    Map.CurrentScale = MapUtil.GetScale(Map.MapUnit, bounds, Map.MapWidth, Map.MapHeight);
                }

                await Map.RefreshAsync();
            }

            retired?.Dispose();
        }

        /// <summary>
        /// The line that differs: the first three are files, the last two are servers, and each
        /// converts from the projection its own table stores.
        /// </summary>
        private FeatureSource OpenChosen()
        {
            if (DbSqlite.IsChecked == true)
                return new SqliteFeatureSource("Data Source=" + Path.Combine(AppContext.BaseDirectory, "Data", "SQLite", "frisco-restaurants.sqlite") + ";", "restaurants", "id", "geometry")
                { ProjectionConverter = new ProjectionConverter(2276, 3857) };

            if (DbGeoPackage.IsChecked == true)
                return new GdalFeatureSource(Path.Combine(AppContext.BaseDirectory, "Data", "GeoPackage", "mora_surficial_geology.gpkg"))
                { ProjectionConverter = new ProjectionConverter(26910, 3857) };

            if (DbFileGeoDatabase.IsChecked == true)
                return new FileGeoDatabaseFeatureSource(Path.Combine(AppContext.BaseDirectory, "Data", "FileGeoDatabase", "zoning.gdb"), "zoning")
                { ProjectionConverter = new ProjectionConverter(2276, 3857) };

            if (DbPostgres.IsChecked == true)
                return new PostgreSqlFeatureSource("User ID=ThinkGeoTest;Password=ThinkGeoTestPassword;Host=demodb.thinkgeo.com;Port=5432;Database=postgres;Pooling=true;", "countries", "gid", 4326)
                { ProjectionConverter = new ProjectionConverter(4326, 3857) };

            return new SqlServerFeatureSource("Server=demodb.thinkgeo.com;Database=thinkgeo;User Id=ThinkGeoTest;Password=ThinkGeoTestPassword;TrustServerCertificate=True;", "frisco_coyote_sightings", "id")
            { ProjectionConverter = new ProjectionConverter(2276, 3857) };
        }
    }
}
