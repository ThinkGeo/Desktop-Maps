using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Threading;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;
using ThinkGeo.Gpu;
using ThinkGeo.UI.Wpf;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// Transform a shape - buffer, simplify, rotate, scale, translate, convex hull, envelope, intersection, difference or union - or measure it - area, perimeter, center point, shortest line, a stretch of its boundary - with one call on the shape.
    /// </summary>
    public partial class ShapeOperations
    {
        private static readonly GeoColor SourceColor = new GeoColor(128, GeoColors.LightOrange);
        private static readonly GeoColor ResultColor = new GeoColor(96, GeoColors.Green);
        private static readonly GeoColor RegionColor = new GeoColor(64, GeoColors.DodgerBlue);

        // One color per piece, so the pieces a union merges can be told apart.
        private static readonly GeoColor[] PieceColors = { SourceColor, new GeoColor(128, GeoColors.MediumPurple) };

        // The area the intersection and difference work against, drawn in blue.
        private readonly PolygonShape _westRegion = new PolygonShape(
            "POLYGON((-10780139 3918539, -10780206 3915600, -10780037 3913978, -10779176 3913336, " +
            "-10778280 3911934, -10778263 3910684, -10778382 3909569, -10778280 3907356, " +
            "-10785595 3904045, -10786034 3904822, -10786001 3908150, -10785933 3909315, " +
            "-10786001 3911275, -10785832 3914485, -10785832 3917728, -10785460 3919012, " +
            "-10782233 3918995, -10780139 3918539))");

        private readonly DynamicSource _sourceArea = new DynamicSource();
        private readonly DynamicSource _regionArea = new DynamicSource();
        private readonly DynamicSource _result = new DynamicSource();
        private readonly DispatcherTimer _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };

        // The other end of the shortest line, moved by clicking the map; it starts outside the piece.
        private PointShape _target = new PointShape(-10772000, 3912000);

        private Collection<Feature> _pieces;
        private double _phase;
        private bool _initialized;
        private bool _merged;

        public ShapeOperations()
        {
            InitializeComponent();
        }

        private async void Map_Loaded(object sender, RoutedEventArgs e)
        {
            Map.MapUnit = GeographyUnit.Meter;

            var style = new MapStyle(ThinkGeoVectorStyles.Dark, new ThinkGeoVectorTileSource(SampleShared.CloudApiKey) { VectorTileCache = new FileTileCache(SampleShared.VectorTileCacheFolder) })
                .AddDynamic(_sourceArea).AddDynamic(_regionArea).AddDynamic(_result);

            // The point markers are drawn as the images registered under the icon names they ask for.
            style.Images.Add("target", PointStyle.CreateSimpleCircleStyle(GeoColors.Blue, 14, GeoColors.White, 3));
            style.Images.Add("measured", PointStyle.CreateSimpleCircleStyle(GeoColors.LimeGreen, 12, GeoColors.White, 3));
            Map.Basemap = new GpuBasemap(style);

            // Two polygons do not need a tile pipeline: read once and kept.
            var source = new ShapeFileFeatureSource(SampleShared.Shapefile("FriscoCityLimitsDivided.shp"))
            {
                ProjectionConverter = new ProjectionConverter(2276, 3857),
            };
            source.Open();
            _pieces = source.GetAllFeatures(ReturningColumnsType.NoColumns);
            var bounds = source.GetBoundingBox();
            source.Close();

            Map.CenterPoint = bounds.GetCenterPoint();
            Map.CurrentScale = MapUtil.GetScale(Map.MapUnit, bounds, Map.MapWidth, Map.MapHeight) * 1.5;

            _timer.Tick += (s, args) => Advance();

            _initialized = true;
            ShowOperation();
            await Map.RefreshAsync();
        }

        private void Map_MapClick(object sender, MapClickMapViewEventArgs e)
        {
            _target = e.WorldLocation;
            if (MeaShortest.IsChecked == true) Apply();
        }

        private void Operation_Checked(object sender, RoutedEventArgs e) => ShowOperation();

        private void Parameter_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e) => Apply();

        private void Animate_Changed(object sender, RoutedEventArgs e) => SyncAnimation();

        /// <summary>
        /// The pieces are adjacent, so their union keeps their outline: what shows the merge
        /// is two shapes in two colors becoming one shape in one color.
        /// </summary>
        private void MergeOne_Click(object sender, RoutedEventArgs e)
        {
            _merged = true;
            Apply();
        }

        private void MergeReset_Click(object sender, RoutedEventArgs e)
        {
            _merged = false;
            Apply();
        }

        private void Sample_Unloaded(object sender, RoutedEventArgs e)
        {
            _timer.Stop();
        }

        /// <summary>
        /// Reveals the parameters the chosen operation takes - most take none - and runs it.
        /// </summary>
        private void ShowOperation()
        {
            if (!_initialized) return;

            var (first, firstValue, second, secondValue) = Parameters();
            ParameterPanel.Visibility = first == null ? Visibility.Collapsed : Visibility.Visible;
            if (first != null)
            {
                ParameterLabel.Text = first;
                ParameterBox.Text = firstValue.ToString(CultureInfo.InvariantCulture);
            }

            SecondParameterLabel.Visibility = SecondParameterBox.Visibility =
                second == null ? Visibility.Collapsed : Visibility.Visible;
            if (second != null)
            {
                SecondParameterLabel.Text = second;
                SecondParameterBox.Text = secondValue.ToString(CultureInfo.InvariantCulture);
            }

            _merged = false;
            _phase = 0;
            SyncAnimation();
            Apply();
        }

        /// <summary>
        /// Runs the timer while the box is ticked and the chosen operation has a number to sweep.
        /// </summary>
        private void SyncAnimation()
        {
            if (!_initialized) return;

            if (Animate.IsChecked == true && ParameterPanel.Visibility == Visibility.Visible)
            {
                _timer.Start();
            }
            else
            {
                _timer.Stop();
            }
        }

        /// <summary>
        /// The labels and default values of the numbers the chosen operation takes.
        /// </summary>
        private (string First, double FirstValue, string Second, double SecondValue) Parameters()
        {
            if (OpBuffer.IsChecked == true) return ("Distance (meters)", 1000, null, 0);
            if (OpSimplify.IsChecked == true) return ("Tolerance (meters)", 500, null, 0);
            if (OpRotate.IsChecked == true) return ("Degrees", 90, null, 0);
            if (OpScale.IsChecked == true) return ("Percentage", 50, null, 0);
            if (OpTranslate.IsChecked == true) return ("X offset (meters)", 3000, "Y offset (meters)", 3000);
            if (MeaStretch.IsChecked == true) return ("Start this far along (meters)", 0, "and run this far (meters)", 5000);
            return (null, 0, null, 0);
        }

        /// <summary>
        /// The sweep each operation's number runs through, and whether it wraps or
        /// bounces. A rotation that bounced would rock rather than turn.
        /// </summary>
        private (double From, double To, bool Wraps) Sweep()
        {
            if (OpBuffer.IsChecked == true) return (100, 4000, false);
            if (OpSimplify.IsChecked == true) return (0, 4000, false);
            if (OpRotate.IsChecked == true) return (0, 360, true);
            if (OpScale.IsChecked == true) return (20, 200, false);
            if (MeaStretch.IsChecked == true) return (0, 50000, true);
            return (-6000, 6000, false);
        }

        /// <summary>
        /// Moves the number one step along its sweep and writes it to the box, whose
        /// TextChanged runs the operation - the same path a typed value takes.
        /// </summary>
        private void Advance()
        {
            var (from, to, wraps) = Sweep();
            _phase = (_phase + 0.006) % 1.0;

            var travel = wraps ? _phase : 1 - Math.Abs((2 * _phase) - 1);
            ParameterBox.Text = (from + ((to - from) * travel)).ToString("0", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Runs the chosen operation and draws what it read beside what it returned.
        /// </summary>
        private void Apply()
        {
            if (!_initialized) return;

            var piece = _pieces[0];
            var shape = piece.GetShape();
            var union = OpUnion.IsChecked == true;
            var paired = OpIntersection.IsChecked == true || OpDifference.IsChecked == true;
            var measured = MeaArea.IsChecked == true || MeaPerimeter.IsChecked == true || MeaCenter.IsChecked == true ||
                           MeaShortest.IsChecked == true || MeaStretch.IsChecked == true;

            // A half-typed number is one the user is still writing, not an error: the operation's default stands in.
            var (_, firstDefault, _, secondDefault) = Parameters();
            var parameter = double.TryParse(ParameterBox.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var typed) ? typed : firstDefault;
            var secondParameter = double.TryParse(SecondParameterBox.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var typedSecond) ? typedSecond : secondDefault;

            BaseShape result;
            if (OpBuffer.IsChecked == true) result = shape.Buffer(parameter, GeographyUnit.Meter, DistanceUnit.Meter);
            else if (OpSimplify.IsChecked == true) result = AreaBaseShape.Simplify((AreaBaseShape)shape, parameter, SimplificationType.DouglasPeucker);
            else if (OpRotate.IsChecked == true) result = BaseShape.Rotate(shape, shape.GetCenterPoint(), (float)parameter);
            else if (OpScale.IsChecked == true) result = BaseShape.ScaleTo(shape, parameter / 100.0);
            else if (OpTranslate.IsChecked == true) result = BaseShape.TranslateByOffset(shape, parameter, secondParameter, GeographyUnit.Meter, DistanceUnit.Meter);
            else if (OpConvexHull.IsChecked == true) result = piece.GetConvexHull().GetShape();
            else if (OpEnvelope.IsChecked == true) result = shape.GetBoundingBox();
            else if (OpIntersection.IsChecked == true) result = ((AreaBaseShape)shape).GetIntersection(_westRegion);
            else if (OpDifference.IsChecked == true) result = ((AreaBaseShape)shape).GetDifference(_westRegion);
            else if (union) result = _merged ? AreaBaseShape.Union(_pieces) : null;
            else result = Measure((AreaBaseShape)shape, parameter, secondParameter);

            _sourceArea.Clear();
            if (union && !_merged)
            {
                for (var i = 0; i < _pieces.Count; i++)
                {
                    _sourceArea.SetArea("piece-" + i, _pieces[i], PieceColors[i % PieceColors.Length]);
                }
            }
            else if (!union)
            {
                _sourceArea.SetArea("source", new Feature(shape), SourceColor);
            }

            _regionArea.Clear();
            if (paired)
            {
                _regionArea.SetArea("region", new Feature(_westRegion), RegionColor);
            }

            _result.Clear();
            switch (result)
            {
                case AreaBaseShape:
                    _result.SetArea("result", new Feature(result), ResultColor, GeoColors.LimeGreen, 2f);
                    break;
                case LineBaseShape:
                    _result.SetLine("result", new Feature(result), GeoColors.LimeGreen, 5f);
                    break;
                case PointShape:
                    _result.SetPoint("result", new Feature(result), sizeInPixel: 16f, iconName: "measured");
                    break;
            }

            if (MeaShortest.IsChecked == true)
            {
                _result.SetPoint("target", new Feature(_target), sizeInPixel: 18f, iconName: "target");
            }

            Result.Visibility = measured ? Visibility.Visible : Visibility.Collapsed;

            if (union)
            {
                UnionCount.Text = _merged
                    ? _pieces.Count + " shapes became " + ((MultipolygonShape)result).Polygons.Count + " - one color, one outline"
                    : _pieces.Count + " separate shapes, each its own color";
                MergeOne.IsEnabled = !_merged;
                MergeReset.IsEnabled = _merged;
            }
        }

        /// <summary>
        /// Measures the piece and writes the answer to the readout. Each measurement is given
        /// the map's projection, web mercator, so it answers in distances on the ground.
        /// </summary>
        private BaseShape Measure(AreaBaseShape shape, double start, double run)
        {
            var mercator = new Projection(3857);
            var outer = shape is MultipolygonShape multipolygon ? multipolygon.Polygons[0].OuterRing : ((PolygonShape)shape).OuterRing;
            var boundary = new LineShape(outer.Vertices);

            if (MeaArea.IsChecked == true)
            {
                Result.Text = shape.GetArea(mercator, AreaUnit.SquareKilometers).ToString("f3", CultureInfo.InvariantCulture) + " sq km";
                return shape;
            }

            if (MeaPerimeter.IsChecked == true)
            {
                Result.Text = shape.GetPerimeter(mercator, DistanceUnit.Kilometer).ToString("f3", CultureInfo.InvariantCulture) + " km";
                return boundary;
            }

            if (MeaCenter.IsChecked == true)
            {
                var center = shape.GetCenterPoint();
                var toLonLat = new ProjectionConverter(3857, 4326);
                toLonLat.Open();
                var lonLat = (PointShape)toLonLat.ConvertToExternalProjection(center);
                toLonLat.Close();
                Result.Text = "lon " + lonLat.X.ToString("f5", CultureInfo.InvariantCulture) +
                              ", lat " + lonLat.Y.ToString("f5", CultureInfo.InvariantCulture);
                return center;
            }

            if (MeaShortest.IsChecked == true)
            {
                if (shape.Contains(_target))
                {
                    Result.Text = "Inside the shape - click outside it";
                    return null;
                }

                var line = shape.GetShortestLineTo(_target, GeographyUnit.Meter);
                Result.Text = line.GetLength(mercator, DistanceUnit.Kilometer).ToString("f3", CultureInfo.InvariantCulture) + " km";
                return line;
            }

            var stretch = boundary.GetLineOnALine(StartingPoint.FirstPoint, start, run, mercator, DistanceUnit.Meter);
            var length = stretch?.GetLength(mercator, DistanceUnit.Meter) ?? 0;
            Result.Text = length > 0
                ? length.ToString("f0", CultureInfo.InvariantCulture) + " m of it"
                : "Nothing there - the boundary is " + boundary.GetLength(mercator, DistanceUnit.Meter).ToString("f0", CultureInfo.InvariantCulture) + " m long";
            return length > 0 ? stretch : null;
        }
    }
}
