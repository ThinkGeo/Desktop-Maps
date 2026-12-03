using System.Windows;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// Draw a WFS 2.0 service over the basemap: the Dutch national cadastral parcels, from PDOK.
    /// </summary>
    public partial class Wfs
    {

        public Wfs()
        {
            InitializeComponent();
        }

        private async void Map_Loaded(object sender, RoutedEventArgs e)
        {
            Map.MapUnit = GeographyUnit.Meter;

            // Below zoom 15 no tile asks the service: a tile there would be a
            // bounding-box query for tens of thousands of parcels.
            var parcels = new FeatureSourceVectorTileSource { MinDataZoom = 15 };

            // The service's own CRS is EPSG:28992, but it also publishes EPSG:3857 -
            // ask it for web mercator rather than converting afterwards: the server
            // holds the datum transformation for its national grid, and a generic
            // client-side conversion lands the parcels about 170 m off the basemap.
            parcels.FeatureSources.Add("parcels", new WfsV2AsyncFeatureSource(
                "https://service.pdok.nl/kadaster/kadastralekaart/wfs/v5_0",
                "kadastralekaart:Perceel")
            {
                TimeoutInSeconds = 120,
                Crs = "urn:ogc:def:crs:EPSG::3857",
            });

            var basemapTiles = new ThinkGeoVectorTileSource(SampleShared.CloudApiKey) { VectorTileCache = new FileTileCache(SampleShared.VectorTileCacheFolder) };
            var style = new MapStyle();
            style.AddStyle(ThinkGeoVectorStyles.Dark, basemapTiles);
            style.AddStyle((string)Resources["StyleJson"], parcels);
            Map.Basemap = new GpuBasemap(style);
            SampleAttribution.SetText(Map, "Parcels © Kadaster · " + SampleAttribution.Default);

            Map.CenterPoint = new PointShape(544950, 6867650);
            Map.CurrentScale = 4000;
            await Map.RefreshAsync();
        }
    }
}
