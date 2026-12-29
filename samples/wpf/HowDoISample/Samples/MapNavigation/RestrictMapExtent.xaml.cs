using System.Windows;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;
using ThinkGeo.Gpu;
using ThinkGeo.UI.Wpf;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// Learn how to restrict the map's panning area and zoom range using RestrictExtent, MaximumScale, and MinimumScale.
    /// </summary>
    public partial class RestrictMapExtent
    {
        // Downtown Dallas, TX, from Victory Park across to Deep Ellum: latitude 32.757 to 32.802,
        // longitude -96.824 to -96.770, in EPSG:3857.
        private readonly RectangleShape _restrictExtent = new RectangleShape(-10778400, 3869100, -10772400, 3863100);
        private const double MaxScale = 50000;
        private const double MinScale = 2000;

        public RestrictMapExtent()
        {
            InitializeComponent();
        }

        private void Map_Loaded(object sender, RoutedEventArgs e)
        {
            Map.MapUnit = GeographyUnit.Meter;
            Map.IsTiltEnabled = true;

            // The red border is drawn with the basemap, so it stays sharp at every zoom.
            var boundary = new DynamicSource();
            var style = new MapStyle(ThinkGeoVectorStyles.Dark, new ThinkGeoVectorTileSource(SampleShared.CloudApiKey) { VectorTileCache = new FileTileCache(SampleShared.VectorTileCacheFolder) });
            style.AddDynamic(boundary);
            Map.Basemap = new GpuBasemap(style);
            // A border, not a shaded box - a fill is drawn unless one is asked not to be.
            boundary.SetArea("boundary", new Feature(_restrictExtent), GeoColors.Transparent, new GeoColor(180, GeoColors.Red), 2f);

            ApplyRestrictions();

            // Inside the box, with room to drag before the view meets the red border. Zoomed
            // out until the view is wider than the box, the map has nowhere left to move.
            Map.CenterPoint = _restrictExtent.GetCenterPoint();
            Map.CurrentScale = 10000;

            // Set after the view: while the view is still the whole world the camera levels its tilt.
            Map.TiltAngle = 45;
            _ = Map.RefreshAsync();
        }

        private void ApplyRestrictions()
        {
            Map.RestrictExtent = ChkRestrictExtent.IsChecked == true ? _restrictExtent : null;
            Map.MaximumScale = ChkMaximumScale.IsChecked == true ? MaxScale : double.MaxValue;
            Map.MinimumScale = ChkMinimumScale.IsChecked == true ? MinScale : 0;
        }

        private void ChkRestriction_Click(object sender, RoutedEventArgs e)
        {
            ApplyRestrictions();
            _ = Map.RefreshAsync();
        }
    }
}
