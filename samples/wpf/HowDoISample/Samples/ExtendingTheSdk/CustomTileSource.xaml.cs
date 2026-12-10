using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;
using ThinkGeo.UI.Wpf;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// Raster tiles made in code: a RasterTileSource subclass returns each tile's PNG bytes - the tile grid with every
    /// tile's z/x/y address over the basemap, or the Mandelbrot set computed for the piece each tile covers.
    /// </summary>
    public partial class CustomTileSource
    {
        private ThinkGeoVectorTileSource _basemapTiles;

        public CustomTileSource()
        {
            InitializeComponent();
        }

        private async void Map_Loaded(object sender, RoutedEventArgs e)
        {
            Map.MapUnit = GeographyUnit.Meter;
            _basemapTiles = new ThinkGeoVectorTileSource(SampleShared.CloudApiKey) { VectorTileCache = new FileTileCache(SampleShared.VectorTileCacheFolder) };
            await ShowAsync();
        }

        private async void Source_Checked(object sender, RoutedEventArgs e)
        {
            if (IsLoaded) await ShowAsync();
        }

        private async Task ShowAsync()
        {
            MapStyle style;
            if (GridSource.IsChecked == true)
            {
                // Over the basemap, above its labels.
                style = new MapStyle(ThinkGeoVectorStyles.Light, _basemapTiles)
                    .AddRaster(new TileGridTileSource(), slot: StyleLayerSlot.Top);
                Map.CenterPoint = new PointShape(-10778000, 3912000);
                Map.CurrentScale = 2_000_000;
            }
            else
            {
                style = new MapStyle()
                    .SetBackground(GeoColors.Black)
                    .AddRaster(new MandelbrotTileSource());
                Map.CenterPoint = new PointShape(0, 0);
                Map.CurrentScale = MapUtil.GetScale(Map.MapUnit, MaxExtents.SphericalMercator, Map.MapWidth, Map.MapHeight);
            }

            if (Map.Basemap == null) Map.Basemap = new GpuBasemap(style);
            else await Map.Basemap.SetStyleAsync(style);
            await Map.RefreshAsync();
        }
    }

    /// <summary>
    /// Every tile it is asked for, drawn as its outline and its z/x/y address on transparent ground.
    /// </summary>
    public sealed class TileGridTileSource : RasterTileSource
    {
        private bool _isOpen;

        public override bool IsOpen => _isOpen;

        public override Task OpenAsync(CancellationToken cancellationToken = default)
        {
            _isOpen = true;
            return Task.CompletedTask;
        }

        protected override Task<byte[]> GetTileImageAsyncCore(int zoom, long x, long y, CancellationToken cancellationToken)
        {
            return Task.Run(() =>
            {
                var size = TileMatrixSet.TileWidth;
                using var image = new GeoImage(size, size);
                var canvas = GeoCanvas.CreateDefaultGeoCanvas();
                canvas.BeginDrawing(image, TileMatrixSet.TileMatrices[zoom].GetExtent(x, y), GeographyUnit.Meter);

                // Everything is drawn in the tile's own pixels: 0,0 is its top-left corner.
                var edge = size - 1f;
                canvas.DrawLine(new[]
                {
                    new ScreenPointF(0, 0), new ScreenPointF(edge, 0), new ScreenPointF(edge, edge),
                    new ScreenPointF(0, edge), new ScreenPointF(0, 0),
                }, new GeoPen(GeoColors.Crimson, 2), DrawingLevel.LevelOne, 0, 0);
                canvas.DrawTextWithScreenCoordinate($"{zoom}/{x}/{y}", new GeoFont("Segoe UI", 14, DrawingFontStyles.Bold),
                    new GeoSolidBrush(GeoColors.Crimson), new GeoPen(GeoColors.White, 3), size / 2f, size / 2f, DrawingLevel.LabelLevel);

                canvas.EndDrawing();
                return image.GetImageBytes(GeoImageFormat.Png);
            }, cancellationToken);
        }
    }

    /// <summary>
    /// The Mandelbrot set, computed for the piece of the complex plane each tile covers. Tile 0/0/0
    /// is the square from -2.25 - 1.5i to 0.75 + 1.5i; each zoom halves the piece and asks for more
    /// iterations, so the edge stays sharp.
    /// </summary>
    public sealed class MandelbrotTileSource : RasterTileSource
    {
        private bool _isOpen;

        public override bool IsOpen => _isOpen;

        public override Task OpenAsync(CancellationToken cancellationToken = default)
        {
            _isOpen = true;
            return Task.CompletedTask;
        }

        protected override Task<byte[]> GetTileImageAsyncCore(int zoom, long x, long y, CancellationToken cancellationToken)
        {
            return Task.Run(() =>
            {
                var size = TileMatrixSet.TileWidth;
                var step = 3.0 / (size * Math.Pow(2, zoom));
                var maxIterations = 100 + (zoom * 40);
                var pixels = new GeoColor[size * size];
                for (var row = 0; row < size; row++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var imaginary = 1.5 - (((y * size) + row + 0.5) * step);
                    for (var column = 0; column < size; column++)
                    {
                        var real = -2.25 + (((x * size) + column + 0.5) * step);
                        pixels[(row * size) + column] = ColorOf(Escape(real, imaginary, maxIterations), maxIterations);
                    }
                }

                using var image = new GeoImage(size, size);
                image.SetPixels(pixels);
                return image.GetImageBytes(GeoImageFormat.Png);
            }, cancellationToken);
        }

        /// <summary>How many steps z = z² + c takes to leave the circle of radius 2, at most <paramref name="max"/>.</summary>
        private static int Escape(double real, double imaginary, int max)
        {
            double zr = 0, zi = 0;
            var n = 0;
            while (n < max && (zr * zr) + (zi * zi) <= 4)
            {
                var next = (zr * zr) - (zi * zi) + real;
                zi = (2 * zr * zi) + imaginary;
                zr = next;
                n++;
            }

            return n;
        }

        // Inside the set is black; outside, the color cycles with the escape count.
        private static GeoColor ColorOf(int n, int max)
        {
            if (n >= max) return GeoColors.Black;

            static byte Channel(double phase) => (byte)(127.5 * (1 + Math.Sin(phase)));
            var t = n * 0.15;
            return GeoColor.FromArgb(255, Channel(t + 4), Channel(t + 2), Channel(t));
        }
    }
}
