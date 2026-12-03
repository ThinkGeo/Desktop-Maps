using System.Windows;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// Draw an OGC API Features collection over the basemap: the named places of Spain from IGN, as dots with labels.
    /// </summary>
    public partial class OgcApiFeatureServer
    {

        public OgcApiFeatureServer()
        {
            InitializeComponent();
        }

        private async void Map_Loaded(object sender, RoutedEventArgs e)
        {
            Map.MapUnit = GeographyUnit.Meter;

            // Below zoom 12 no tile asks the service: a tile there would be a
            // bounding-box query for the places of a whole province.
            var places = new FeatureSourceVectorTileSource { MinDataZoom = 12 };
            places.FeatureSources.Add("places", new OgcApiAsyncFeatureSource(
                "https://api-features.ign.es", "namedplace")
            {
                ProjectionConverter = new ProjectionConverter(4326, 3857)
            });

            var basemapTiles = new ThinkGeoVectorTileSource(SampleShared.CloudApiKey) { VectorTileCache = new FileTileCache(SampleShared.VectorTileCacheFolder) };
            var style = new MapStyle();
            style.AddStyle(ThinkGeoVectorStyles.Dark, basemapTiles);
            style.AddStyle((string)Resources["StyleJson"], places);
            Map.Basemap = new GpuBasemap(style);
            SampleAttribution.SetText(Map, "Places © IGN España · " + SampleAttribution.Default);

            Map.CenterPoint = new PointShape(235690, 5057360);
            Map.CurrentScale = 36200;
            await Map.RefreshAsync();
        }
    }
}
