using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;
using ThinkGeo.UI.Wpf;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// Draw the two OGC map services: a WMS layer picked from the server's capabilities and asked for a day of your choosing, or a WMTS server's tiles as the basemap.
    /// </summary>
    public partial class WmsAndWmts
    {
        private static readonly Uri GibsUri = new Uri("https://gibs.earthdata.nasa.gov/wms/epsg3857/best/wms.cgi");
        private static readonly Uri SwisstopoUri = new Uri("https://wmts.geo.admin.ch/EPSG/3857/1.0.0");
        private const string DefaultGibsLayer = "VIIRS_NOAA20_CorrectedReflectance_TrueColor";

        private readonly ThinkGeoVectorTileSource _basemapTiles =
            new ThinkGeoVectorTileSource(SampleShared.CloudApiKey) { VectorTileCache = new FileTileCache(SampleShared.VectorTileCacheFolder) };
        private readonly DispatcherTimer _applyTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        private List<WmsServerLayer> _gibsLayers = new List<WmsServerLayer>();
        private string _gibsLayer = DefaultGibsLayer;
        private string _swissLayer;
        private int _request;

        public WmsAndWmts()
        {
            InitializeComponent();
            _applyTimer.Tick += async (_, _) =>
            {
                _applyTimer.Stop();
                await ShowAsync(reframe: false);
            };
        }

        private async void Map_Loaded(object sender, RoutedEventArgs e)
        {
            Map.MapUnit = GeographyUnit.Meter;
            ShowDay();
            await ShowAsync(reframe: true);
            await ListGibsLayersAsync();
        }

        /// <summary>
        /// The layers the WMS server offers, from its GetCapabilities document, which
        /// OpenAsync reads.
        /// </summary>
        private async Task ListGibsLayersAsync()
        {
            try
            {
                var client = new WmsClient(GibsUri);
                await client.OpenAsync();
                var layers = client.GetServerLayers();
                _gibsLayers = layers.Where(layer => !string.IsNullOrEmpty(layer.Name)).OrderBy(layer => layer.Title).ToList();
                LayerCount.Text = FormattableString.Invariant($"{_gibsLayers.Count} layers in the capabilities");
                ShowLayerList();
            }
            catch (Exception ex)
            {
                LayerCount.Text = "Could not read the capabilities: " + ex.Message;
            }
        }

        private void ShowLayerList()
        {
            var filter = LayerSearch.Text.Trim();
            LayerList.ItemsSource = _gibsLayers.Where(layer => filter.Length == 0 || layer.Title.Contains(filter, StringComparison.OrdinalIgnoreCase)).ToList();
            LayerList.SelectedItem = _gibsLayers.FirstOrDefault(layer => layer.Name == _gibsLayer);
            if (LayerList.SelectedItem != null) LayerList.ScrollIntoView(LayerList.SelectedItem);
        }

        /// <summary>
        /// Puts the chosen service on the map. The services answer at their own pace, so a
        /// choice made while one is still opening wins and the late answer is dropped.
        /// </summary>
        private async Task ShowAsync(bool reframe)
        {
            var request = ++_request;
            Status.Text = "Opening the service…";
            try
            {
                if (WmsService.IsChecked == true)
                {
                    var imagery = new WmsRasterTileSource(GibsUri);
                    imagery.Client.OutputFormat = "image/png";
                    imagery.Client.ActiveLayerNames.Add(_gibsLayer);
                    imagery.Client.Parameters["TIME"] = SelectedDay().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                    // A server that needs credentials gets them on every request here, for example:
                    // imagery.SendingHttpRequest += (_, e) => e.HttpRequestMessage.Headers.Authorization =
                    //     new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "your-token");

                    // The imagery is the ground; the basemap's lines and labels go on top of it.
                    var style = new MapStyle().AddRaster(imagery);
                    style.AddStyle(ThinkGeoVectorStyles.Dark, _basemapTiles, StyleLayerType.Line, StyleLayerType.Symbol);
                    await ShowStyleAsync(style);
                    SampleAttribution.SetText(Map, "Imagery: NASA GIBS · " + SampleAttribution.Default);
                    if (reframe)
                    {
                        Map.CenterPoint = new PointShape(-10500000, 4500000);
                        Map.CurrentScale = 25000000;
                    }
                }
                else
                {
                    var layer = _swissLayer.Split(' ');
                    // TileMatrixSetName picks the web-mercator grid among those the server's capabilities offer.
                    var tiles = new WmtsRasterTileSource(SwisstopoUri, WmtsServerEncodingType.Restful)
                    {
                        ActiveLayerName = layer[0],
                        ActiveStyleName = "default",
                        OutputFormat = layer[1],
                        TileMatrixSetName = "3857_19",
                    };
                    await tiles.OpenAsync();
                    if (request != _request) return;

                    await ShowStyleAsync(new MapStyle().AddRaster(tiles));
                    SampleAttribution.SetText(Map, "© swisstopo");
                    if (reframe)
                    {
                        var bounds = tiles.GetBoundingBox();
                        Map.CenterPoint = bounds.GetCenterPoint();
                        Map.CurrentScale = MapUtil.GetScale(Map.MapUnit, bounds, Map.MapWidth, Map.MapHeight);
                    }
                }

                if (request != _request) return;
                Status.Text = string.Empty;
                await Map.RefreshAsync();
            }
            catch (Exception ex)
            {
                if (request == _request) Status.Text = "The service did not answer: " + ex.Message.Split('\n')[0];
            }
        }

        // The first style makes the basemap; every later one replaces its style.
        private async Task ShowStyleAsync(MapStyle style)
        {
            if (Map.Basemap == null) Map.Basemap = new GpuBasemap(style);
            else await Map.Basemap.SetStyleAsync(style);
        }

        private DateTime SelectedDay() => DateTime.UtcNow.Date.AddDays(DaySlider.Value);

        private void ShowDay() => DayText.Text = SelectedDay().ToString("dddd, d MMMM yyyy", CultureInfo.InvariantCulture);

        private async void Service_Checked(object sender, RoutedEventArgs e)
        {
            if (IsLoaded) await ShowAsync(reframe: true);
        }

        // The radio button's Tag is the layer name and its image format.
        private async void SwissLayer_Checked(object sender, RoutedEventArgs e)
        {
            _swissLayer = (string)((RadioButton)sender).Tag;
            if (IsLoaded) await ShowAsync(reframe: false);
        }

        private void DaySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!IsLoaded) return;
            ShowDay();
            _applyTimer.Stop();
            _applyTimer.Start();
        }

        private void LayerSearch_TextChanged(object sender, TextChangedEventArgs e) => ShowLayerList();

        private async void LayerList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (LayerList.SelectedItem is not WmsServerLayer layer || layer.Name == _gibsLayer) return;
            _gibsLayer = layer.Name;
            await ShowAsync(reframe: false);
        }
    }
}
