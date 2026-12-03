using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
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
    /// Aerial imagery draped over the terrain of Mount Rainier, a switch to a hill-shaded vector map of the same ground, and an elevation profile between two clicks.
    /// </summary>
    public partial class TerrainAndHillshade
    {
        // Five kilometers south of the summit: a tilted camera looks at its center, so the
        // summit lands a third of the way down the view with the south face under it.
        private static readonly PointShape StartCenter = new PointShape(-13_554_290, 5_911_000);

        // The AWS Terrain Tiles are built from a dozen national elevation sets, each of which asks
        // for credit; the link opens the full list.
        private const string ElevationAttribution = "Elevation: <a href=\"https://github.com/tilezen/joerd/blob/master/docs/attribution.md\">AWS Terrain Tiles</a>";
        private const string ImageryAttribution = ElevationAttribution + " · Imagery © ThinkGeo · " + SampleAttribution.Default;
        private const string VectorAttribution = ElevationAttribution + " · " + SampleAttribution.Default;

        private readonly MapStyle _imageryStyle;
        private readonly MapStyle _vectorStyle;

        // The measured line is drawn by the renderer, not by an overlay, so each vertex
        // sits on the terrain under it instead of lying flat across the tilted picture.
        private readonly DynamicSource _profileLine = new DynamicSource();

        private PointShape _profileStart;

        public TerrainAndHillshade()
        {
            InitializeComponent();

            Map.MapUnit = GeographyUnit.Meter;
            Map.IsTiltEnabled = true;
            SampleAttribution.SetText(Map, ImageryAttribution);

            // Two quick clicks are a double click: under the default MutuallyExclusive the
            // second click raises only MapDoubleClick, so the profile would never get its end.
            Map.ClickDoubleClickMode = MapClickDoubleClickMode.RaiseClickThenDoubleClick;

            var dem = new RasterDemSource("https://s3.amazonaws.com/elevation-tiles-prod/terrarium/{z}/{x}/{y}.png", DemEncoding.Terrarium);
            var cloud = new ThinkGeoVectorTileSource(SampleShared.CloudApiKey) { VectorTileCache = new FileTileCache(SampleShared.VectorTileCacheFolder) };

            // Only the roads and buildings over the photograph: a label is drawn in screen
            // space and would show through the mountain in front of it.
            _imageryStyle = new MapStyle()
                .AddRaster(new ThinkGeoRasterTileSource(SampleShared.CloudApiKey, ThinkGeoCloudRasterMapsMapType.Aerial_V2_X1))
                .SetTerrain(dem, 1.35)
                .AddStyle(ThinkGeoVectorStyles.Light, cloud, StyleLayerType.Line, StyleLayerType.FillExtrusion)
                .SetSky(GeoColor.FromHtml("#6FB2EF"), GeoColor.FromHtml("#EAF4FF"), 0.85)
                .AddDynamic(_profileLine);

            _vectorStyle = new MapStyle(ThinkGeoVectorStyles.Light, cloud)
                .SetTerrain(dem, 1.35)
                .AddHillshade(dem, new HillshadePaint(0.4f), StyleLayerSlot.AboveFills)
                .SetSky(GeoColor.FromHtml("#6FB2EF"), GeoColor.FromHtml("#EAF4FF"), 0.85)
                .AddDynamic(_profileLine);

            Map.Basemap = new GpuBasemap(_imageryStyle);

            var places = new SimpleMarkerOverlay();
            places.Markers.Add(Place(-13_551_044, 5_915_362, "Camp Muir"));
            places.Markers.Add(Place(-13_553_148, 5_916_973, "Gibraltar Rock"));
            places.Markers.Add(Place(-13_554_595, 5_920_718, "Liberty Cap"));
            Map.Overlays.Add(places);
        }

        private Marker Place(double x, double y, string name) => new Marker(x, y) { ImageSource = null, Width = 12, Height = 12, Content = new ContentControl { Content = name, ContentTemplate = (DataTemplate)Resources["Place"] } };

        private async void Map_Loaded(object sender, RoutedEventArgs e)
        {
            Map.CenterPoint = StartCenter;
            Map.CurrentScale = 91_280;
            Map.TiltAngle = 72;
            await Map.RefreshAsync();
        }

        private async void VectorMap_Changed(object sender, RoutedEventArgs e)
        {
            try
            {
                var vector = VectorMap.IsChecked == true;
                await Map.Basemap.SetStyleAsync(vector ? _vectorStyle : _imageryStyle);
                SampleAttribution.SetText(Map, vector ? VectorAttribution : ImageryAttribution);
                _ = Map.RefreshAsync();
            }
            catch (Exception ex)
            {
                ProfileText.Text = ex.Message;
            }
        }

        private async void Map_MapClick(object sender, MapClickMapViewEventArgs e)
        {
            try
            {
                var clicked = new PointShape(e.WorldLocation.X, e.WorldLocation.Y);
                var elevation = await Map.Basemap.GetElevationAsync(clicked, 3857);
                if (elevation == null)
                {
                    ProfileText.Text = "No elevation here - the DEM does not cover this point.";
                    if (_profileStart != null)
                    {
                        _profileStart = null;
                        _profileLine.Remove("start");
                    }

                    return;
                }

                if (_profileStart == null)
                {
                    _profileStart = clicked;
                    _profileLine.Clear();
                    ChartPanel.Visibility = Visibility.Collapsed;
                    _profileLine.SetPoint("start", new Feature(_profileStart), color: GeoColors.Yellow, sizeInPixel: 9f);
                    ProfileText.Text = string.Format(CultureInfo.InvariantCulture, "Start {0:0} m - click a second point.", elevation.Value);
                    return;
                }

                _profileLine.SetPoint("end", new Feature(clicked), color: GeoColors.Yellow, sizeInPixel: 9f);
                await ShowProfileAsync(_profileStart, clicked);
                _profileStart = null;
            }
            catch (Exception ex)
            {
                ProfileText.Text = ex.Message;
            }
        }

        /// <summary>
        /// One call gives the whole profile, read from the tiles the terrain is already drawn from.
        /// </summary>
        private async Task ShowProfileAsync(PointShape from, PointShape to)
        {
            var line = new LineShape(new[] { new Vertex(from), new Vertex(to) });
            var profile = await Map.Basemap.GetElevationProfileAsync(line, 3857, intervalInMeters: 100);

            if (profile.MinElevationInMeters == null)
            {
                ProfileText.Text = "Not enough elevation along that line.";
                _profileLine.SetLine("profile", new Feature(line), GeoColors.Yellow, 3f);
                ChartPanel.Visibility = Visibility.Collapsed;
                return;
            }

            // Drawn through the profile's own samples rather than the two clicks: a
            // two-point line would sit on the ground only at its ends.
            var samples = profile.Points.Select(sample => new Vertex(sample.Longitude, sample.Latitude));
            _profileLine.SetLine("profile", new Feature(new LineShape(ProjectionConverter.Convert(4326, 3857, samples))), GeoColors.Yellow, 3f);

            var min = profile.MinElevationInMeters.Value;
            var max = profile.MaxElevationInMeters.Value;
            ProfileText.Text = string.Format(
                CultureInfo.InvariantCulture,
                "{0:0.0} km - min {1:0} m, max {2:0} m, relief {3:0} m",
                profile.LengthInMeters / 1000.0, min, max, max - min);

            var span = Math.Max(1, max - min);
            var points = new PointCollection();
            foreach (var sample in profile.Points)
            {
                if (sample.ElevationInMeters is not { } elevation)
                {
                    continue;
                }

                var x = sample.DistanceInMeters / profile.LengthInMeters * Chart.Width;
                var y = Chart.Height - ((elevation - min) / span * (Chart.Height - 8)) - 4;
                points.Add(new Point(x, y));
            }

            ChartLine.Points = points;
            ChartTitle.Text = string.Format(
                CultureInfo.InvariantCulture,
                "{0:0.0} km, {1:0} - {2:0} m",
                profile.LengthInMeters / 1000.0, min, max);
            ChartPanel.Visibility = Visibility.Visible;
        }
    }
}
