using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using OSGeo.GDAL;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;
using ThinkGeo.Gpu;
using ThinkGeo.UI.Wpf;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// US weather as layers that stack: the NEXRAD radar loop, the NDFD sky cover and wind forecasts, and NOAA's warnings and station temperatures.
    /// </summary>
    public partial class WeatherRadarGridsAndAlerts : IDisposable
    {
        private const string RadarUrlTemplate = "https://mesonet.agron.iastate.edu/data/gis/images/4326/USCOMP/n0q_{0}.png";
        private const int RadarFrameCount = 6; // n0q_5 (25 minutes ago) .. n0q_0 (now), 5-minute steps

        // The published CONUS composite: 0.005-degree pixels from (-126, 50) down to (-65, 23).
        private static readonly RectangleShape RadarExtent = new RectangleShape(-126, 50, -65, 23);

        private static readonly HttpClient HttpClient = new HttpClient();
        private static readonly string SkyCoverPath = Path.Combine(AppContext.BaseDirectory, "Data", "Ndfd", "ds.sky.bin");

        private readonly ThinkGeoVectorTileSource _basemapTiles =
            new ThinkGeoVectorTileSource(SampleShared.CloudApiKey) { VectorTileCache = new FileTileCache(SampleShared.VectorTileCacheFolder) };
        private readonly DispatcherTimer _radarTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
        private readonly DispatcherTimer _skyTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };

        // Each layer's data is read the first time the layer is switched on, and kept.
        private Task<GeoImageRasterTileSource[]> _radarTask;
        private Task<InMemoryGridSource> _skyTask;
        private Task<VectorFieldSource> _windTask;
        private Task<(FeatureSourceVectorTileSource Tiles, int Count)> _warningsTask;
        private Task<(FeatureSourceVectorTileSource Tiles, int Count)> _stationsTask;

        private MapStyle _style;
        private int _composition;
        private int _radarFrame = RadarFrameCount - 1;
        private float[][,] _skyHours;
        private string[] _skyTimes;
        private bool _skyPlaying = true;
        private bool _readingSkyHour;
        private int _wantedSkyHour;
        private string _loadError;
        private bool _disposed;

        public WeatherRadarGridsAndAlerts()
        {
            InitializeComponent();

            _radarTimer.Tick += (_, _) => ShowRadarFrame((_radarFrame + 1) % RadarFrameCount);
            _skyTimer.Tick += (_, _) =>
            {
                // A forecast hour still being read holds the animation, so no hour is skipped.
                if (_skyPlaying && !_readingSkyHour && _skyHours != null)
                {
                    SkySlider.Value = (SkySlider.Value + 1) % _skyHours.Length;
                }
            };
        }

        private async void Map_Loaded(object sender, RoutedEventArgs e)
        {
            Map.MapUnit = GeographyUnit.Meter;
            Map.CenterPoint = new PointShape(-10_650_000, 4_600_000);
            Map.CurrentScale = 25_000_000;
            Map.Basemap = new GpuBasemap(new MapStyle(ThinkGeoVectorStyles.Dark, _basemapTiles));
            await Map.RefreshAsync();
            await ShowLayersAsync();
        }

        private async void Layer_Changed(object sender, RoutedEventArgs e)
        {
            if (IsLoaded) await ShowLayersAsync();
        }

        private async void SkyRamp_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (IsLoaded) await ShowLayersAsync();
        }

        /// <summary>
        /// Reads whatever a switched-on layer still needs, then rebuilds the style with every
        /// switched-on layer. A switch can arrive while a feed is downloading: the last one wins.
        /// </summary>
        private async Task ShowLayersAsync()
        {
            var composition = ++_composition;
            _loadError = null;
            var radar = await LoadAsync(RadarLayer, "the radar", () => _radarTask ??= LoadRadarAsync());
            var sky = await LoadAsync(SkyLayer, "the sky cover forecast", () => _skyTask ??= LoadSkyAsync());
            var wind = await LoadAsync(WindLayer, "the wind forecast", () => _windTask ??= Task.Run(LoadWind));
            var warnings = await LoadAsync(WarningsLayer, "NOAA's warnings", () => _warningsTask ??= LoadNoaaAsync(new NoaaWeatherWarningsFeatureSource(), "warnings"));
            var stations = await LoadAsync(StationsLayer, "NOAA's stations", () => _stationsTask ??= LoadNoaaAsync(new NoaaWeatherStationFeatureSource(), "stations"));
            if (composition != _composition || _disposed) return;

            // Bottom to top, so a layer switched on later still lands in its place.
            var style = new MapStyle(ThinkGeoVectorStyles.Dark, _basemapTiles);
            var credits = new List<string>();
            if (sky != null)
            {
                style.AddGridFill(sky, new GridFillStyle { ColorStops = SkyRampStops(((ComboBoxItem)SkyRamp.SelectedItem).Content.ToString()) });
            }

            if (radar != null)
            {
                for (var i = 0; i < radar.Length; i++)
                {
                    style.AddRaster(radar[i], new RasterPaint(0.75f), $"radar-{i}");
                    style.SetLayerVisibility($"radar-{i}", i == _radarFrame);
                }

                credits.Add("Radar © Iowa State Mesonet");
            }

            if (wind != null)
            {
                if (WindArrows.IsChecked == true)
                {
                    style.AddVectorField(wind, new VectorFieldStyle { MaxArrows = 3000 });
                }
                else
                {
                    style.AddParticleFlow(wind);
                }
            }

            if (warnings.Tiles != null) style.AddStyle((string)Resources["WarningsStyle"], warnings.Tiles);
            if (stations.Tiles != null) style.AddStyle((string)Resources["StationsStyle"], stations.Tiles);
            if (sky != null || wind != null || warnings.Tiles != null || stations.Tiles != null) credits.Add("NOAA / National Weather Service");
            credits.Add(SampleAttribution.Default);

            _style = style;
            await Map.Basemap.SetStyleAsync(style);
            SampleAttribution.SetText(Map, string.Join(" · ", credits));

            if (radar != null) _radarTimer.Start(); else _radarTimer.Stop();
            if (sky != null) _skyTimer.Start(); else _skyTimer.Stop();
            Status.Text = _loadError ?? NoaaCounts(warnings.Tiles != null ? warnings.Count : (int?)null, stations.Tiles != null ? stations.Count : (int?)null);
        }

        /// <summary>
        /// The layer's data when its box is checked; null when it is not, or when the data
        /// cannot be read, in which case the box is unchecked and the reason shown.
        /// </summary>
        private async Task<T> LoadAsync<T>(CheckBox layer, string name, Func<Task<T>> load)
        {
            if (layer.IsChecked != true) return default;
            try
            {
                return await load();
            }
            catch (Exception ex)
            {
                _loadError = $"Could not read {name}: {ex.Message.Split('\n')[0]}";
                Status.Text = _loadError;
                layer.IsChecked = false;
                return default;
            }
        }

        private async Task<GeoImageRasterTileSource[]> LoadRadarAsync()
        {
            // One source per frame, oldest first. Stepping the loop only switches which
            // frame's layer is visible, so no frame is fetched twice and the loop never shows
            // a gap between two frames.
            var frames = new GeoImageRasterTileSource[RadarFrameCount];
            for (var i = 0; i < RadarFrameCount; i++)
            {
                RadarText.Text = FormattableString.Invariant($"Reading the radar, {i + 1} of {RadarFrameCount}…");
                var png = await HttpClient.GetByteArrayAsync(string.Format(RadarUrlTemplate, RadarFrameCount - 1 - i));

                // The mosaic is a black-backed palette PNG; black is its "no echo".
                frames[i] = new GeoImageRasterTileSource(png, RadarExtent, new Projection(4326)) { TransparentColor = GeoColors.Black };
            }

            ShowRadarTime();
            return frames;
        }

        private void ShowRadarFrame(int frame)
        {
            _style.SetLayerVisibility($"radar-{_radarFrame}", false);
            _style.SetLayerVisibility($"radar-{frame}", true);
            _radarFrame = frame;
            ShowRadarTime();
        }

        private void ShowRadarTime()
        {
            var minutesAgo = (RadarFrameCount - 1 - _radarFrame) * 5;
            RadarText.Text = minutesAgo == 0
                ? "NEXRAD composite - now"
                : FormattableString.Invariant($"NEXRAD composite - {minutesAgo} minutes ago");
        }

        private async Task<InMemoryGridSource> LoadSkyAsync()
        {
            var (first, times) = await Task.Run(() => (GdalGrid.ReadBand(SkyCoverPath, 1), SkyCoverTimes()));
            _skyTimes = times;
            _skyHours = new float[times.Length][,];
            _skyHours[0] = SkyCover(first.Values);
            SkySlider.Maximum = _skyHours.Length - 1;
            SkySlider.IsEnabled = true;
            SkyPlayButton.IsEnabled = true;
            ShowSkyTime(0);
            return new InMemoryGridSource(_skyHours[0], first.Extent, first.Projection);
        }

        // Dragging the slider asks for an hour; the one asked for last is read off the UI
        // thread and shown, and the hours dragged past on the way are skipped.
        private async void SkySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_skyTask == null || !_skyTask.IsCompletedSuccessfully) return;

            _wantedSkyHour = (int)e.NewValue;
            if (_readingSkyHour) return;

            _readingSkyHour = true;
            try
            {
                int hour;
                do
                {
                    hour = _wantedSkyHour;
                    _skyHours[hour] ??= await Task.Run(() => SkyCover(GdalGrid.ReadBand(SkyCoverPath, hour + 1).Values));
                }
                while (hour != _wantedSkyHour);

                _skyTask.Result.SetValues(_skyHours[hour]);
                ShowSkyTime(hour);
            }
            catch (Exception ex)
            {
                SkyTimeText.Text = "Could not read the forecast hour: " + ex.Message;
            }
            finally
            {
                _readingSkyHour = false;
            }
        }

        private void SkyPlayButton_Click(object sender, RoutedEventArgs e)
        {
            _skyPlaying = !_skyPlaying;
            SkyPlayButton.Content = _skyPlaying ? "Pause" : "Play";
        }

        private void ShowSkyTime(int hour)
        {
            SkyTimeText.Text = _skyTimes[hour] ?? "(no time)";
            SkyHourText.Text = $"forecast hour {hour + 1} of {_skyHours.Length}";
        }

        // Each band is one forecast hour. GdalGrid reads the band; the hour it is valid for is
        // GRIB metadata on the band, which GdalGrid does not carry, so that one item is read here.
        private static string[] SkyCoverTimes()
        {
            using var dataset = Gdal.Open(SkyCoverPath, Access.GA_ReadOnly)
                ?? throw new InvalidOperationException("GDAL could not open " + SkyCoverPath);
            var times = new string[dataset.RasterCount];
            for (var i = 0; i < times.Length; i++)
            {
                using var band = dataset.GetRasterBand(i + 1);
                var meta = band.GetMetadataItem("GRIB_VALID_TIME", string.Empty);
                if (!string.IsNullOrEmpty(meta) && long.TryParse(meta.Split(' ')[0].Trim(), out var unixSeconds))
                {
                    times[i] = DateTimeOffset.FromUnixTimeSeconds(unixSeconds).UtcDateTime.ToString("yyyy-MM-dd HH:mm 'UTC'");
                }
            }

            return times;
        }

        // GRIB sky cover is a percentage, 1..100; 0 and anything above 100 is no data,
        // which the grid draws as nothing.
        private static float[,] SkyCover(float[,] band)
        {
            var values = new float[band.GetLength(0), band.GetLength(1)];
            for (var row = 0; row < values.GetLength(0); row++)
            {
                for (var column = 0; column < values.GetLength(1); column++)
                {
                    var v = band[row, column];
                    values[row, column] = float.IsNaN(v) || v <= 0 || v > 100 ? float.NaN : v;
                }
            }

            return values;
        }

        /// <summary>
        /// A stop at 1% and every 10% of sky cover, the fill blending between them; the
        /// clearer the sky, the more transparent.
        /// </summary>
        private static IReadOnlyList<ColorStop> SkyRampStops(string name)
        {
            var (colors, clearAlpha, alphaRange) = name switch
            {
                "Cloud Gray" => (new[] { new byte[] { 200, 215, 230 }, new byte[] { 130, 145, 160 } }, 0, 210),
                "Warm Tones" => (new[] { new byte[] { 255, 245, 180 }, new byte[] { 255, 200, 0 }, new byte[] { 240, 100, 0 }, new byte[] { 180, 0, 0 } }, 40, 195),
                "Cool Tones" => (new[] { new byte[] { 190, 230, 255 }, new byte[] { 0, 190, 240 }, new byte[] { 0, 80, 200 }, new byte[] { 0, 10, 110 } }, 40, 195),
                "Viridis" => (new[] { new byte[] { 68, 1, 84 }, new byte[] { 59, 82, 139 }, new byte[] { 33, 145, 140 }, new byte[] { 94, 201, 98 }, new byte[] { 253, 231, 37 } }, 50, 185),
                _ => (new[] { new byte[] { 24, 64, 196 }, new byte[] { 0, 174, 239 }, new byte[] { 0, 186, 124 }, new byte[] { 246, 224, 52 }, new byte[] { 246, 143, 31 }, new byte[] { 214, 37, 35 } }, 48, 180),
            };

            var stops = new List<ColorStop>();
            foreach (var percent in new[] { 1, 10, 20, 30, 40, 50, 60, 70, 80, 90, 100 })
            {
                var ratio = percent / 100d;
                stops.Add(new ColorStop(percent, Lerp(colors, ratio, (byte)(clearAlpha + (ratio * alphaRange)))));
            }

            return stops;
        }

        private static GeoColor Lerp(byte[][] stops, double ratio, byte alpha)
        {
            var scaled = ratio * (stops.Length - 1);
            var lo = Math.Max(0, Math.Min(stops.Length - 1, (int)Math.Floor(scaled)));
            var hi = Math.Min(stops.Length - 1, lo + 1);
            var t = scaled - lo;
            return GeoColor.FromArgb(
                alpha,
                (byte)(stops[lo][0] + (t * (stops[hi][0] - stops[lo][0]))),
                (byte)(stops[lo][1] + (t * (stops[hi][1] - stops[lo][1]))),
                (byte)(stops[lo][2] + (t * (stops[hi][2] - stops[lo][2]))));
        }

        /// <summary>
        /// The first forecast hour of surface wind speed and direction as one
        /// VectorFieldSource, in the grid's own Lambert projection.
        /// </summary>
        private static VectorFieldSource LoadWind()
        {
            var speed = GdalGrid.ReadBand(Path.Combine(AppContext.BaseDirectory, "Data", "Ndfd", "ds.wspd.tif"));
            var from = GdalGrid.ReadBand(Path.Combine(AppContext.BaseDirectory, "Data", "Ndfd", "ds.wdir.tif"));

            // A meteorological wind direction is where the wind comes FROM; the arrow points
            // where it is going.
            var rows = speed.Values.GetLength(0);
            var columns = speed.Values.GetLength(1);
            var flow = new FlowVector[rows, columns];
            for (var row = 0; row < rows; row++)
            {
                for (var column = 0; column < columns; column++)
                {
                    flow[row, column] = FlowVector.FromSpeedDirection(speed.Values[row, column], (from.Values[row, column] + 180f) % 360f);
                }
            }

            return new VectorFieldSource(flow, speed.Extent, speed.Projection);
        }

        /// <summary>
        /// A NOAA feed downloads its current data when it opens; it is then cut into tiles
        /// like any FeatureSource.
        /// </summary>
        private static async Task<(FeatureSourceVectorTileSource Tiles, int Count)> LoadNoaaAsync(FeatureSource feed, string name)
        {
            feed.ProjectionConverter = new ProjectionConverter(4326, 3857);
            var count = await Task.Run(() =>
            {
                feed.Open();
                return feed.GetCount();
            });

            var tiles = new FeatureSourceVectorTileSource();
            tiles.FeatureSources.Add(name, feed);
            return (tiles, (int)count);
        }

        private static string NoaaCounts(int? warnings, int? stations)
        {
            var parts = new List<string>();
            if (warnings == 0) parts.Add("No weather warnings in effect right now.");
            else if (warnings != null) parts.Add(FormattableString.Invariant($"{warnings} warning areas in effect."));
            if (stations != null) parts.Add(FormattableString.Invariant($"{stations} stations reporting."));
            return string.Join(" ", parts);
        }

        public void Dispose()
        {
            _disposed = true;
            _radarTimer.Stop();
            _skyTimer.Stop();
            Map.Dispose();
            if (_radarTask != null && _radarTask.IsCompletedSuccessfully)
            {
                foreach (var frame in _radarTask.Result) frame.Dispose();
            }
        }
    }
}
