using System.Collections.ObjectModel;
using System.Windows;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;
using ThinkGeo.UI.Wpf;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// Draw, edit and delete shapes with the map's TrackOverlay and EditOverlay, and log the events they raise.
    /// </summary>
    public partial class EditFeatures
    {
        // Where the shapes go while they are not being drawn or edited.
        private readonly InMemoryFeatureLayer _featureLayer = new InMemoryFeatureLayer();
        private readonly LayerOverlay _layerOverlay = new LayerOverlay();
        private int _logIndex;

        public ObservableCollection<string> LogMessages { get; } = new ObservableCollection<string>();

        public EditFeatures()
        {
            InitializeComponent();
            DataContext = this;
        }

        private void Map_Loaded(object sender, RoutedEventArgs e)
        {
            Map.MapUnit = GeographyUnit.Meter;

            Map.Basemap = new GpuBasemap(new MapStyle(ThinkGeoVectorStyles.Light, new ThinkGeoVectorTileSource(SampleShared.CloudApiKey) { VectorTileCache = new FileTileCache(SampleShared.VectorTileCacheFolder) }));

            Map.CenterPoint = new PointShape(-10778000, 3912000);
            Map.CurrentScale = 77000;

            Map.EditOverlay.EditShapesLayer.InternalFeatures.Add(new Feature("POLYGON((-10778500 3915600,-10778500 3910000,-10774040 3910000,-10774040 3915600,-10778500 3915600))"));
            Map.EditOverlay.EditShapesLayer.InternalFeatures.Add(new Feature("POINT(-10773220 3913230)"));
            Map.EditOverlay.EditShapesLayer.InternalFeatures.Add(new Feature("LINESTRING(-10780700 3916500, -10780700 3910040)"));
            Map.EditOverlay.CalculateAllControlPoints();

            _featureLayer.ZoomLevelSet.ZoomLevel01.DefaultPointStyle = PointStyle.CreateSimpleCircleStyle(GeoColors.Blue, 8, GeoColors.Black);
            _featureLayer.ZoomLevelSet.ZoomLevel01.DefaultLineStyle = LineStyle.CreateSimpleLineStyle(GeoColors.Blue, 4, true);
            _featureLayer.ZoomLevelSet.ZoomLevel01.DefaultAreaStyle = AreaStyle.CreateSimpleAreaStyle(GeoColors.Blue, GeoColors.Black);
            _featureLayer.ZoomLevelSet.ZoomLevel01.ApplyUntilZoomLevel = ApplyUntilZoomLevel.Level20;
            _layerOverlay.Layers.Add(_featureLayer);
            Map.Overlays.Add(_layerOverlay);

            Map.TrackOverlay.MouseMoved += TrackOverlay_MouseMoved;
            Map.EditOverlay.VertexMoved += EditOverlay_VertexMoved;

            Map.TrackOverlay.TrackStarted += (_, args) => AppendLog($"TrackOverlay.TrackStarted at ({args.StartedVertex.X:N0}, {args.StartedVertex.Y:N0})");
            Map.TrackOverlay.VertexAdded += (_, args) => AppendLog($"TrackOverlay.VertexAdded at ({args.AddedVertex.X:N0}, {args.AddedVertex.Y:N0})");
            Map.TrackOverlay.TrackEnded += (_, args) => AppendLog($"TrackOverlay.TrackEnded: {args.TrackShape.GetType().Name}");
            Map.EditOverlay.FeatureDragged += (_, args) => AppendLog($"EditOverlay.FeatureDragged: {args.DraggedFeature.GetShape().GetType().Name}");
            Map.EditOverlay.FeatureResized += (_, args) => AppendLog($"EditOverlay.FeatureResized: {args.ResizedFeature.GetShape().GetType().Name}");
            Map.EditOverlay.FeatureRotated += (_, args) => AppendLog($"EditOverlay.FeatureRotated: {args.RotatedFeature.GetShape().GetType().Name}");
            Map.EditOverlay.VertexAdded += (_, args) => AppendLog($"EditOverlay.VertexAdded at ({args.AddedVertex.X:N0}, {args.AddedVertex.Y:N0})");
            Map.EditOverlay.VertexMoved += (_, args) => AppendLog($"EditOverlay.VertexMoved to ({args.MovedVertex.X:N0}, {args.MovedVertex.Y:N0})");
            Map.EditOverlay.VertexRemoved += (_, args) => AppendLog($"EditOverlay.VertexRemoved at ({args.RemovedVertex.X:N0}, {args.RemovedVertex.Y:N0})");

            _ = Map.RefreshAsync();
        }

        private void AppendLog(string message)
        {
            LogMessages.Add($"{_logIndex++}: {message}");
            LogListBox.ScrollIntoView(LogMessages[LogMessages.Count - 1]);
        }

        private void ClearLog_Click(object sender, RoutedEventArgs e)
        {
            LogMessages.Clear();
        }

        private void EditOverlay_VertexMoved(object sender, VertexMovedEditInteractiveOverlayEventArgs e)
        {
            MeasureResult.Text = Measure(e.AffectedFeature.GetShape());
        }

        private void TrackOverlay_MouseMoved(object sender, MouseMovedTrackInteractiveOverlayEventArgs e)
        {
            MeasureResult.Text = Measure(e.AffectedFeature.GetShape());
        }

        // The shapes are in Web Mercator meters; measuring through the projection gives the ground figures.
        private static string Measure(BaseShape shape)
        {
            var webMercator = new Projection(3857);
            return shape switch
            {
                AreaBaseShape area => $"{area.GetArea(webMercator, AreaUnit.SquareMiles):N2} square miles",
                LineBaseShape line => $"{line.GetLength(webMercator, DistanceUnit.Mile):N2} miles",
                _ => string.Empty,
            };
        }

        /// <summary>
        /// Save the shapes to the layer and return the mouse to panning and zooming.
        /// </summary>
        private void NavMode_Click(object sender, RoutedEventArgs e)
        {
            foreach (var feature in Map.TrackOverlay.TrackShapeLayer.InternalFeatures)
                _featureLayer.InternalFeatures.Add(feature.Id, feature);
            Map.TrackOverlay.TrackShapeLayer.InternalFeatures.Clear();

            foreach (var feature in Map.EditOverlay.EditShapesLayer.InternalFeatures)
                _featureLayer.InternalFeatures.Add(feature.Id, feature);
            Map.EditOverlay.EditShapesLayer.InternalFeatures.Clear();

            Map.TrackOverlay.TrackMode = TrackMode.None;

            _ = Map.RefreshAsync(new Overlay[] { Map.TrackOverlay, Map.EditOverlay, _layerOverlay });
        }

        private void DrawPoint_Click(object sender, RoutedEventArgs e)
        {
            Map.TrackOverlay.TrackMode = TrackMode.Point;
        }

        private void DrawLine_Click(object sender, RoutedEventArgs e)
        {
            Map.TrackOverlay.TrackMode = TrackMode.Line;
        }

        private void DrawPolygon_Click(object sender, RoutedEventArgs e)
        {
            Map.TrackOverlay.TrackMode = TrackMode.Polygon;
        }

        private void EditShape_OnChecked(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded)
                return;

            foreach (var feature in Map.TrackOverlay.TrackShapeLayer.InternalFeatures)
                Map.EditOverlay.EditShapesLayer.InternalFeatures.Add(feature.Id, feature);
            Map.TrackOverlay.TrackShapeLayer.InternalFeatures.Clear();

            foreach (var feature in _featureLayer.InternalFeatures)
                Map.EditOverlay.EditShapesLayer.InternalFeatures.Add(feature.Id, feature);
            _featureLayer.InternalFeatures.Clear();

            Map.TrackOverlay.TrackMode = TrackMode.None;

            Map.EditOverlay.CalculateAllControlPoints();

            _ = Map.RefreshAsync(new Overlay[] { Map.TrackOverlay, Map.EditOverlay, _layerOverlay });
        }

        private void EditShape_OnUnchecked(object sender, RoutedEventArgs e)
        {
            foreach (var feature in Map.EditOverlay.EditShapesLayer.InternalFeatures)
                _featureLayer.InternalFeatures.Add(feature.Id, feature);
            Map.EditOverlay.EditShapesLayer.InternalFeatures.Clear();

            _ = Map.RefreshAsync(new Overlay[] { Map.TrackOverlay, Map.EditOverlay, _layerOverlay });
        }

        // Deletes the saved shape nearest the click, within 100 m.
        private void Map_MapClick(object sender, MapClickMapViewEventArgs e)
        {
            if (DeleteShape.IsChecked != true) return;

            var closestFeatures = _featureLayer.QueryTools.GetFeaturesNearestTo(e.WorldLocation, GeographyUnit.Meter, 1, new Collection<string>(), 100, DistanceUnit.Meter);
            if (closestFeatures.Count == 0) return;

            _featureLayer.InternalFeatures.Remove(closestFeatures[0]);

            _ = Map.RefreshAsync(_layerOverlay);
        }
    }
}
