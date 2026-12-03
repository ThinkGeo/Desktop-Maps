using System;
using System.IO;
using System.IO.Compression;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;
using ThinkGeo.UI.Wpf;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// Draw tiles served off disk with no network: an MBTiles or PMTiles archive, vector or raster, or a folder of z/x/y images.
    /// </summary>
    public partial class OfflineTiles
    {
        private IDisposable _tiles;

        public OfflineTiles()
        {
            InitializeComponent();
            Map.MapUnit = GeographyUnit.Meter;
        }

        private async void Map_Loaded(object sender, RoutedEventArgs e)
        {
            await ShowChosenAsync();
        }

        private async void Archive_Checked(object sender, RoutedEventArgs e)
        {
            if (IsLoaded) await ShowChosenAsync();
        }

        /// <summary>
        /// A different archive is a new basemap, opened on the archive's own bounds. The basemap
        /// it replaces is disposed, and so is the archive it drew from, which the basemap does not own.
        /// </summary>
        private async Task ShowChosenAsync()
        {
            ApplyStyle.Visibility = SrcVectorMbTiles.IsChecked == true || SrcVectorPmTiles.IsChecked == true
                ? Visibility.Visible
                : Visibility.Collapsed;
            try
            {
                var (tiles, style, bounds) = await OpenChosenAsync();
                var previous = Map.Basemap;
                var previousTiles = _tiles;
                Map.Basemap = new GpuBasemap(style);
                _tiles = tiles;
                previous?.Dispose();
                previousTiles?.Dispose();
                Map.CenterPoint = bounds.GetCenterPoint();
                Map.CurrentScale = MapUtil.GetScale(Map.MapUnit, bounds, Map.MapWidth, Map.MapHeight);
                Status.Text = tiles.GetType().Name;
            }
            catch (Exception exception)
            {
                Status.Text = "Unavailable: " + exception.Message.Split('\n')[0];
            }

            await Map.RefreshAsync();
        }

        /// <summary>The line that differs: which class reads which archive.</summary>
        private async Task<(IDisposable Tiles, MapStyle Style, RectangleShape Bounds)> OpenChosenAsync()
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

            // A QGIS export of JPEGs that stops at zoom 5. It ships zipped and is unpacked once
            // into the user's own folder, since the application folder may be read-only.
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
    /// A folder of z/x/y image files as a tile source: a RasterTileSource only has to return each tile's bytes.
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
