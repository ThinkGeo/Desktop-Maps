using System;
using System.IO;
using System.Windows;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;
using ThinkGeo.UI.Wpf;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// Draw a raster file - GeoTIFF, JPEG 2000, MrSID, or a plain JPEG with its world file - over the basemap.
    /// </summary>
    public partial class RasterFileFormats
    {
        // One basemap source for the life of the sample: a restyle keeps the sources it
        // recognizes, so the basemap holds still while the image above it changes.
        private readonly ThinkGeoVectorTileSource _cloud =
            new ThinkGeoVectorTileSource(SampleShared.CloudApiKey) { VectorTileCache = new FileTileCache(SampleShared.VectorTileCacheFolder) };

        private RasterTileSource _current;

        public RasterFileFormats()
        {
            InitializeComponent();
            Map.MapUnit = GeographyUnit.Meter;
        }

        private async void Map_Loaded(object sender, RoutedEventArgs e)
        {
            Map.Basemap = new GpuBasemap(ComposeStyle());
            ShowChosenArea();
            await Map.RefreshAsync();
        }

        private async void Format_Checked(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded) return;

            // Restyle in place: a new basemap starts from an empty scene, which flashes.
            var retired = _current;
            await Map.Basemap.SetStyleAsync(ComposeStyle());
            ShowChosenArea();
            await Map.RefreshAsync();
            retired?.Dispose();
        }

        /// <summary>The chosen file as a tile source, over the basemap.</summary>
        private MapStyle ComposeStyle()
        {
            try
            {
                var source = OpenChosen();
                Status.Text = source.GetType().Name;
                // The file is warped to the map's projection once, at open, and served as tiles
                // from windowed reads, so a multi-gigabyte image never has to be loaded whole.
                source.WarpProjection = new Projection(3857);
                _current = new ClassicRasterTileSource(source);
            }
            catch (Exception exception)
            {
                // Formats read through a plugin wrap the real reason, so unwrap to it.
                while (exception.InnerException != null)
                {
                    exception = exception.InnerException;
                }

                _current = null;
                Status.Text = "Unavailable: " + exception.Message.Split('\n')[0];
            }

            var style = new MapStyle();
            style.AddStyle(ThinkGeoVectorStyles.Dark, _cloud);
            if (_current != null)
            {
                style.AddRaster(_current);
            }

            return style;
        }

        private GdalRasterSource OpenChosen()
        {
            // These world files say where the image sits but not in which projection,
            // so the aerials need it stated.
            if (FmtGeoTiff.IsChecked == true)
                return new GeoTiffGdalRasterSource(Path.Combine(AppContext.BaseDirectory, "Data", "GeoTiff", "m_3309650_sw_14_1_20160911_20161121.tif")) { SourceProjection = new Projection(3857) };
            if (FmtJpeg2000.IsChecked == true)
                return new Jpeg2000GdalRasterSource(Path.Combine(AppContext.BaseDirectory, "Data", "Jp2", "m_3309650_sw_14_1_20160911_20161121.jp2")) { SourceProjection = new Projection(3857) };
            if (FmtJpeg.IsChecked == true)
                // Not a GIS format: an ordinary .jpg whose .jgw says where it sits.
                return new GdalRasterSource(Path.Combine(AppContext.BaseDirectory, "Data", "Jpg", "m_3309650_sw_14_1_20160911_20161121.jpg")) { SourceProjection = new Projection(3857) };
            // No projection in the file; its degree-shaped extent reads as WGS84.
            return new MrSidRasterSource(Path.Combine(AppContext.BaseDirectory, "Data", "MrSid", "World.sid"));
        }

        // The three aerials cover Frisco, TX; the MrSID image covers the world.
        private void ShowChosenArea()
        {
            var world = FmtMrSid.IsChecked == true;
            Map.CenterPoint = world ? new PointShape(0, 0) : new PointShape(-10780600, 3916060);
            Map.CurrentScale = world ? 150000000 : 25000;
        }
    }
}
