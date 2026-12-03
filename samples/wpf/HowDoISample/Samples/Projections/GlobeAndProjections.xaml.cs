using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;
using ThinkGeo.Gpu;
using ThinkGeo.UI.Wpf;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// Morph the same map - satellite imagery or vector streets - between a globe and any projection.
    /// </summary>
    public partial class GlobeAndProjections
    {
        // A regional projection carries the ground it is meant for and the view it opens on, in longitude and latitude.
        private sealed record Choice(string Definition, RectangleShape Region = null, PointShape Center = null, double Scale = 0);

        private static readonly Dictionary<string, Choice> Choices = new Dictionary<string, Choice>
        {
            ["RdoGlobe"] = new Choice("globe"),
            ["RdoMercator"] = new Choice("3857"),
            ["RdoRobinson"] = new Choice("+proj=robin +datum=WGS84 +units=m +no_defs"),
            ["RdoMollweide"] = new Choice("+proj=moll +datum=WGS84 +units=m +no_defs"),
            ["RdoEquirectangular"] = new Choice("4326"),
            ["RdoEckert"] = new Choice("+proj=eck4 +datum=WGS84 +units=m +no_defs"),
            ["RdoCylindrical"] = new Choice("+proj=cea +datum=WGS84 +units=m +no_defs"),
            ["RdoSinusoidal"] = new Choice("+proj=sinu +lon_0=0 +datum=WGS84 +units=m +no_defs"),
            ["RdoBonne"] = new Choice("+proj=bonne +lat_1=45 +lon_0=0 +datum=WGS84 +units=m +no_defs"),
            ["RdoAlbers"] = new Choice(
                "+proj=aea +lat_1=29.5 +lat_2=45.5 +lat_0=23 +lon_0=-96 +datum=NAD83 +units=m +no_defs",
                new RectangleShape(-170, 72, -52, 12), new PointShape(-111, 50.5), 50000000),
            ["RdoMga55"] = new Choice(
                "+proj=utm +zone=55 +south +datum=WGS84 +units=m +no_defs",
                new RectangleShape(143, -9, 151, -44), new PointShape(147, -36.5), 2000000),
        };

        private const double WorldHalfSize = 20037508.342789244;

        /// <summary>
        /// How much of the world the zoomed-out window holds, as a multiple of its width:
        /// above 1 for the flat shapes, whose widest point is the equator, and well below 1
        /// for the globe, a ball a third of the world's width across.
        /// </summary>
        private const double FlatMargin = 1.25;
        private const double GlobeMargin = 0.60;

        private static readonly TimeSpan MorphDuration = TimeSpan.FromMilliseconds(900);

        private Choice _choice = Choices["RdoGlobe"];
        private MapStyle _rasterStyle;
        private MapStyle _vectorStyle;
        private bool _ready;

        public GlobeAndProjections()
        {
            InitializeComponent();
        }

        private async void Map_Loaded(object sender, RoutedEventArgs e)
        {
            Map.MapUnit = GeographyUnit.Meter;
            Map.CurrentExtentChanged += (_, _) =>
            {
                ShowStatus();
                WarnIfOutsideRegion();
            };

            try
            {
                Map.Basemap = new GpuBasemap(BuildStyle()) { DisplayProjection = DisplayProjection.Globe };
                SampleAttribution.SetText(Map, "Imagery © ThinkGeo");
                Frame(_choice);
                await Map.RefreshAsync();
                _ready = true;
                ShowStatus();
            }
            catch (Exception ex)
            {
                StatusText.Text = "could not open the tile source:" + Environment.NewLine + ex.Message;
            }
        }

        private async void Basemap_Checked(object sender, RoutedEventArgs e)
        {
            if (!_ready)
                return;

            try
            {
                await Map.Basemap.SetStyleAsync(BuildStyle());
                SampleAttribution.SetText(Map, MapSatellite.IsChecked == true ? "Imagery © ThinkGeo" : SampleAttribution.Default);
            }
            catch (Exception ex)
            {
                StatusText.Text = ex.Message;
            }
        }

        private async void Projection_Checked(object sender, RoutedEventArgs e)
        {
            if (!_ready || sender is not RadioButton button || !Choices.TryGetValue(button.Name, out var choice))
                return;

            if (choice.Definition == _choice.Definition)
                return;

            _choice = choice;
            try
            {
                // Framed before the morph starts: animating first would unroll the
                // world and then jump it.
                Frame(choice);
                await Map.RefreshAsync();
                await Map.Basemap.AnimateDisplayProjectionAsync(ProjectionFor(choice.Definition), MorphDuration);
            }
            catch (OperationCanceledException)
            {
                // Another projection was picked before this morph finished.
            }
            catch (Exception ex)
            {
                StatusText.Text = ex.Message;
                return;
            }

            ShowStatus();
            WarnIfOutsideRegion();
        }

        /// <summary>
        /// The two maps, each built once and kept: a style made from a URI fetches its
        /// document, sprites and glyphs before it can draw, so building one per switch
        /// would pay for that every time.
        /// </summary>
        private MapStyle BuildStyle() => MapSatellite.IsChecked == true
            ? _rasterStyle ??= new MapStyle().AddRaster(new ThinkGeoRasterTileSource(SampleShared.CloudApiKey, ThinkGeoCloudRasterMapsMapType.Aerial_V2_X2))
            : _vectorStyle ??= new MapStyle(ThinkGeoVectorStyles.Light, new ThinkGeoVectorTileSource(SampleShared.CloudApiKey) { VectorTileCache = new FileTileCache(SampleShared.VectorTileCacheFolder) });

        /// <summary>
        /// Every world-wide shape opens on the whole world, centered on its origin: the
        /// shapes do not cover the same ground at the same scale, so a view framed for one
        /// would leave another off center. A regional projection opens on its own ground.
        /// </summary>
        /// <remarks>
        /// Zoom-out stops where the world fills the window: a projected canvas is not
        /// cyclic, so there is nothing past its edge. Web Mercator is cyclic and keeps
        /// its freedom.
        /// </remarks>
        private void Frame(Choice choice)
        {
            var margin = choice.Definition == "globe" ? GlobeMargin : FlatMargin;
            Map.MaximumScale = choice.Definition == "3857" ? double.MaxValue : WorldFillScale(margin);

            if (choice.Center != null)
            {
                Map.CenterPoint = ProjectionConverter.Convert(4326, 3857, choice.Center);
                Map.CurrentScale = choice.Scale;
                return;
            }

            Map.CenterPoint = new PointShape(0, 0);
            Map.CurrentScale = WorldFillScale(margin);
        }

        private double WorldFillScale(double margin) => MapUtil.GetScale(
            new RectangleShape(-WorldHalfSize, WorldHalfSize, WorldHalfSize, -WorldHalfSize), Map.MapWidth, GeographyUnit.Meter) * margin;

        /// <summary>
        /// The display projection for a definition. "4326" means plate carree here,
        /// which is the equirectangular family - the same picture, drawn in meters
        /// instead of degrees.
        /// </summary>
        private static DisplayProjection ProjectionFor(string definition) => definition switch
        {
            "globe" => DisplayProjection.Globe,
            "3857" => DisplayProjection.WebMercator,
            "4326" => DisplayProjection.FromName("equirectangular"),
            _ => DisplayProjection.FromProjString(definition),
        };

        /// <summary>
        /// What the current view covers, in longitude and latitude. The map speaks Web Mercator whatever
        /// the display projection; a view can reach past the world's edge, which ProjectionConverter
        /// would clip, so this stays the plain inverse formula.
        /// </summary>
        private RectangleShape CurrentGround()
        {
            var view = Map.CurrentExtent;
            return new RectangleShape(
                view.MinX / WorldHalfSize * 180.0,
                180.0 / Math.PI * (2.0 * Math.Atan(Math.Exp(view.MaxY / WorldHalfSize * Math.PI)) - Math.PI / 2.0),
                view.MaxX / WorldHalfSize * 180.0,
                180.0 / Math.PI * (2.0 * Math.Atan(Math.Exp(view.MinY / WorldHalfSize * Math.PI)) - Math.PI / 2.0));
        }

        /// <summary>Explain the regional projection's limits without treating
        /// a deliberately broad overview as a rendering failure.</summary>
        private void WarnIfOutsideRegion()
        {
            if (_choice.Region == null)
            {
                WarningText.Visibility = Visibility.Collapsed;
                return;
            }

            var ground = CurrentGround();
            var region = _choice.Region;
            var outside = ground.MinX < region.MinX || ground.MaxX > region.MaxX
                || ground.MinY < region.MinY || ground.MaxY > region.MaxY;
            var entirelyOutside = ground.MaxX <= region.MinX || ground.MinX >= region.MaxX
                || ground.MaxY <= region.MinY || ground.MinY >= region.MaxY;

            WarningText.Visibility = outside ? Visibility.Visible : Visibility.Collapsed;
            if (!outside)
                return;

            var isMga = _choice == Choices["RdoMga55"];
            var projectionName = isMga ? "MGA Zone 55" : "Albers Conic";
            var regionName = isMga ? "eastern Australia" : "the US region shown by this sample";
            WarningText.Foreground = new SolidColorBrush(entirelyOutside
                ? Color.FromRgb(0xFA, 0x80, 0x72)
                : Color.FromRgb(0xE8, 0xB8, 0x4A));
            WarningText.Text = entirelyOutside
                ? $"The current view is outside this projection's intended region. Return to {regionName}."
                : $"{projectionName} is intended for {regionName}. This view extends beyond that region, where distortion may increase. Zoom into the region for a more representative view.";
        }

        /// <summary>
        /// The scale, and on the globe how far it has handed over to flat Web Mercator;
        /// on a flat shape, the ground in view.
        /// </summary>
        private void ShowStatus()
        {
            if (!_ready)
                return;

            if (_choice.Definition == "globe")
            {
                var factor = Map.Basemap.GlobeHandoverFactor;
                var shape = factor <= 0.001
                    ? "a ball"
                    : factor >= 0.999
                        ? "flat Web Mercator - the globe has handed over"
                        : string.Create(CultureInfo.InvariantCulture, $"{1 - factor:P0} ball, {factor:P0} flat");
                StatusText.Text = string.Create(CultureInfo.InvariantCulture,
                    $"1:{Map.CurrentScale:N0}   zoom {Map.CurrentZoom:F2}   showing {shape}");
                return;
            }

            var ground = CurrentGround();
            StatusText.Text = string.Create(CultureInfo.InvariantCulture,
                $"1:{Map.CurrentScale:N0}   lon {ground.MinX:0.#} to {ground.MaxX:0.#}   " +
                $"lat {ground.MinY:0.#} to {ground.MaxY:0.#}");
        }
    }
}
