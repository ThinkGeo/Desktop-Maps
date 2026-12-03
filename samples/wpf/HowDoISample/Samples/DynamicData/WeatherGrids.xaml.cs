using System;
using System.Collections.Generic;
using System.IO;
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
    /// Two NDFD forecast grids over the US: sky cover animated hour by hour through an InMemoryGridSource, and surface wind as particles or arrows through a VectorFieldSource.
    /// </summary>
    public partial class WeatherGrids : IDisposable
    {
        private static readonly string SkyCoverPath = Path.Combine(AppContext.BaseDirectory, "Data", "Ndfd", "ds.sky.bin");

        private bool _disposed;
        private bool _showingWind;
        private bool _playing = true;
        private bool _loading;
        private int _wantedFrame;
        private float[][,] _frames;
        private string[] _frameTimes;
        private readonly MapStyle _style;
        private InMemoryGridSource _grid;
        private IReadOnlyList<ColorStop> _palette = CreatePalette("Weather Rainbow");
        private VectorFieldSource _field;
        private Task<VectorFieldSource> _fieldTask;
        private Task _gridTask;
        private readonly DispatcherTimer _timer;

        public WeatherGrids()
        {
            InitializeComponent();

            Map.MapUnit = GeographyUnit.Meter;
            _style = new MapStyle(ThinkGeoVectorStyles.Light, new ThinkGeoVectorTileSource(SampleShared.CloudApiKey) { VectorTileCache = new FileTileCache(SampleShared.VectorTileCacheFolder) });
            Map.Basemap = new GpuBasemap(_style);

            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
            _timer.Tick += (_, _) =>
            {
                // A frame still being read holds the animation, so no hour is skipped.
                if (_playing && !_loading && _frames != null)
                {
                    FrameSlider.Value = (FrameSlider.Value + 1) % _frames.Length;
                }
            };
        }

        private async void Map_Loaded(object sender, RoutedEventArgs e)
        {
            Map.CenterPoint = new PointShape(-10_700_000, 4_650_000);
            Map.CurrentScale = 25_000_000;
            await Map.RefreshAsync();
            await ShowAsync(WindChoice.IsChecked == true);
        }

        private async void Forecast_Checked(object sender, RoutedEventArgs e)
        {
            if (IsLoaded)
            {
                await ShowAsync(sender == WindChoice);
            }
        }

        /// <summary>
        /// Puts one of the two forecasts on the map and takes the other off. Each is read
        /// the first time it is asked for, so opening the sample costs one of them.
        /// </summary>
        private async Task ShowAsync(bool wind)
        {
            _showingWind = wind;
            SkyPanel.Visibility = wind ? Visibility.Collapsed : Visibility.Visible;
            WindPanel.Visibility = wind ? Visibility.Visible : Visibility.Collapsed;

            try
            {
                if (wind)
                {
                    _timer.Stop();
                    if (_grid != null)
                    {
                        _style.RemoveGridFill(_grid);
                    }

                    _field = await (_fieldTask ??= Task.Run(LoadField));

                    // Sky cover was picked again while the wind was being read.
                    if (!_showingWind || _disposed)
                    {
                        return;
                    }

                    ShowWind();
                    await Map.Basemap.SetStyleAsync(_style);
                    return;
                }

                if (_field != null)
                {
                    _style.RemoveParticleFlow(_field).RemoveVectorField(_field);
                }

                await (_gridTask ??= LoadGridAsync());

                // Wind was picked again while the forecast was being read.
                if (_showingWind || _disposed)
                {
                    return;
                }

                _style.RemoveGridFill(_grid).AddGridFill(_grid, new GridFillStyle { ColorStops = _palette });
                await Map.Basemap.SetStyleAsync(_style);
                if (_showingWind || _disposed)
                {
                    return;
                }

                ShowTime((int)FrameSlider.Value);
                _timer.Start();
            }
            catch (Exception ex)
            {
                (wind ? WindText : TimeText).Text = "Failed to load the NDFD forecast: " + ex.Message;
            }
        }

        private async Task LoadGridAsync()
        {
            var (first, times) = await Task.Run(() => (GdalGrid.ReadBand(SkyCoverPath, 1), FrameTimes(SkyCoverPath)));
            _frameTimes = times;
            _frames = new float[times.Length][,];
            _frames[0] = SkyCover(first.Values);
            _grid = new InMemoryGridSource(_frames[0], first.Extent, first.Projection);
            FrameSlider.Maximum = _frames.Length - 1;
            FrameSlider.IsEnabled = true;
            PlayButton.IsEnabled = true;
        }

        // Dragging the slider asks for an hour; the one asked for last is read off the UI
        // thread and shown, and the hours dragged past on the way are skipped.
        private async void FrameSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_grid == null || _showingWind)
            {
                return;
            }

            _wantedFrame = (int)e.NewValue;
            if (_loading)
            {
                return;
            }

            _loading = true;
            try
            {
                int index;
                do
                {
                    index = _wantedFrame;
                    _frames[index] ??= await Task.Run(() => SkyCover(GdalGrid.ReadBand(SkyCoverPath, index + 1).Values));
                }
                while (index != _wantedFrame);

                _grid.SetValues(_frames[index]);
                ShowTime(index);
            }
            catch (Exception ex)
            {
                TimeText.Text = "Failed to read the forecast hour: " + ex.Message;
            }
            finally
            {
                _loading = false;
            }
        }

        private async void Palette_Checked(object sender, RoutedEventArgs e)
        {
            _palette = CreatePalette((string)((RadioButton)sender).Content);
            if (_grid != null && !_showingWind)
            {
                _style.RemoveGridFill(_grid).AddGridFill(_grid, new GridFillStyle { ColorStops = _palette });
                await Map.Basemap.SetStyleAsync(_style);
            }
        }

        private void PlayButton_Click(object sender, RoutedEventArgs e)
        {
            _playing = !_playing;
            PlayButton.Content = _playing ? "Pause" : "Play";
        }

        private async void WindMode_Checked(object sender, RoutedEventArgs e)
        {
            if (_field != null && _showingWind)
            {
                ShowWind();
                await Map.Basemap.SetStyleAsync(_style);
            }
        }

        private void ShowWind()
        {
            _style.RemoveParticleFlow(_field).RemoveVectorField(_field);
            if (ArrowsChoice.IsChecked == true)
            {
                _style.AddVectorField(_field, new VectorFieldStyle { MaxArrows = 3000 });
                WindText.Text = "NDFD surface wind as magnitude-scaled arrows";
            }
            else
            {
                _style.AddParticleFlow(_field);
                WindText.Text = "NDFD surface wind - 65k particles advected, color is speed";
            }
        }

        private void ShowTime(int index)
        {
            TimeText.Text = _frameTimes[index] ?? "(no time)";
            HourText.Text = $"forecast hour {index + 1} of {_frames.Length}";
        }

        // Each band is one forecast hour. GdalGrid reads the band; the hour it is valid for is
        // GRIB metadata on the band, which GdalGrid does not carry, so that one item is read here.
        private static string[] FrameTimes(string path)
        {
            using var dataset = Gdal.Open(path, Access.GA_ReadOnly)
                ?? throw new InvalidOperationException("GDAL could not open " + path);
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
        /// Reads the first forecast hour of speed and direction into one
        /// VectorFieldSource, in the grid's own Lambert projection.
        /// </summary>
        private static VectorFieldSource LoadField()
        {
            var speed = GdalGrid.ReadBand(Path.Combine(AppContext.BaseDirectory, "Data", "Ndfd", "ds.wspd.tif"));
            var from = GdalGrid.ReadBand(Path.Combine(AppContext.BaseDirectory, "Data", "Ndfd", "ds.wdir.tif"));

            // A meteorological wind direction is where the wind comes FROM; the arrow
            // points where it is going.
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
        /// A stop at 1% and every 10% of sky cover, the fill blending between them;
        /// the clearer the sky, the more transparent.
        /// </summary>
        private static IReadOnlyList<ColorStop> CreatePalette(string name)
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

        public void Dispose()
        {
            _disposed = true;
            _timer.Stop();
            Map.Dispose();
        }
    }
}
