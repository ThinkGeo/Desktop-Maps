using System;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;
using ThinkGeo.UI.Wpf;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// Your own polygons standing up in 3D: a fill-extrusion layer whose height and color come from a column of the
    /// data - US states by population, or Frisco's census blocks by housing units - on a tilted map.
    /// </summary>
    public partial class ExtrudeYourOwnDataIn3D
    {
        private readonly DispatcherTimer _heightTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        private ThinkGeoVectorTileSource _basemapTiles;
        private FeatureSourceVectorTileSource _states;
        private FeatureSourceVectorTileSource _blocks;

        public ExtrudeYourOwnDataIn3D()
        {
            InitializeComponent();
            _heightTimer.Tick += async (_, _) => { _heightTimer.Stop(); await ShowAsync(false); };
        }

        private async void Map_Loaded(object sender, RoutedEventArgs e)
        {
            Map.MapUnit = GeographyUnit.Meter;
            Map.IsTiltEnabled = true;

            _basemapTiles = new ThinkGeoVectorTileSource(SampleShared.CloudApiKey) { VectorTileCache = new FileTileCache(SampleShared.VectorTileCacheFolder) };

            // Both shapefiles arrive under the source layer "data", so each style names only that.
            _states = new FeatureSourceVectorTileSource();
            _states.FeatureSources.Add("data", new ShapeFileFeatureSource(SampleShared.Shapefile("USStates_3857.shp")));
            _blocks = new FeatureSourceVectorTileSource();
            _blocks.FeatureSources.Add("data", new ShapeFileFeatureSource(SampleShared.Shapefile("Frisco 2010 Census Housing Units.shp"))
            {
                ProjectionConverter = new ProjectionConverter(2276, 3857),
            });

            await ShowAsync(true);
        }

        private async void Data_Checked(object sender, RoutedEventArgs e)
        {
            if (IsLoaded) await ShowAsync(true);
        }

        private void HeightScale_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!IsLoaded) return;
            _heightTimer.Stop();
            _heightTimer.Start();
        }

        private async Task ShowAsync(bool reframe)
        {
            var states = StatesData.IsChecked == true;
            var json = ((string)Resources[states ? "StatesStyle" : "BlocksStyle"])
                .Replace("HEIGHT_SCALE", HeightScale.Value.ToString("0.###", CultureInfo.InvariantCulture));
            var style = new MapStyle(ThinkGeoVectorStyles.Dark, _basemapTiles)
                .AddStyle(json, states ? _states : _blocks);

            if (Map.Basemap == null) Map.Basemap = new GpuBasemap(style);
            else await Map.Basemap.SetStyleAsync(style);

            if (reframe)
            {
                if (states)
                {
                    // The lower 48, looked at from the south-west.
                    Map.CenterPoint = new PointShape(-10700000, 4400000);
                    Map.CurrentScale = 34000000;
                    Map.RotationAngle = 15;
                }
                else
                {
                    Map.CenterPoint = new PointShape(-10770000, 3915000);
                    Map.CurrentScale = 330000;
                    Map.RotationAngle = -20;
                }

                Map.TiltAngle = 55;
            }

            await Map.RefreshAsync();
        }
    }
}
