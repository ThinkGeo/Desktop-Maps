using System;
using System.Linq;
using System.Windows;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;
using ThinkGeo.Gpu;
using ThinkGeo.UI.Wpf;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// Measure a distance with a MeasureInteractiveOverlay and an area with a polygon TrackInteractiveOverlay, each installed as the map's track overlay.
    /// </summary>
    public partial class MeasureDistanceAndArea
    {

        public MeasureDistanceAndArea()
        {
            InitializeComponent();
        }

        private async void Map_Loaded(object sender, RoutedEventArgs e)
        {
            Map.MapUnit = GeographyUnit.Meter;
            Map.Basemap = new GpuBasemap(new MapStyle(ThinkGeoVectorStyles.Dark, new ThinkGeoVectorTileSource(SampleShared.CloudApiKey) { VectorTileCache = new FileTileCache(SampleShared.VectorTileCacheFolder) }));
            Map.TrackOverlay = NewDistanceOverlay();

            // Frisco, TX
            Map.CenterPoint = new PointShape(-10780000, 3915000);
            Map.CurrentScale = 75000;
            await Map.RefreshAsync();
        }

        private async void Distance_Checked(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded) return;
            Map.TrackOverlay = NewDistanceOverlay();
            await Map.RefreshAsync();
        }

        private async void Area_Checked(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded) return;
            Map.TrackOverlay = NewAreaOverlay();
            await Map.RefreshAsync();
        }

        // A fresh overlay of the same kind is an empty one.
        private async void Clear_Click(object sender, RoutedEventArgs e)
        {
            Map.TrackOverlay = Map.TrackOverlay is MeasureInteractiveOverlay ? NewDistanceOverlay() : NewAreaOverlay();
            await Map.RefreshAsync();
        }

        // The map is in 3857; with its projection the ruler measures on the ground, not on the flat map.
        private static MeasureInteractiveOverlay NewDistanceOverlay() =>
            new MeasureInteractiveOverlay(DistanceUnit.Kilometer) { Projection = new Projection(3857) };

        private static TrackInteractiveOverlay NewAreaOverlay()
        {
            var overlay = new TrackInteractiveOverlay { TrackMode = TrackMode.Polygon };
            var zoomLevel = overlay.TrackShapeLayer.ZoomLevelSet.ZoomLevel01;
            zoomLevel.DefaultAreaStyle = AreaStyle.CreateSimpleAreaStyle(GeoColor.FromArgb(60, GeoColors.CornflowerBlue), GeoColors.CornflowerBlue, 2);
            zoomLevel.DefaultTextStyle = TextStyle.CreateSimpleTextStyle("label", "Noto Sans", 11, DrawingFontStyles.Regular, GeoColors.Black, GeoColors.White, 4);
            zoomLevel.ApplyUntilZoomLevel = ApplyUntilZoomLevel.Level20;

            overlay.TrackEnded += async (_, args) =>
            {
                if (args.TrackShape is not PolygonShape polygon) return;

                // Measured on the ground, not on the web-mercator plane, which grows
                // areas away from the equator - by about 40% in Texas.
                var toLonLat = new ProjectionConverter(3857, 4326);
                toLonLat.Open();
                var onGround = (PolygonShape)toLonLat.ConvertToExternalProjection(polygon);
                var area = onGround.GetArea(GeographyUnit.DecimalDegree, AreaUnit.SquareKilometers);
                var drawn = overlay.TrackShapeLayer.InternalFeatures.Last();
                drawn.ColumnValues["label"] = FormattableString.Invariant($"{area:N2} km²");
                await overlay.RefreshAsync();
            };
            return overlay;
        }
    }
}
