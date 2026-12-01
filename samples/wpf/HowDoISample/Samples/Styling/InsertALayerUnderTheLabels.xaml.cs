using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;
using ThinkGeo.Gpu;
using ThinkGeo.UI.Wpf;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// Aerial imagery under vector streets and labels, with a translucent white wash inserted above the roads and below the labels.
    /// </summary>
    public partial class InsertALayerUnderTheLabels
    {
        private readonly DispatcherTimer _applyTimer;

        private ThinkGeoRasterTileSource _aerial;
        private ThinkGeoVectorTileSource _vector;
        private FeatureSourceVectorTileSource _washQuad;
        private string _streetStyleJson;
        private bool _initialized;

        public InsertALayerUnderTheLabels()
        {
            InitializeComponent();

            _applyTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
            _applyTimer.Tick += async (_, _) => { _applyTimer.Stop(); await ApplyWashAsync(); };
            WashSlider.ValueChanged += (_, _) =>
            {
                WashReadout.Text = WashSlider.Value.ToString("P0", System.Globalization.CultureInfo.InvariantCulture);
                _applyTimer.Stop();
                _applyTimer.Start();
            };
            WashReadout.Text = WashSlider.Value.ToString("P0", System.Globalization.CultureInfo.InvariantCulture);
        }

        private void Map_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (_initialized || e.NewSize.Width <= 0 || e.NewSize.Height <= 0) return;

            _initialized = true;
            Map.MapUnit = GeographyUnit.Meter;
            // Downtown Dallas.
            Map.CenterPoint = new PointShape(-10775615, 3866073);
            Map.CurrentScale = 75000;

            _ = BuildMapAsync();
        }

        private async Task BuildMapAsync()
        {
            _aerial = new ThinkGeoRasterTileSource(SampleShared.CloudApiKey, ThinkGeoCloudRasterMapsMapType.Aerial_V2_X1);
            _vector = new ThinkGeoVectorTileSource(SampleShared.CloudApiKey) { VectorTileCache = new FileTileCache(SampleShared.VectorTileCacheFolder) };

            // The street style as one document, resolved once: every wash change composes
            // a fresh style from it.
            var street = new MapStyle();
            street.AddStyle(ThinkGeoVectorStyles.Light, _vector);
            await street.ResolveAsync();
            _streetStyleJson = street.ToJson();

            // The wash is one world-covering polygon, cut into tiles like any other
            // vector data - which is what keeps it whole at every zoom.
            var world = new InMemoryFeatureSource(Array.Empty<FeatureSourceColumn>(), new Collection<Feature>
            {
                new Feature(new RectangleShape(-20037000, 20037000, 20037000, -20037000).GetWellKnownBinary(), "world"),
            });
            _washQuad = new FeatureSourceVectorTileSource();
            _washQuad.FeatureSources.Add("world", world);

            Map.Basemap = new GpuBasemap(ComposeStyle(WashSlider.Value));
            await Map.RefreshAsync();
        }

        private MapStyle ComposeStyle(double washOpacity)
        {
            var style = new MapStyle()
                .AddRaster(_aerial);

            // Only the street style's lines and symbols: its fills would paint an
            // opaque land base over the imagery.
            style.AddStyle(_streetStyleJson, _vector, StyleLayerType.Line, StyleLayerType.Symbol);

            style.AddVectorTiles(_washQuad, null, StyleLayerSlot.UnderLabels,
                StyleLayer.CreateFill("wash", "world",
                    paint: (_, _) => new FillPaint(GeoColors.White, (float)washOpacity), antialias: false));
            return style;
        }

        private async Task ApplyWashAsync()
        {
            if (!IsLoaded || _streetStyleJson == null) return;
            await Map.Basemap.SetStyleAsync(ComposeStyle(WashSlider.Value));
        }

    }
}
