using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;
using ThinkGeo.Gpu;
using ThinkGeo.UI.Wpf;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// Find the features that stand in a spatial relation to a shape - containing, crossing, disjoint, intersecting, overlapping, touching, within, within a distance, or equal.
    /// </summary>
    public partial class FindFeaturesBySpatialRelation
    {
        private readonly DynamicSource _query = new DynamicSource();
        private readonly DynamicSource _matches = new DynamicSource();

        // Frisco's zoning in the map's projection, queried by every relation but touching and equal.
        private FeatureSource _zoning;

        // Touching and equal compare coordinates exactly, which reprojected coordinates never
        // match, so they query the files in their own state-plane coordinates and convert only
        // what they draw. The plats are Frisco's subdivisions: a lot platted again keeps its
        // boundary under a new record, which is what equal finds.
        private ShapeFileFeatureSource _statePlaneZoning;
        private ShapeFileFeatureSource _statePlanePlats;
        private ProjectionConverter _statePlaneToMap;

        private BaseShape _lastQuery;
        private bool _initialized;

        public FindFeaturesBySpatialRelation()
        {
            InitializeComponent();
        }

        private async void Map_Loaded(object sender, RoutedEventArgs e)
        {
            Map.MapUnit = GeographyUnit.Meter;

            var zoning = new ShapeFileFeatureSource(SampleShared.Shapefile("Zoning.shp"))
            {
                ProjectionConverter = new ProjectionConverter(2276, 3857),
            };
            var tiles = new FeatureSourceVectorTileSource();
            tiles.FeatureSources.Add("zoning", zoning);

            // The tile cutter reads the source it is given on its own threads, so a source
            // that is not safe to read from two threads at once is queried through a copy.
            _zoning = zoning.ConcurrentAccess == ConcurrentAccess.Safe ? zoning : zoning.CloneDeep();

            var style = new MapStyle(ThinkGeoVectorStyles.Dark, new ThinkGeoVectorTileSource(SampleShared.CloudApiKey) { VectorTileCache = new FileTileCache(SampleShared.VectorTileCacheFolder) })
                .AddStyle((string)Resources["StyleJson"], tiles);

            // The query point is drawn as the image registered under the icon name it asks for.
            style.Images.Add("pin", PointStyle.CreateSimpleCircleStyle(GeoColors.White, 8, GeoColors.Black, 2));
            style.AddDynamic(_matches);
            style.AddDynamic(_query);
            Map.Basemap = new GpuBasemap(style);

            _statePlaneZoning = new ShapeFileFeatureSource(SampleShared.Shapefile("Zoning.shp"));
            _statePlanePlats = new ShapeFileFeatureSource(SampleShared.Shapefile("Subdivisions.shp"));
            _statePlaneToMap = new ProjectionConverter(2276, 3857);
            _statePlaneToMap.Open();

            Map.TrackOverlay.TrackEnded += (s, args) => Run(args.TrackShape);

            _initialized = true;
            ShowRelation();
            await Map.RefreshAsync();
        }

        private void Map_MapClick(object sender, MapClickMapViewEventArgs e)
        {
            if (Map.TrackOverlay.TrackMode == TrackMode.None)
            {
                Run(e.WorldLocation);
            }
        }

        private void Relation_Checked(object sender, RoutedEventArgs e) => ShowRelation();

        private void Radius_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e) => Run(_lastQuery);

        /// <summary>
        /// Frames the chosen relation where it has something to show, queries a starting
        /// shape, and puts the map in the drawing mode that relation reads.
        /// </summary>
        private void ShowRelation()
        {
            if (!_initialized) return;

            var pointQuery = RelContaining.IsChecked == true || RelWithinDistance.IsChecked == true || RelEqual.IsChecked == true;
            var lineQuery = RelCrossing.IsChecked == true || RelTouching.IsChecked == true;
            Hint.Text = RelEqual.IsChecked == true
                    ? "Equal asks Frisco's subdivision plats, where a lot platted again keeps its exact boundary under a new record. Click to query the smallest plat there."
                : pointQuery ? "Click the map to query somewhere else."
                : RelTouching.IsChecked == true
                    ? "Touching is exact - the starting line is one parcel's own edge. A line you draw yourself will almost always match nothing."
                : lineQuery ? "Draw a line to query somewhere else."
                : "Draw a polygon to query somewhere else.";

            Map.TrackOverlay.TrackMode = pointQuery ? TrackMode.None
                : lineQuery ? TrackMode.Line
                : TrackMode.Polygon;

            var (center, scale) = Framing();
            Map.CenterPoint = center;
            Map.CurrentScale = scale;

            Run(StartingShape(), fromStartingShape: true);
        }

        private (PointShape Center, double Scale) Framing()
        {
            if (RelCrossing.IsChecked == true) return (new PointShape(-10776670, 3914800), 27870);
            if (RelDisjoint.IsChecked == true) return (new PointShape(-10778020, 3914693), 32900);
            if (RelIntersecting.IsChecked == true) return (new PointShape(-10777924, 3914325), 11220);
            if (RelOverlapping.IsChecked == true) return (new PointShape(-10777891, 3914206), 26200);
            if (RelTouching.IsChecked == true) return (new PointShape(-10776520, 3919250), 18060);
            if (RelWithin.IsChecked == true) return (new PointShape(-10778569, 3914000), 33100);
            if (RelEqual.IsChecked == true) return (new PointShape(-10779350, 3917407), 6000);
            return (new PointShape(-10779430, 3914970), 18060);
        }

        /// <summary>
        /// A shape that gives the chosen relation something to match before the map is clicked.
        /// </summary>
        private BaseShape StartingShape()
        {
            if (RelCrossing.IsChecked == true)
                return new LineShape("LINESTRING(-10774628 3914024,-10776902 3915582,-10778030 3914368,-10778708 3914445)");
            if (RelDisjoint.IsChecked == true)
                return new PolygonShape("POLYGON((-10780418 3915973,-10780428 3913422,-10775737 3913413,-10775612 3915954,-10780418 3915973))");
            if (RelIntersecting.IsChecked == true)
                return new PolygonShape("POLYGON((-10778718 3914865,-10778746 3913709,-10777103 3913766,-10777179 3914942,-10778718 3914865))");
            if (RelOverlapping.IsChecked == true)
                return new PolygonShape("POLYGON((-10779549 3915352,-10777495 3915859,-10776214 3914827,-10776081 3913384,-10777906 3912553,-10779702 3914110,-10779549 3915352))");
            if (RelTouching.IsChecked == true)
                return FirstZoningEdge();
            if (RelWithin.IsChecked == true)
                return new PolygonShape("POLYGON((-10779148 3916088,-10779960 3913862,-10777189 3911913,-10777179 3915754,-10779148 3916088))");
            if (RelEqual.IsChecked == true)
                return new PointShape(-10779350, 3917407);
            return new PointShape(-10779430, 3914970);
        }

        /// <summary>
        /// One edge of one parcel, copied vertex for vertex in the file's own coordinates,
        /// so it lies exactly on that parcel's boundary.
        /// </summary>
        private BaseShape FirstZoningEdge()
        {
            _statePlaneZoning.Open();
            var first = (MultipolygonShape)_statePlaneZoning
                .GetAllFeatures(ReturningColumnsType.NoColumns).First().GetShape();
            _statePlaneZoning.Close();

            var vertices = first.Polygons.First().OuterRing.Vertices;
            return new LineShape(new Collection<Vertex> { vertices[0], vertices[1] });
        }

        /// <summary>
        /// The query itself: one call, chosen by the relation, over the same shape.
        /// </summary>
        /// <param name="fromStartingShape">
        /// True when the shape came from <see cref="StartingShape"/> rather than from the map,
        /// which for touching means it is already in the file's own coordinates.
        /// </param>
        private void Run(BaseShape shape, bool fromStartingShape = false)
        {
            if (!_initialized) return;

            _lastQuery = shape;
            Map.TrackOverlay.TrackShapeLayer.InternalFeatures.Clear();

            if (RelTouching.IsChecked == true)
            {
                FindTouchingFeatures(fromStartingShape ? shape : _statePlaneToMap.ConvertToInternalProjection(shape));
                return;
            }

            if (RelEqual.IsChecked == true)
            {
                FindEqualFeatures((PointShape)shape);
                return;
            }

            var queryTools = new QueryTools(_zoning);
            _zoning.Open();
            Collection<Feature> found;
            string verb;
            if (RelContaining.IsChecked == true)
            {
                found = queryTools.GetFeaturesContaining(shape, ReturningColumnsType.NoColumns);
                verb = "containing";
            }
            else if (RelCrossing.IsChecked == true)
            {
                found = queryTools.GetFeaturesCrossing(shape, ReturningColumnsType.NoColumns);
                verb = "crossing";
            }
            else if (RelDisjoint.IsChecked == true)
            {
                found = queryTools.GetFeaturesDisjointed(shape, ReturningColumnsType.NoColumns);
                verb = "disjoint from";
            }
            else if (RelIntersecting.IsChecked == true)
            {
                found = queryTools.GetFeaturesIntersecting(shape, ReturningColumnsType.NoColumns);
                verb = "intersecting";
            }
            else if (RelOverlapping.IsChecked == true)
            {
                found = queryTools.GetFeaturesOverlapping(shape, ReturningColumnsType.NoColumns);
                verb = "overlapping";
            }
            else if (RelWithin.IsChecked == true)
            {
                found = queryTools.GetFeaturesWithin(shape, ReturningColumnsType.NoColumns);
                verb = "within";
            }
            else
            {
                found = queryTools.GetFeaturesWithinDistanceOf(
                    shape, GeographyUnit.Meter, DistanceUnit.Meter, Radius.Value, ReturningColumnsType.NoColumns);
                verb = "within " + (int)Radius.Value + " m of";
            }

            _zoning.Close();

            Paint(shape, found);
            Result.Text = found.Count + " features " + verb + " the query shape";
        }

        private void FindTouchingFeatures(BaseShape statePlaneShape)
        {
            _statePlaneZoning.Open();
            var found = new QueryTools(_statePlaneZoning).GetFeaturesTouching(statePlaneShape, ReturningColumnsType.NoColumns);
            _statePlaneZoning.Close();

            Paint(_statePlaneToMap.ConvertToExternalProjection(statePlaneShape), _statePlaneToMap.ConvertToExternalProjection(found));

            Result.Text = found.Count + " features touching the query shape";
        }

        /// <summary>
        /// The query is the smallest plat under the clicked point, so it is equal at least
        /// to itself; any other match is the same lot recorded again.
        /// </summary>
        private void FindEqualFeatures(PointShape clicked)
        {
            var asked = _statePlaneToMap.ConvertToInternalProjection(clicked);
            var queryTools = new QueryTools(_statePlanePlats);

            _statePlanePlats.Open();
            var plat = queryTools.GetFeaturesContaining(asked, ReturningColumnsType.NoColumns)
                .OrderBy(feature => ((AreaBaseShape)feature.GetShape()).GetArea(GeographyUnit.Feet, AreaUnit.SquareFeet))
                .FirstOrDefault();
            var found = plat == null
                ? new Collection<Feature>()
                : queryTools.GetFeaturesTopologicalEqual(plat.GetShape(), ReturningColumnsType.NoColumns);
            _statePlanePlats.Close();

            Paint(_statePlaneToMap.ConvertToExternalProjection(plat?.GetShape() ?? asked), _statePlaneToMap.ConvertToExternalProjection(found));

            Result.Text = plat == null
                ? "No plat under the click"
                : found.Count + " plats equal to the query shape";
        }

        /// <summary>
        /// Draws the matches in blue, and the query shape by its kind: an outline, a white line or the pin.
        /// </summary>
        private void Paint(BaseShape query, IEnumerable<Feature> matches)
        {
            _matches.Clear();
            var matchIndex = 0;
            foreach (var match in matches)
            {
                _matches.SetArea("match-" + matchIndex++, match, new GeoColor(90, GeoColors.DodgerBlue), GeoColors.DodgerBlue, 2f);
            }

            _query.Clear();
            var asked = new Feature(query);
            switch (query)
            {
                case AreaBaseShape _:
                    _query.SetArea("query", asked, GeoColors.Transparent, GeoColors.White, 2f);
                    break;
                case LineBaseShape _:
                    _query.SetLine("query", asked, GeoColors.White, 2f);
                    break;
                default:
                    _query.SetPoint("query", asked, sizeInPixel: 12f, iconName: "pin");
                    break;
            }

            _ = Map.RefreshAsync();
        }
    }
}
