using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;
using ThinkGeo.UI.Wpf;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// Everything beyond a plain color: fill patterns from the classic GeoHatchStyle catalog, dashed and dash-dot lines,
    /// and icons from a classic point style and from a PNG file - each image registered with MapStyle.Images under the
    /// name the document uses.
    /// </summary>
    public partial class IconsHatchesAndDashPatterns
    {
        private readonly DispatcherTimer _applyTimer;
        private GeoHatchStyle _hatch = GeoHatchStyle.Cross;
        // Every restyle passes this same source: a document on its own has no data to draw.
        private FeatureSourceVectorTileSource _frisco;

        public IconsHatchesAndDashPatterns()
        {
            InitializeComponent();

            _applyTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
            _applyTimer.Tick += async (_, _) => { _applyTimer.Stop(); await ApplyEditorStyleAsync(); };

            HatchPicker.ItemsSource = Enum.GetValues(typeof(GeoHatchStyle)).Cast<GeoHatchStyle>()
                .OrderBy(style => style.ToString(), StringComparer.OrdinalIgnoreCase)
                .ToList();
            HatchPicker.SelectedItem = _hatch;
        }

        private void Map_Loaded(object sender, RoutedEventArgs e)
        {
            Map.MapUnit = GeographyUnit.Meter;
            Map.CenterPoint = new PointShape(-10780000, 3912000);
            Map.CurrentScale = 30000;

            // Each shapefile is a source layer, named after its file.
            _frisco = new FeatureSourceVectorTileSource();
            foreach (var file in new[] { "Streets", "Parks", "Hike_Bike", "FriscoCityLimits", "Schools", "Hotels" })
            {
                _frisco.FeatureSources.Add(new ShapeFileFeatureSource(SampleShared.Shapefile(file + ".shp"))
                {
                    ProjectionConverter = new ProjectionConverter(2276, 3857),
                });
            }

            Map.Basemap = new GpuBasemap(ComposeStyle());
            _ = Map.RefreshAsync();
        }

        private void HatchPicker_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (HatchPicker.SelectedItem is GeoHatchStyle hatch)
            {
                Pick(hatch);
            }
        }

        // Hovering a row previews it on the map; closing the list goes back to the selection.
        private void HatchRow_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (sender is ComboBoxItem { Content: GeoHatchStyle hovered })
            {
                Pick(hovered);
            }
        }

        private void HatchPicker_DropDownClosed(object sender, EventArgs e)
        {
            if (HatchPicker.SelectedItem is GeoHatchStyle hatch)
            {
                Pick(hatch);
            }
        }

        private void Editor_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!IsLoaded) return;
            _applyTimer.Stop();
            _applyTimer.Start();
        }

        // A pick applies at once; only typing in the editor waits for a pause.
        private void Pick(GeoHatchStyle hatch)
        {
            if (hatch == _hatch) return;
            _hatch = hatch;
            if (!IsLoaded) return;
            _applyTimer.Stop();
            _ = ApplyEditorStyleAsync();
        }

        // A document that does not compile changes nothing; the map keeps the last one that worked.
        private async Task ApplyEditorStyleAsync()
        {
            if (!IsLoaded) return;

            try
            {
                await Map.Basemap.SetStyleAsync(ComposeStyle());
                Status.Foreground = Brushes.LightGreen;
                Status.Text = FormattableString.Invariant($"applied at {DateTime.Now:HH:mm:ss}");
            }
            catch (Exception exception)
            {
                Status.Foreground = Brushes.Salmon;
                Status.Text = "not applied - " + exception.Message.Split('\n')[0].TrimEnd('\r');
            }
        }

        /// <summary>
        /// The document plus the three images it names. Together they are its sprite: a hatch
        /// brush stroked into a pattern tile, a classic point style drawn once, and a PNG file.
        /// </summary>
        private MapStyle ComposeStyle()
        {
            var style = new MapStyle(Editor.Text, _frisco);
            style.Images.Add("hatch", new GeoHatchBrush(_hatch, GeoColors.LightGray));
            style.Images.Add("school", new PointStyle(PointSymbolType.Star, 18, GeoBrushes.Gold, new GeoPen(GeoColors.Black, 1)));
            style.Images.Add("hotel", new GeoImage(Path.Combine(AppContext.BaseDirectory, "Resources", "marker.png")));
            ShowSwatch(style);
            return style;
        }

        private void ShowSwatch(MapStyle style)
        {
            if (!style.Images.TryGetImage("hatch", out var image, out _)) return;

            var preview = new BitmapImage();
            preview.BeginInit();
            preview.StreamSource = new MemoryStream(image.GetImageBytes());
            preview.CacheOption = BitmapCacheOption.OnLoad;
            preview.CreateOptions = BitmapCreateOptions.PreservePixelFormat;
            preview.EndInit();
            Swatch.Background = new ImageBrush(preview)
            {
                TileMode = TileMode.Tile,
                ViewportUnits = BrushMappingMode.Absolute,
                Viewport = new Rect(0, 0, preview.PixelWidth, preview.PixelHeight),
                Stretch = Stretch.Fill,
            };
        }
    }
}
