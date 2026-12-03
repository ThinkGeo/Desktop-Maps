using System;
using System.Windows;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;
using ThinkGeo.Gpu;
using ThinkGeo.UI.Wpf;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// The two adornments that frame a map rather than sit on it: a latitude and longitude grid labeled at the edges, and a legend whose swatches are the very styles that paint the states.
    /// </summary>
    public partial class GraticuleLinesAndLegend
    {

        public GraticuleLinesAndLegend()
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

            var states = new ShapeFileFeatureLayer(SampleShared.Shapefile("USStates_3857.shp"));
            var classes = new ClassBreakStyle("POP1990");
            var breaks = new[] { 0d, 2_000_000d, 6_000_000d, 12_000_000d };
            var colors = new[]
            {
                GeoColors.PastelBlue, GeoColors.LightBlue, GeoColors.MediumBlue, GeoColors.DarkBlue,
            };

            var legend = new LegendAdornmentLayer
            {
                Title = new LegendItem
                {
                    TextStyle = new TextStyle("Population 1990",
                        new GeoFont("Verdana", 10, DrawingFontStyles.Bold), GeoBrushes.Black),
                },

                // The lower right corner belongs to the basemap's attribution.
                Location = AdornmentLocation.LowerLeft,
                XOffsetInPixel = 12,
                YOffsetInPixel = -12,
            };

            for (var i = 0; i < breaks.Length; i++)
            {
                // The legend item and the map share one style object: a swatch that
                // is built separately is a swatch that can lie.
                var areaStyle = new AreaStyle(GeoPens.DimGray, new GeoSolidBrush(colors[i]));
                classes.ClassBreaks.Add(new ClassBreak(breaks[i], areaStyle));
                legend.LegendItems.Add(new LegendItem
                {
                    ImageStyle = areaStyle,
                    TextStyle = new TextStyle(
                        i == breaks.Length - 1
                            ? FormattableString.Invariant($"over {breaks[i] / 1_000_000:0}M")
                            : FormattableString.Invariant($"{breaks[i] / 1_000_000:0}M to {breaks[i + 1] / 1_000_000:0}M"),
                        new GeoFont("Verdana", 9), GeoBrushes.Black),
                });
            }

            states.ZoomLevelSet.ZoomLevel01.CustomStyles.Add(classes);
            states.ZoomLevelSet.ZoomLevel01.ApplyUntilZoomLevel = ApplyUntilZoomLevel.Level20;

            var overlay = new LayerOverlay();
            overlay.Layers.Add(states);
            Map.Overlays.Add(overlay);

            // The graticule is computed in EPSG:4326; the projection tells it the map is in EPSG:3857.
            var graticuleLayer = new GraticuleAdornmentLayer
            {
                Projection = new Projection(3857),
            };
            graticuleLayer.GraticuleLineStyle.OuterPen.Color = GeoColor.FromArgb(150, GeoColors.Navy);

            Map.AdornmentOverlay.Layers.Add("graticule", graticuleLayer);
            Map.AdornmentOverlay.Layers.Add("legend", legend);

            // The lower 48, not the shapefile's own bounding box: that one carries Alaska and Hawaii.
            Map.CenterPoint = new PointShape(-10658840, 4572620);
            Map.CurrentScale = 25000000;
            await Map.RefreshAsync();
        }
    }
}
