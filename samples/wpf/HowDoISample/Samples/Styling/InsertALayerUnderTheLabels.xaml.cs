using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;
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
        private ThinkGeoVectorTileSource _streets;
        private FeatureSourceVectorTileSource _wash;
        private string _streetStyleJson;

        public InsertALayerUnderTheLabels()
        {
            InitializeComponent();

            _applyTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
            _applyTimer.Tick += async (_, _) => { _applyTimer.Stop(); await ApplyWashAsync(); };
            WashSlider.ValueChanged += (_, _) =>
            {
                _applyTimer.Stop();
                _applyTimer.Start();
            };
        }

        private async void Map_Loaded(object sender, RoutedEventArgs e)
        {
            Map.MapUnit = GeographyUnit.Meter;
            // Downtown Dallas.
            Map.CenterPoint = new PointShape(-10775615, 3866073);
            Map.CurrentScale = 75000;

            _aerial = new ThinkGeoRasterTileSource(SampleShared.CloudApiKey, ThinkGeoCloudRasterMapsMapType.Aerial_V2_X1);
            _streets = new ThinkGeoVectorTileSource(SampleShared.CloudApiKey) { VectorTileCache = new FileTileCache(SampleShared.VectorTileCacheFolder) };

            // The street style as one document, resolved once: every wash change composes
            // a fresh style from it.
            var streetStyle = new MapStyle();
            streetStyle.AddStyle(ThinkGeoVectorStyles.Light, _streets);
            await streetStyle.ResolveAsync();
            _streetStyleJson = streetStyle.ToJson();

            // The wash is one world-covering polygon, cut into tiles like any other
            // vector data - which is what keeps it whole at every zoom.
            var world = new InMemoryFeatureSource(Array.Empty<FeatureSourceColumn>(), new Collection<Feature>
            {
                new Feature(new RectangleShape(-20037000, 20037000, 20037000, -20037000).GetWellKnownBinary(), "world"),
            });
            _wash = new FeatureSourceVectorTileSource();
            _wash.FeatureSources.Add("world", world);

            Map.Basemap = new GpuBasemap(ComposeStyle(WashSlider.Value));
            await Map.RefreshAsync();
        }

        private MapStyle ComposeStyle(double washOpacity)
        {
            var style = new MapStyle()
                .AddRaster(_aerial);

            // Only the street style's lines and symbols: its fills would paint an
            // opaque land base over the imagery.
            style.AddStyle(_streetStyleJson, _streets, StyleLayerType.Line, StyleLayerType.Symbol);

            style.AddVectorTiles(_wash, null, StyleLayerSlot.UnderLabels,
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