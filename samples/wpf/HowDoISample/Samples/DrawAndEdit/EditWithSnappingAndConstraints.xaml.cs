using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;
using ThinkGeo.UI.Wpf;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// Enforce editing rules from the overlays' vertex events: snap a dragged vertex onto a school (VertexMoving), keep vertices apart (VertexAdding.Cancel), keep a rectangle a rectangle (VertexMoved) and place a vertex at typed coordinates.
    /// </summary>
    public partial class EditWithSnappingAndConstraints
    {
        // The snapping radius around each school, in screen pixels.
        private const float Tolerance = 25;

        // A vertex may not land closer than this to its neighbors, drawn or edited,
        // measured on the ground: in Frisco one Web Mercator unit is only about 0.84 m.
        private const double MinSpacingMeters = 300;

        private ShapeFileFeatureLayer _schoolsLayer;
        private LayerOverlay _schoolsOverlay;
        private Vertex _lastMovedVertex;
        private string _lastMovedFeatureId;

        public EditWithSnappingAndConstraints()
        {
            InitializeComponent();
        }

        private void Map_Loaded(object sender, RoutedEventArgs e)
        {
            Map.MapUnit = GeographyUnit.Meter;

            Map.Basemap = new GpuBasemap(new MapStyle(ThinkGeoVectorStyles.Light, new ThinkGeoVectorTileSource(SampleShared.CloudApiKey) { VectorTileCache = new FileTileCache(SampleShared.VectorTileCacheFolder) }));

            _schoolsLayer = new ShapeFileFeatureLayer(SampleShared.Shapefile("Schools.shp"));
            _schoolsLayer.ZoomLevelSet.ZoomLevel01.CustomStyles.Add(new TolerancePointStyle(Tolerance));
            _schoolsLayer.ZoomLevelSet.ZoomLevel01.ApplyUntilZoomLevel = ApplyUntilZoomLevel.Level20;
            _schoolsLayer.FeatureSource.ProjectionConverter = new ProjectionConverter(2276, 3857);

            _schoolsOverlay = new LayerOverlay();
            _schoolsOverlay.Layers.Add(_schoolsLayer);
            Map.Overlays.Add(_schoolsOverlay);

            Map.EditOverlay.VertexMoving += EditOverlay_VertexMoving;
            Map.EditOverlay.VertexAdding += EditOverlay_VertexAdding;
            Map.EditOverlay.VertexMoved += EditOverlay_VertexMoved;
            Map.TrackOverlay.VertexAdding += TrackOverlay_VertexAdding;

            ShowBehavior();
        }

        private void Behavior_Checked(object sender, RoutedEventArgs e)
        {
            if (IsLoaded) ShowBehavior();
        }

        /// <summary>
        /// Each behavior opens on its own shapes: a line among the schools for snapping,
        /// a rectangle and a free-form polygon for the constraints.
        /// </summary>
        private void ShowBehavior()
        {
            var snapping = Snapping.IsChecked == true;
            _schoolsOverlay.IsVisible = snapping;

            Map.TrackOverlay.TrackMode = TrackMode.None;
            Map.TrackOverlay.TrackShapeLayer.InternalFeatures.Clear();
            Map.EditOverlay.EditShapesLayer.InternalFeatures.Clear();
            EditShapes.IsChecked = true;
            VertexX.Text = VertexY.Text = string.Empty;
            _lastMovedFeatureId = null;

            if (snapping)
            {
                var line = new Feature("LINESTRING(-10783003 3918370,-10783070 3917335,-10781292 3916438)");
                Map.EditOverlay.EditShapesLayer.InternalFeatures.Add(line.Id, line);
                Map.CenterPoint = new PointShape(-10782870, 3917470);
                Map.CurrentScale = 30000;
            }
            else
            {
                // The rectangle carries its rule as data, so the VertexMoved handler
                // can tell it apart from the free-form polygon next to it.
                var rectangle = new Feature("POLYGON((-10778500 3915600,-10774040 3915600,-10774040 3912400,-10778500 3912400,-10778500 3915600))");
                rectangle.ColumnValues["constraint"] = "rectangle";
                var polygon = new Feature("POLYGON((-10778300 3911600,-10775300 3911800,-10774100 3909900,-10776900 3909200,-10778300 3911600))");
                Map.EditOverlay.EditShapesLayer.InternalFeatures.Add(rectangle.Id, rectangle);
                Map.EditOverlay.EditShapesLayer.InternalFeatures.Add(polygon.Id, polygon);
                Map.CenterPoint = new PointShape(-10776500, 3912800);
                Map.CurrentScale = 77000;
            }

            Map.EditOverlay.CalculateAllControlPoints();
            _ = Map.RefreshAsync();
        }

        /// <summary>
        /// Snapping: a vertex dragged within the tolerance circle of the nearest school
        /// lands on the school.
        /// </summary>
        private void EditOverlay_VertexMoving(object sender, VertexMovingEditInteractiveOverlayEventArgs e)
        {
            if (Snapping.IsChecked != true) return;

            var nearest = _schoolsLayer.QueryTools.GetFeaturesNearestTo(e.TargetVertex, GeographyUnit.Meter, 1, ReturningColumnsType.NoColumns);
            if (nearest.Count == 0 || nearest[0].GetShape() is not PointShape school) return;

            var screenDistance = Distance(new Vertex(school), new Vertex(e.TargetVertex)) / Map.CurrentResolution;
            if (screenDistance >= Tolerance) return;

            e.TargetVertex.X = school.X;
            e.TargetVertex.Y = school.Y;
        }

        /// <summary>
        /// Minimum spacing while EDITING: a vertex added on a segment is rejected
        /// when it lands too close to any vertex the shape already has.
        /// </summary>
        private void EditOverlay_VertexAdding(object sender, VertexAddingEditInteractiveOverlayEventArgs e)
        {
            if (Constraints.IsChecked != true) return;

            foreach (var vertex in VerticesOf(e.AffectedFeature.GetShape()))
            {
                if (new LineShape(new[] { vertex, e.AddingVertex }).GetLength(3857, DistanceUnit.Meter) < MinSpacingMeters)
                {
                    e.Cancel = true;
                    return;
                }
            }
        }

        /// <summary>
        /// Minimum spacing while DRAWING: the shape being tracked already contains a
        /// rubber-band vertex at the click position, so the check walks back to the
        /// last vertex that is NOT the click and measures against that one.
        /// </summary>
        private void TrackOverlay_VertexAdding(object sender, VertexAddingTrackInteractiveOverlayEventArgs e)
        {
            if (Constraints.IsChecked != true) return;

            Vertex? previous = null;
            foreach (var vertex in VerticesOf(e.AffectedFeature.GetShape()))
            {
                if (Distance(vertex, e.AddingVertex) > 1e-9)
                {
                    previous = vertex;
                }
            }

            if (previous.HasValue && new LineShape(new[] { previous.Value, e.AddingVertex }).GetLength(3857, DistanceUnit.Meter) < MinSpacingMeters)
            {
                e.Cancel = true;
            }
        }

        private void EditOverlay_VertexMoved(object sender, VertexMovedEditInteractiveOverlayEventArgs e)
        {
            if (Constraints.IsChecked != true) return;

            _lastMovedVertex = e.MovedVertex;
            _lastMovedFeatureId = e.AffectedFeature.Id;
            VertexX.Text = e.MovedVertex.X.ToString("0.##", CultureInfo.InvariantCulture);
            VertexY.Text = e.MovedVertex.Y.ToString("0.##", CultureInfo.InvariantCulture);

            // The feature handed back is the one the drag goes on with, so the rule holds on
            // every move and the handles stay on the shape.
            if (e.AffectedFeature.ColumnValues.TryGetValue("constraint", out var rule) && rule == "rectangle" &&
                RestoreRectangle(e.AffectedFeature, e.MovedVertex) is { } rectangle)
            {
                e.AffectedFeature = rectangle;
            }
        }

        /// <summary>
        /// Re-places the last dragged vertex at the typed coordinates — dragging gets
        /// the vertex near, the numbers put it exactly where the survey says.
        /// </summary>
        private void ApplyCoordinates_Click(object sender, RoutedEventArgs e)
        {
            if (_lastMovedFeatureId == null ||
                !double.TryParse(VertexX.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var x) ||
                !double.TryParse(VertexY.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var y) ||
                !Map.EditOverlay.EditShapesLayer.InternalFeatures.Contains(_lastMovedFeatureId))
            {
                return;
            }

            var feature = Map.EditOverlay.EditShapesLayer.InternalFeatures[_lastMovedFeatureId];
            var shape = feature.GetShape();
            var typed = new Vertex(x, y);
            MoveNearestVertex(shape, _lastMovedVertex, typed);
            _lastMovedVertex = typed;
            ReplaceEditShape(feature, shape);

            if (feature.ColumnValues.TryGetValue("constraint", out var rule) && rule == "rectangle")
            {
                var typedInto = Map.EditOverlay.EditShapesLayer.InternalFeatures[_lastMovedFeatureId];
                if (RestoreRectangle(typedInto, _lastMovedVertex) is { } rectangle)
                {
                    ReplaceEditShape(typedInto, rectangle.GetShape());
                }
            }
        }

        /// <summary>
        /// The rectangle rule: the dragged corner and the corner opposite it define
        /// the shape; the two corners between them are recomputed. The opposite
        /// corner is found by elimination — of the three corners that did not move,
        /// the two ADJACENT ones share no coordinate with each other.
        /// </summary>
        /// <returns>The feature as a rectangle again, or null where the rule does not apply.</returns>
        private static Feature RestoreRectangle(Feature feature, Vertex movedTo)
        {
            // A vertex added on a segment makes it more than a rectangle; the rule then lets go.
            var corners = new List<Vertex>(VerticesOf(feature.GetShape()));
            if (corners.Count != 4)
            {
                return null;
            }

            var movedIndex = 0;
            for (var i = 1; i < 4; i++)
            {
                if (Distance(corners[i], movedTo) < Distance(corners[movedIndex], movedTo))
                {
                    movedIndex = i;
                }
            }

            var moved = corners[movedIndex];
            corners.RemoveAt(movedIndex);

            static bool ShareAnAxis(Vertex a, Vertex b) => Math.Abs(a.X - b.X) < 1e-6 || Math.Abs(a.Y - b.Y) < 1e-6;
            var opposite = !ShareAnAxis(corners[0], corners[1]) ? corners[2]
                : !ShareAnAxis(corners[0], corners[2]) ? corners[1]
                : corners[0];
            if (ShareAnAxis(moved, opposite))
            {
                return null;
            }

            var ring = new RingShape();
            ring.Vertices.Add(moved);
            ring.Vertices.Add(new Vertex(moved.X, opposite.Y));
            ring.Vertices.Add(opposite);
            ring.Vertices.Add(new Vertex(opposite.X, moved.Y));
            ring.Vertices.Add(moved);
            return WithShape(feature, new PolygonShape(ring));
        }

        private static Feature WithShape(Feature original, BaseShape shape)
        {
            shape.Id = original.Id;
            var replacement = new Feature(shape);
            foreach (var column in original.ColumnValues)
            {
                replacement.ColumnValues[column.Key] = column.Value;
            }

            return replacement;
        }

        private void ReplaceEditShape(Feature original, BaseShape shape)
        {
            var replacement = WithShape(original, shape);
            Map.EditOverlay.EditShapesLayer.InternalFeatures.Remove(original.Id);
            Map.EditOverlay.EditShapesLayer.InternalFeatures.Add(replacement.Id, replacement);
            Map.EditOverlay.CalculateAllControlPoints();
            _ = Map.RefreshAsync(Map.EditOverlay);
        }

        private static void MoveNearestVertex(BaseShape shape, Vertex from, Vertex to)
        {
            switch (shape)
            {
                case PolygonShape polygon:
                    MoveNearest(polygon.OuterRing.Vertices, from, to, closedRing: true);
                    break;
                case LineShape line:
                    MoveNearest(line.Vertices, from, to, closedRing: false);
                    break;
            }
        }

        private static void MoveNearest(IList<Vertex> vertices, Vertex from, Vertex to, bool closedRing)
        {
            var nearest = 0;
            for (var i = 1; i < vertices.Count; i++)
            {
                if (Distance(vertices[i], from) < Distance(vertices[nearest], from))
                {
                    nearest = i;
                }
            }

            vertices[nearest] = to;
            // A ring's first and last vertex are the same point; moving one end moves both.
            if (closedRing && nearest == 0)
            {
                vertices[vertices.Count - 1] = to;
            }
            else if (closedRing && nearest == vertices.Count - 1)
            {
                vertices[0] = to;
            }
        }

        /// <summary>The shape's vertices, without the ring-closing duplicate.</summary>
        private static IEnumerable<Vertex> VerticesOf(BaseShape shape)
        {
            switch (shape)
            {
                case PolygonShape polygon:
                    var ring = polygon.OuterRing.Vertices;
                    var count = ring.Count > 1 && Distance(ring[0], ring[ring.Count - 1]) < 1e-9
                        ? ring.Count - 1
                        : ring.Count;
                    for (var i = 0; i < count; i++)
                    {
                        yield return ring[i];
                    }

                    break;
                case LineShape line:
                    foreach (var vertex in line.Vertices)
                    {
                        yield return vertex;
                    }

                    break;
            }
        }

        private static double Distance(Vertex a, Vertex b)
        {
            return Math.Sqrt(((a.X - b.X) * (a.X - b.X)) + ((a.Y - b.Y) * (a.Y - b.Y)));
        }

        private void EditShapes_Checked(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded)
            {
                return;
            }

            foreach (var feature in Map.TrackOverlay.TrackShapeLayer.InternalFeatures)
            {
                Map.EditOverlay.EditShapesLayer.InternalFeatures.Add(feature.Id, feature);
            }

            Map.TrackOverlay.TrackShapeLayer.InternalFeatures.Clear();
            Map.TrackOverlay.TrackMode = TrackMode.None;
            Map.EditOverlay.CalculateAllControlPoints();
            _ = Map.RefreshAsync(new Overlay[] { Map.TrackOverlay, Map.EditOverlay });
        }

        private void DrawPolygon_Click(object sender, RoutedEventArgs e)
        {
            Map.TrackOverlay.TrackMode = TrackMode.Polygon;
        }
    }

    /// <summary>Each school as a dot inside the circle a vertex snaps within.</summary>
    internal class TolerancePointStyle : PointStyle
    {
        public float Tolerance { get; set; }

        public TolerancePointStyle(float tolerance)
        {
            Tolerance = tolerance;
        }

        protected override void DrawCore(IEnumerable<Feature> features, GeoCanvas canvas,
            Collection<SimpleCandidate> labelsInThisLayer, Collection<SimpleCandidate> labelsInAllLayers)
        {
            foreach (var feature in features)
            {
                var pointShape = (PointShape)feature.GetShape();
                canvas.DrawEllipse(pointShape, 5, 5, new GeoSolidBrush(GeoColors.Black), DrawingLevel.LevelOne);

                var screenPointF = MapUtil.ToScreenCoordinate(canvas.CurrentWorldExtent, pointShape, canvas.Width, canvas.Height);
                canvas.DrawEllipse(screenPointF, Tolerance * 2, Tolerance * 2, new GeoPen(GeoColors.Black),
                    new GeoSolidBrush(), DrawingLevel.LevelFour, 0, 0, PenBrushDrawingOrder.PenFirst);
            }
        }
    }
}
