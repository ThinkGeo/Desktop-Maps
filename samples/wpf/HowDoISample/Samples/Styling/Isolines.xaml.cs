using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;
using ThinkGeo.Gpu;
using ThinkGeo.UI.Wpf;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// Contour lines interpolated from scattered point values, labeled, with optional filled bands.
    /// </summary>
    public partial class Isolines
    {
        private readonly MapStyle _style;
        private readonly Dictionary<PointShape, double> _points;
        private readonly RectangleShape _dataBounds;
        private PointValueSource _isolineSource;

        public Isolines()
        {
            InitializeComponent();

            Map.MapUnit = GeographyUnit.Meter;
            Map.IsTiltEnabled = true;

            _points = LoadCsv(Path.Combine(AppContext.BaseDirectory, "Data", "Csv", "Frisco_Mosquitos.csv"));
            var xs = _points.Keys.Select(p => p.X).ToList();
            var ys = _points.Keys.Select(p => p.Y).ToList();
            _dataBounds = new RectangleShape(xs.Min(), ys.Max(), xs.Max(), ys.Min());

            var pointTiles = new FeatureSourceVectorTileSource();
            pointTiles.FeatureSources.Add("points", new InMemoryFeatureSource(
                Array.Empty<FeatureSourceColumn>(), _points.Keys.Select(point => new Feature(point)).ToList()));

            _style = new MapStyle(ThinkGeoVectorStyles.Dark, new ThinkGeoVectorTileSource(SampleShared.CloudApiKey) { VectorTileCache = new FileTileCache(SampleShared.VectorTileCacheFolder) })
                .AddStyle((string)FindResource("DataPointsStyle"), pointTiles);
            Map.Basemap = new GpuBasemap(_style);
        }

        private async void Map_Loaded(object sender, RoutedEventArgs e)
        {
            var start = (RectangleShape)_dataBounds.CloneDeep();
            start.ScaleUp(60);
            Map.CenterPoint = start.GetCenterPoint();
            Map.CurrentScale = MapUtil.GetScale(Map.MapUnit, start, Map.MapWidth, Map.MapHeight);
            ApplyIsolines();
            await Map.RefreshAsync();
        }

        private void Toggle_Changed(object sender, RoutedEventArgs e) => ApplyIsolines();

        private void Slider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e) => ApplyIsolines();

        private void PointToggle_Changed(object sender, RoutedEventArgs e)
        {
            if (IsLoaded)
            {
                _style.SetLayerVisibility("data-points", PointToggle.IsChecked == true);
            }
        }

        private void ApplyIsolines()
        {
            if (!IsLoaded) return;

            // Breaks over the data, colored light blue to red.
            var levels = IsoLineLayer.GetIsoLineLevels(_points, (int)LevelSlider.Value);
            var colors = GeoColor.GetColorsInQualityFamily(
                GeoColor.FromHtml("#4EA8FF"), GeoColors.Red, levels.Count, ColorWheelDirection.Clockwise);

            var display = new IsolineStyle
            {
                Levels = levels.Select((level, i) => new ColorStop(level, colors[i])).ToList(),
                LineWidthInPixel = (float)WidthSlider.Value,
                FillOpacity = FillToggle.IsChecked == true ? 0.45f : 0f,
                ShowLabels = LabelToggle.IsChecked == true,
                LabelEveryNthLevel = 2,
                LabelColor = GeoColor.FromHtml("#E7E9EC"),
                LabelHaloColor = GeoColor.FromHtml("#1E2329"),
            };

            // The document did not change, so SetStyleAsync only re-sends the isoline
            // registration; no tile is rebuilt.
            if (_isolineSource != null)
            {
                _style.RemoveIsolines(_isolineSource);
            }

            _isolineSource = new PointValueSource(_points)
            {
                Power = PowerSlider.Value,
                SearchRadius = RadiusSlider.Value * _dataBounds.Width,
            };
            _style.AddIsolines(_isolineSource, display);
            _ = Map.Basemap.SetStyleAsync(_style);

            Status.Text = FormattableString.Invariant($"{_points.Count:N0} points, {levels.Count} levels");
        }

        private static Dictionary<PointShape, double> LoadCsv(string path)
        {
            var points = new Dictionary<PointShape, double>();
            foreach (var line in File.ReadLines(path))
            {
                var parts = line.Split(',');
                if (parts.Length < 3)
                {
                    continue;
                }

                points[new PointShape(
                    double.Parse(parts[0], CultureInfo.InvariantCulture),
                    double.Parse(parts[1], CultureInfo.InvariantCulture))] =
                    double.Parse(parts[2], CultureInfo.InvariantCulture);
            }

            return points;
        }
    }
}