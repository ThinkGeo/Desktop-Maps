using System.Windows;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;
using ThinkGeo.UI.Wpf;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// A latitude and longitude grid over the map, labeled with degrees at the map's edges; zoom in and the spacing gets finer.
    /// </summary>
    public partial class GraticuleLines
    {
        public GraticuleLines()
        {
            InitializeComponent();
        }

        private async void Map_Loaded(object sender, RoutedEventArgs e)
        {
            Map.MapUnit = GeographyUnit.Meter;

            // A graticule is straight lines labeled with degrees, which is only true of a
            // map looked at straight down and facing north.
            Map.IsRotationEnabled = false;

            Map.Basemap = new GpuBasemap(new MapStyle(ThinkGeoVectorStyles.Light, new ThinkGeoVectorTileSource(SampleShared.CloudApiKey) { VectorTileCache = new FileTileCache(SampleShared.VectorTileCacheFolder) }));

            // The graticule is computed in EPSG:4326; the projection tells it the map is in EPSG:3857.
            var graticule = new GraticuleAdornmentLayer
            {
                Projection = new Projection(3857),
            };
            graticule.GraticuleLineStyle.OuterPen.Color = GeoColor.FromArgb(150, GeoColors.Navy);
            Map.AdornmentOverlay.Layers.Add("graticule", graticule);

            Map.CenterPoint = new PointShape(-10658840, 4572620);
            Map.CurrentScale = 25000000;
            await Map.RefreshAsync();
        }
    }
}
