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
    /// Draw a vector file - shapefile, GeoJSON, KML, GPX, MapInfo TAB, TinyGeo, CAD, GeoPDF - or features built in memory, where only the source line differs.
    /// </summary>
    public partial class VectorFileFormats
    {
        // One basemap source for the life of the sample: a restyle keeps the sources it
        // recognizes, so the basemap holds still while the data above it changes.
        private readonly ThinkGeoVectorTileSource _cloud =
            new ThinkGeoVectorTileSource(SampleShared.CloudApiKey) { VectorTileCache = new FileTileCache(SampleShared.VectorTileCacheFolder) };

        private FeatureSourceVectorTileSource _current;
        private int _request;

        public VectorFileFormats()
        {
            InitializeComponent();
            Map.MapUnit = GeographyUnit.Meter;
        }

        private async void Map_Loaded(object sender, RoutedEventArgs e)
        {
            await ShowChosenAsync();
        }

        private async void Format_Checked(object sender, RoutedEventArgs e)
        {
            if (IsLoaded) await ShowChosenAsync();
        }

        /// <summary>
        /// The chosen file, cut into tiles and drawn over the basemap. Its bounds are read off
        /// the UI thread - a GeoPDF or a DWG is tens of megabytes of parsing - and a click on
        /// another format while one is still opening wins.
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
                style.AddStyle((string)Resources["StyleJson"], data);
                Status.Foreground = Brushes.LightGreen;
                Status.Text = source.GetType().Name;
            }
            catch (Exception exception)
            {
                if (request != _request) return;

                // Formats read through a plugin wrap the real reason, so unwrap to it.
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
        /// The line that differs. Each source converts from the projection its own file stores.
        /// </summary>
        private FeatureSource OpenChosen()
        {
            if (FmtShapefile.IsChecked == true)
                return new ShapeFileFeatureSource(SampleShared.Shapefile("Parks.shp"))
                { ProjectionConverter = new ProjectionConverter(2276, 3857) };

            if (FmtGeoJson.IsChecked == true)
                return new GeoJsonFeatureSource(Path.Combine(AppContext.BaseDirectory, "Data", "GeoJson", "pittsburghpacity-designated-historic-districts.geojson"))
                { ProjectionConverter = new ProjectionConverter(4326, 3857) };

            if (FmtKml.IsChecked == true)
                return new KmlGdalFeatureSource(Path.Combine(AppContext.BaseDirectory, "Data", "Kml", "Frisco.kml"))
                { ProjectionConverter = new ProjectionConverter(4326, 3857) };

            if (FmtGpx.IsChecked == true)
                return new GpxFeatureSource(Path.Combine(AppContext.BaseDirectory, "Data", "Gpx", "Hike_Bike.gpx"))
                { ProjectionConverter = new ProjectionConverter(4326, 3857) };

            if (FmtTab.IsChecked == true)
                return new TabFeatureSource(Path.Combine(AppContext.BaseDirectory, "Data", "Tab", "City_ETJ.tab"))
                { ProjectionConverter = new ProjectionConverter(2276, 3857) };

            if (FmtTinyGeo.IsChecked == true)
                return new TinyGeoFeatureSource(Path.Combine(AppContext.BaseDirectory, "Data", "TinyGeo", "Zoning.tgeo"))
                { ProjectionConverter = new ProjectionConverter(2276, 3857) };

            if (FmtCad.IsChecked == true)
                return new CadFeatureSource(Path.Combine(AppContext.BaseDirectory, "Data", "CAD", "Zipcodes.DWG"))
                { ProjectionConverter = new ProjectionConverter(103376, 3857) };

            if (FmtGeoPdf.IsChecked == true)
                return new GeoPdfGdalFeatureSource(Path.Combine(AppContext.BaseDirectory, "Data", "GeoPdf", "bangalore.pdf"))
                { ProjectionConverter = new ProjectionConverter(4326, 3857) };

            return BuildInMemory();
        }

        /// <summary>
        /// Features made in code rather than read from a file: a block, a street and three points in Frisco, TX.
        /// </summary>
        private static FeatureSource BuildInMemory()
        {
            var features = new[]
            {
                new Feature("POLYGON((-96.830 33.145, -96.820 33.145, -96.820 33.153, -96.830 33.153, -96.830 33.145))"),
                new Feature("LINESTRING(-96.838 33.141, -96.825 33.149, -96.812 33.157)"),
                new Feature("POINT(-96.834 33.150)"),
                new Feature("POINT(-96.816 33.146)"),
                new Feature("POINT(-96.825 33.158)"),
            };

            return new InMemoryFeatureSource(Array.Empty<FeatureSourceColumn>(), features)
            {
                ProjectionConverter = new ProjectionConverter(4326, 3857),
            };
        }
    }
}
