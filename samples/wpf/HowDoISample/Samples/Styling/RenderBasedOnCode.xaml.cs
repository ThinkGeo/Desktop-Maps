using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;
using ThinkGeo.UI.Wpf;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// Three things a style document cannot hold - a clock that sweeps day and night across the world's capitals, a choropleth painted by a C# lambda, and dots generated as data - switched with SetLayerVisibility like any of the basemap's own layers.
    /// </summary>
    public partial class RenderBasedOnCode
    {
        private const string CapitalsLayer = "WorldCapitals";
        private const string StatesLayer = "states";
        private const string RampFillId = "states-fill";
        private const string RampOutlineId = "states-outline";
        private const string OwnerDotsId = "owner-dots";
        private const string RenterDotsId = "renter-dots";
        private const string ClockMode = "Clock";
        private const string RampMode = "Ramp";
        private const string DotsMode = "Dots";

        /// <summary>Housing units one dot stands for.</summary>
        private const int UnitsPerDot = 25_000;

        // A full day sweeps by in about 24 seconds; drag the slider to take over.
        private readonly DispatcherTimer _clock = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };

        private readonly List<(double Offset, string DayId, string NightId, bool? IsDay)> _zones = new();

        private MapStyle _style;
        private string _mode = ClockMode;
        private double _utcHour = DateTime.UtcNow.TimeOfDay.TotalHours;
        private bool _settingSlider;

        public RenderBasedOnCode()
        {
            InitializeComponent();

            HourSlider.Value = _utcHour;
            HourSlider.ValueChanged += (_, e) =>
            {
                if (_settingSlider) return;
                _clock.Stop();
                _utcHour = e.NewValue;
                ShowHour();
                ApplyHour();
            };

            _clock.Tick += (_, _) =>
            {
                _utcHour = (_utcHour + 0.05) % 24;
                _settingSlider = true;
                HourSlider.Value = _utcHour;
                _settingSlider = false;
                ShowHour();
                ApplyHour();
            };

            ShowHour();
            ShowMode();
        }

        private async void Map_Loaded(object sender, RoutedEventArgs e)
        {
            Map.MapUnit = GeographyUnit.Meter;
            FrameMode();

            var capitals = new FeatureSourceVectorTileSource();
            capitals.FeatureSources.Add(new ShapeFileFeatureSource(SampleShared.Shapefile("WorldCapitals.shp"))
            {
                ProjectionConverter = new ProjectionConverter(4326, 3857),
            });

            var states = new ShapeFileFeatureSource(SampleShared.Shapefile("USStates_3857.shp"));
            states.Open();
            var housing = states.GetAllFeatures(new[] { "OWNER_OCC", "RENTER_OCC" });
            states.Close();

            var stateTiles = new FeatureSourceVectorTileSource();
            stateTiles.FeatureSources.Add(StatesLayer, states);

            var dots = new FeatureSourceVectorTileSource();
            dots.FeatureSources.Add("owner", Scatter(housing, "OWNER_OCC", seed: 1));
            dots.FeatureSources.Add("renter", Scatter(housing, "RENTER_OCC", seed: 2));

            var layers = new List<StyleLayer>();
            foreach (var offset in ReadTimeZoneOffsets())
            {
                var dayId = FormattableString.Invariant($"utc{offset:+0.0;-0.0}-day");
                var nightId = FormattableString.Invariant($"utc{offset:+0.0;-0.0}-night");
                _zones.Add((offset, dayId, nightId, null));

                Func<Feature, double, bool> inZone = (feature, _) =>
                    TryReadTimezone(feature, out var value) && Math.Abs(value - offset) < 0.01;
                layers.Add(StyleLayer.CreateCircle(
                    dayId, CapitalsLayer,
                    paint: (_, _) => new CirclePaint(GeoColor.FromArgb(255, 255, 215, 0), GeoColors.Black, 8f, 2f, 1f),
                    filter: inZone));
                layers.Add(StyleLayer.CreateCircle(
                    nightId, CapitalsLayer,
                    paint: (_, _) => new CirclePaint(GeoColor.FromArgb(255, 70, 80, 95), GeoColors.Black, 8f, 2f, 1f),
                    filter: inZone));
            }

            _style = new MapStyle(ThinkGeoVectorStyles.Light, new ThinkGeoVectorTileSource(SampleShared.CloudApiKey) { VectorTileCache = new FileTileCache(SampleShared.VectorTileCacheFolder) });

            _style.AddVectorTiles(stateTiles, null, StyleLayerSlot.AboveFills,
                StyleLayer.CreateFill(RampFillId, StatesLayer,
                    paint: (feature, _) => new FillPaint(DensityColor(feature), opacity: 0.60f)),
                StyleLayer.CreateLine(RampOutlineId, StatesLayer,
                    paint: (_, zoom) => new LinePaint(GeoColors.White, zoom < 5d ? 0.6f : 1.4f, opacity: 0.9f)));
            _style.AddVectorTiles(dots, null,
                StyleLayer.CreateCircle(OwnerDotsId, "owner",
                    paint: (_, _) => new CirclePaint(GeoColor.FromHtml("#1F78B4"), GeoColors.Transparent, 1.9f)),
                StyleLayer.CreateCircle(RenterDotsId, "renter",
                    paint: (_, _) => new CirclePaint(GeoColor.FromHtml("#F07814"), GeoColors.Transparent, 1.9f)));
            _style.AddVectorTiles(capitals, null, layers.ToArray());

            ShowMode();
            Map.Basemap = new GpuBasemap(_style);

            await Map.RefreshAsync();

            // The style lists its layers once the map has opened it.
            var codeLayerIds = new HashSet<string>(_zones.SelectMany(zone => new[] { zone.DayId, zone.NightId }))
            {
                RampFillId, RampOutlineId, OwnerDotsId, RenterDotsId,
            };
            var documentLayers = _style.StyleLayers.Where(layer => !codeLayerIds.Contains(layer.Id)).ToList();
            LayerCount.Text = FormattableString.Invariant($"{documentLayers.Count} basemap layers");
            LayerList.ItemsSource = documentLayers;
        }

        private async void Mode_Checked(object sender, RoutedEventArgs e)
        {
            if (sender is RadioButton radio && radio.Tag is string mode)
            {
                _mode = mode;
                ShowMode();
                if (IsLoaded)
                {
                    FrameMode();
                    await Map.RefreshAsync();
                }
            }
        }

        private void Layer_Changed(object sender, RoutedEventArgs e)
        {
            if (sender is CheckBox { DataContext: StyleLayer layer } box)
            {
                _style.SetLayerVisibility(layer.Id, box.IsChecked == true);
            }
        }

        /// <summary>The world for the clock, the lower 48 for the states.</summary>
        private void FrameMode()
        {
            if (_mode == ClockMode)
            {
                Map.CenterPoint = new PointShape(450060, 1074670);
                Map.CurrentScale = 147914800;
            }
            else
            {
                Map.CenterPoint = new PointShape(-10800000, 4700000);
                Map.CurrentScale = 30000000;
            }
        }

        /// <summary>Shows one group of code layers and hides the others; the clock only
        /// runs while its circles are on screen.</summary>
        private void ShowMode()
        {
            if (DotsRow != null)
            {
                ClockRow.Visibility = _mode == ClockMode ? Visibility.Visible : Visibility.Collapsed;
                RampText.Visibility = _mode == RampMode ? Visibility.Visible : Visibility.Collapsed;
                DotsRow.Visibility = _mode == DotsMode ? Visibility.Visible : Visibility.Collapsed;
            }

            if (_style == null) return;

            _style.SetLayerVisibility(RampFillId, _mode == RampMode);
            _style.SetLayerVisibility(RampOutlineId, _mode == RampMode);
            _style.SetLayerVisibility(OwnerDotsId, _mode == DotsMode);
            _style.SetLayerVisibility(RenterDotsId, _mode == DotsMode);
            if (_mode == ClockMode)
            {
                ApplyHour();
                _clock.Start();
            }
            else
            {
                _clock.Stop();
                for (var i = 0; i < _zones.Count; i++)
                {
                    var zone = _zones[i];
                    _style.SetLayerVisibility(zone.DayId, false);
                    _style.SetLayerVisibility(zone.NightId, false);
                    _zones[i] = (zone.Offset, zone.DayId, zone.NightId, null);
                }
            }
        }

        /// <summary>Flips each zone between its day and night layer; only the zones
        /// whose answer changed are touched.</summary>
        private void ApplyHour()
        {
            if (_style == null || _mode != ClockMode) return;

            for (var i = 0; i < _zones.Count; i++)
            {
                var zone = _zones[i];
                var localHour = (((_utcHour + zone.Offset) % 24) + 24) % 24;
                var isDay = localHour >= 7 && localHour <= 19;
                if (zone.IsDay == isDay)
                {
                    continue;
                }

                _style.SetLayerVisibility(zone.DayId, isDay);
                _style.SetLayerVisibility(zone.NightId, !isDay);
                _zones[i] = (zone.Offset, zone.DayId, zone.NightId, isDay);
            }
        }

        /// <summary>Five-step blue ramp over people per square mile.</summary>
        private static GeoColor DensityColor(Feature feature)
        {
            var density = 0d;
            if (feature.ColumnValues.TryGetValue("POP90_SQMI", out var raw))
            {
                double.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out density);
            }

            if (density < 10d) return GeoColor.FromHtml("#EFF3FF");
            if (density < 50d) return GeoColor.FromHtml("#BDD7E7");
            if (density < 150d) return GeoColor.FromHtml("#6BAED6");
            if (density < 500d) return GeoColor.FromHtml("#3182BD");
            return GeoColor.FromHtml("#08519C");
        }

        /// <summary>
        /// One point per <see cref="UnitsPerDot"/> units, rejection-sampled inside each
        /// state. Seeded per state and category, so the pattern is identical on every
        /// run and in every tile - a dot field that re-rolled itself would be a
        /// different map each time you looked.
        /// </summary>
        private static FeatureSource Scatter(IEnumerable<Feature> states, string column, int seed)
        {
            var dots = new Collection<Feature>();
            var stateIndex = 0;
            foreach (var state in states)
            {
                stateIndex++;
                if (state.GetShape() is not AreaBaseShape area ||
                    !state.ColumnValues.TryGetValue(column, out var raw) ||
                    !double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var units))
                {
                    continue;
                }

                var wanted = (int)Math.Round(units / UnitsPerDot);
                if (wanted <= 0)
                {
                    continue;
                }

                var box = area.GetBoundingBox();
                var random = new Random((seed * 7919) + stateIndex);
                var placed = 0;

                // The attempt ceiling keeps a thin or ragged state from spinning forever.
                var attempts = 0;
                var attemptCeiling = wanted * 60;
                while (placed < wanted && attempts < attemptCeiling)
                {
                    attempts++;
                    var candidate = new PointShape(
                        box.LowerLeftPoint.X + (random.NextDouble() * box.Width),
                        box.LowerLeftPoint.Y + (random.NextDouble() * box.Height));
                    if (!area.Contains(candidate))
                    {
                        continue;
                    }

                    dots.Add(new Feature(candidate.GetWellKnownBinary(),
                        FormattableString.Invariant($"{seed}-{stateIndex}-{placed}")));
                    placed++;
                }
            }

            return new InMemoryFeatureSource(Array.Empty<FeatureSourceColumn>(), dots);
        }

        /// <summary>The offsets the data actually uses - half-hour zones included.</summary>
        private static IEnumerable<double> ReadTimeZoneOffsets()
        {
            var source = new ShapeFileFeatureSource(SampleShared.Shapefile("WorldCapitals.shp"));
            source.Open();
            var features = source.GetAllFeatures(new[] { "TIMEZONE" });
            source.Close();

            return features
                .Select(feature => TryReadTimezone(feature, out var value) ? value : double.NaN)
                .Where(value => !double.IsNaN(value))
                .Distinct()
                .OrderBy(value => value)
                .ToList();
        }

        private static bool TryReadTimezone(Feature feature, out double value)
        {
            value = 0;
            return feature?.ColumnValues != null &&
                   feature.ColumnValues.TryGetValue("TIMEZONE", out var raw) &&
                   double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        private void ShowHour() => HourLabel.Text = FormattableString.Invariant(
            $"{(int)_utcHour:00}:{(int)((_utcHour - (int)_utcHour) * 60):00}");

        private void Sample_Unloaded(object sender, RoutedEventArgs e) => _clock.Stop();
    }
}
