using System;
using System.IO;
using System.IO.Compression;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;
using ThinkGeo.Gpu;
using ThinkGeo.UI.Wpf;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// Tiles served off disk with no network: an MBTiles or PMTiles archive, vector or
    /// raster, or a plain folder of z/x/y images. Opening the archive is one line; a
    /// vector archive brings a style document that says how to draw it - or shows as
    /// bare geometry without one - and a raster archive is the picture itself.
    /// </summary>
    public partial class OfflineTiles
    {
        private bool _ready;

        public OfflineTiles()
        {
            InitializeComponent();
            Map.MapUnit = GeographyUnit.Meter;
        }

        private async void Map_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (_ready || e.NewSize.Width <= 0 || e.NewSize.Height <= 0) return;

            _ready = true;
            await ShowChosenAsync();
        }

        private async void Archive_Checked(object sender, RoutedEventArgs e)
        {
            if (_ready) await ShowChosenAsync();
        }

        /// <summary>
        /// A different archive is a different basemap - nothing carries over - so each
        /// choice is a new one, opened at the archive's own extent. The basemap it replaces
        /// is handed back, and disposed.
        /// </summary>
        private async Task ShowChosenAsync()
        {
            ApplyStyle.Visibility = SrcVectorMbTiles.IsChecked == true || SrcVectorPmTiles.IsChecked == true
                ? Visibility.Visible
                : Visibility.Collapsed;
            try
            {
                var (tiles, style, extent) = await OpenChosenAsync();
                var previous = Map.Basemap;
                Map.Basemap = new GpuBasemap(style);
                previous?.Dispose();
                Map.CurrentExtent = extent;
                Status.Text = tiles.GetType().Name;
            }
            catch (Exception exception)
            {
                Status.Text = "Unavailable: " + exception.Message.Split('\n')[0];
            }

            await Map.RefreshAsync();
        }

        /// <summary>The line that differs: which class reads which archive.</summary>
        private async Task<(object Tiles, MapStyle Style, RectangleShape Extent)> OpenChosenAsync()
        {
            if (SrcVectorMbTiles.IsChecked == true)
            {
                var tiles = new MbTilesVectorTileSource(Path.Combine(AppContext.BaseDirectory, "Data", "Mbtiles", "maplibre.mbtiles"));
                await tiles.OpenAsync();
                // The archive's own style document, or - with the box unchecked - the default
                // look, which draws every layer of the archive by its geometry.
                var style = ApplyStyle.IsChecked == true
                    ? new MapStyle().AddStyle(Path.Combine(AppContext.BaseDirectory, "Data", "Mbtiles", "style.json"), tiles)
                    : new MapStyle().AddVectorTiles(tiles);
                return (tiles, style, tiles.GetBoundingBox());
            }

            if (SrcVectorPmTiles.IsChecked == true)
            {
                var tiles = new PmTilesVectorTileSource(Path.Combine(AppContext.BaseDirectory, "Data", "Pmtiles", "frisco.pmtiles"));
                await tiles.OpenAsync();
                var style = ApplyStyle.IsChecked == true
                    ? new MapStyle().AddStyle(Path.Combine(AppContext.BaseDirectory, "Data", "Pmtiles", "style.json"), tiles)
                    : new MapStyle().AddVectorTiles(tiles);
                return (tiles, style, tiles.GetBoundingBox());
            }

            // The raster archives are opened before they are handed over: open is where
            // they read their own zoom range, so the renderer stretches the last level
            // instead of asking for levels the file does not have.
            if (SrcRasterMbTiles.IsChecked == true)
            {
                var tiles = new MbTilesRasterTileSource(Path.Combine(AppContext.BaseDirectory, "Data", "Mbtiles", "test.mbtiles"));
                await tiles.OpenAsync();
                return (tiles, new MapStyle().AddRaster(tiles), MaxExtents.SphericalMercator);
            }

            if (SrcRasterPmTiles.IsChecked == true)
            {
                var tiles = new PmTilesRasterTileSource(Path.Combine(AppContext.BaseDirectory, "Data", "Pmtiles", "stamen_toner.pmtiles"));
                await tiles.OpenAsync();
                return (tiles, new MapStyle().AddRaster(tiles), MaxExtents.SphericalMercator);
            }

            // The shape any tile writer produces: z/x/y image files. This folder came
            // out of QGIS as JPEGs and stops at zoom 5; it ships zipped and is unpacked
            // once into the user's own folder, since the application folder may be
            // read-only.
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "ThinkGeo", "HowDoI", "OfflineTiles", "OSM_Tiles_z0-z5_Created_By_QGIS");
            if (!Directory.Exists(folder))
            {
                ZipFile.ExtractToDirectory(Path.Combine(AppContext.BaseDirectory, "Data", "OSM_Tiles_z0-z5_Created_By_QGIS.zip"), folder);
            }

            var files = new FolderRasterTileSource(folder, ".jpg", maxZoom: 5);
            return (files, new MapStyle().AddRaster(files), MaxExtents.SphericalMercator);
        }
    }

    /// <summary>
    /// A folder of z/x/y image files as a tile source. There is no SDK class for this
    /// because there is nothing to it: the contract is one method.
    /// </summary>
    internal sealed class FolderRasterTileSource : RasterTileSource
    {
        private readonly string _root;
        private readonly string _extension;

        public FolderRasterTileSource(string root, string extension, int maxZoom)
        {
            _root = root;
            _extension = extension;
            SetDataZoomRange(0, maxZoom);
        }

        public override bool IsOpen => true;

        public override Task OpenAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        protected override Task<byte[]> GetTileImageAsyncCore(int zoom, long x, long y, CancellationToken cancellationToken)
        {
            var path = Path.Combine(_root, zoom.ToString(), x.ToString(), y + _extension);
            return Task.FromResult(File.Exists(path) ? File.ReadAllBytes(path) : null);
        }
    }
}
