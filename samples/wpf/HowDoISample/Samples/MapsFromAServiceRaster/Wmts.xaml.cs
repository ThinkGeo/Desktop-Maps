using System;
using System.Windows;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;
using ThinkGeo.UI.Wpf;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// Use a WMTS service as the basemap: the Swiss national map from swisstopo, in the server's web-mercator tile matrix set.
    /// </summary>
    public partial class Wmts
    {

        public Wmts()
        {
            InitializeComponent();
        }

        private async void Map_Loaded(object sender, RoutedEventArgs e)
        {
            Map.MapUnit = GeographyUnit.Meter;

            // TileMatrixSetName picks the web-mercator grid among those the server's capabilities offer.
            var source = new WmtsRasterTileSource(new Uri("https://wmts.geo.admin.ch/EPSG/3857/1.0.0"), WmtsServerEncodingType.Restful)
            {
                ActiveLayerName = "ch.swisstopo.pixelkarte-farbe-pk25.noscale",
                ActiveStyleName = "default",
                OutputFormat = "image/png",
                TileMatrixSetName = "3857_19",
            };

            Map.Basemap = new GpuBasemap(new MapStyle().AddRaster(source));

            // Fit the view to the extent the server declares for this layer; this public server can be slow.
            await source.OpenAsync();
            var boundingBox = source.GetBoundingBox();
            Map.CenterPoint = boundingBox.GetCenterPoint();
            Map.CurrentScale = MapUtil.GetScale(Map.MapUnit, boundingBox, Map.MapWidth, Map.MapHeight);
            await Map.RefreshAsync();
        }
    }
}