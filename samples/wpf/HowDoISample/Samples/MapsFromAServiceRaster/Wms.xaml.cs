using System;
using System.Windows;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// Draw a WMS layer over the basemap: NASA GIBS' VIIRS true-color mosaic of the Earth from two days ago.
    /// </summary>
    public partial class Wms
    {

        public Wms()
        {
            InitializeComponent();
        }

        private async void Map_Loaded(object sender, RoutedEventArgs e)
        {
            Map.MapUnit = GeographyUnit.Meter;

            var imagery = new WmsRasterTileSource(new Uri("https://gibs.earthdata.nasa.gov/wms/epsg3857/best/wms.cgi"));
            imagery.Client.OutputFormat = "image/png";
            imagery.Client.ActiveLayerNames.Add("VIIRS_NOAA20_CorrectedReflectance_TrueColor");
            // Two days back: the newest day's mosaic can still be empty while it is assembled.
            imagery.Client.Parameters["TIME"] = DateTime.UtcNow.AddDays(-2).ToString("yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture);
            // A server that needs credentials gets them on every request here, for example:
            // imagery.SendingHttpRequest += (_, e) => e.HttpRequestMessage.Headers.Authorization =
            //     new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "your-token");

            // The imagery goes into the basemap's layers: above its fills, below its lines and labels.
            var basemapTiles = new ThinkGeoVectorTileSource(SampleShared.CloudApiKey) { VectorTileCache = new FileTileCache(SampleShared.VectorTileCacheFolder) };
            var style = new MapStyle();
            style.AddStyle(ThinkGeoVectorStyles.Dark, basemapTiles);
            style.AddRaster(imagery, slot: StyleLayerSlot.AboveFills);
            Map.Basemap = new GpuBasemap(style);
            SampleAttribution.SetText(Map, "Imagery: NASA GIBS · " + SampleAttribution.Default);

            Map.CenterPoint = new PointShape(-10500000, 4500000);
            Map.CurrentScale = 25000000;

            await Map.RefreshAsync();
        }
    }
}