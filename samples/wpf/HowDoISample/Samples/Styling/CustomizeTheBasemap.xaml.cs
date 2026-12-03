using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.Json.Nodes;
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
    /// Change the ThinkGeo basemap itself: put aerial imagery under its roads and labels, recolor it, switch its layers one by one, and insert your own layer where you choose in its stack.
    /// </summary>
    public partial class CustomizeTheBasemap
    {
        private const string WashLayerId = "wash";

        private readonly DispatcherTimer _applyTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
        private readonly HashSet<string> _hiddenLayers = new HashSet<string>();
        private ThinkGeoVectorTileSource _streets;
        private ThinkGeoRasterTileSource _aerial;
        private FeatureSourceVectorTileSource _wash;
        private JsonObject _published;
        private string _firstRoadLayerId;
        private MapStyle _style;

        public CustomizeTheBasemap()
        {
            InitializeComponent();
            _applyTimer.Tick += async (_, _) =>
            {
                _applyTimer.Stop();
                await ApplyAsync();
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

            // The published style is a JSON document: read it once, then every change below
            // starts from a copy of it.
            var published = new MapStyle().AddStyle(ThinkGeoVectorStyles.Light, _streets);
            await published.ResolveAsync();
            _published = JsonNode.Parse(published.ToJson()).AsObject();

            var layers = _published["layers"].AsArray().Select(layer => new BasemapLayer((string)layer["id"], (string)layer["type"])).ToList();
            LayerCount.Text = FormattableString.Invariant($"The basemap's {layers.Count} layers");
            LayerList.ItemsSource = layers;
            // The bottom line of the transportation layer (a pier, then the roads): a line, because the aerial ground keeps only lines and labels.
            _firstRoadLayerId = (string)_published["layers"].AsArray().First(layer => (string)layer["source-layer"] == "transportation" && (string)layer["type"] == "line")["id"];

            // Your own layer: one world-covering polygon, cut into tiles like any other data.
            var world = new InMemoryFeatureSource(Array.Empty<FeatureSourceColumn>(), new Collection<Feature>
            {
                new Feature(new RectangleShape(-20037000, 20037000, 20037000, -20037000).GetWellKnownBinary(), "world"),
            });
            _wash = new FeatureSourceVectorTileSource();
            _wash.FeatureSources.Add("world", world);

            _style = ComposeStyle();
            Map.Basemap = new GpuBasemap(_style);
            await Map.RefreshAsync();
        }

        private MapStyle ComposeStyle()
        {
            var document = Recolor((JsonObject)_published.DeepClone(), ((ComboBoxItem)Palette.SelectedItem).Tag as string).ToJsonString();
            var style = new MapStyle();
            if (AerialGround.IsChecked == true)
            {
                // Only the basemap's lines and labels: its fills would cover the imagery.
                style.AddRaster(_aerial);
                style.AddStyle(document, _streets, StyleLayerType.Line, StyleLayerType.Symbol);
            }
            else
            {
                style.AddStyle(document, _streets);
            }

            var washOpacity = (float)WashSlider.Value;
            style.AddVectorTiles(_wash, null, StyleLayerSlot.UnderLabels,
                StyleLayer.CreateFill(WashLayerId, "world", paint: (_, _) => new FillPaint(GeoColors.White, washOpacity), antialias: false));
            if (WashUnderRoads.IsChecked == true)
            {
                style.MoveLayer(WashLayerId, _firstRoadLayerId);
            }

            foreach (var layerId in _hiddenLayers)
            {
                style.SetLayerVisibility(layerId, false);
            }

            return style;
        }

        /// <summary>
        /// Repaints the land, the water, the green areas and the buildings of the document;
        /// palette is those four colors, or null for the colors as published.
        /// </summary>
        private static JsonObject Recolor(JsonObject document, string palette)
        {
            if (palette == null) return document;

            var colors = palette.Split(' ');
            var (land, water, green, building) = (colors[0], colors[1], colors[2], colors[3]);
            var greenAreas = new[] { "park", "grass", "wood", "golf", "cemetery", "pitch", "playground" };
            foreach (var layer in document["layers"].AsArray().Select(node => node.AsObject()))
            {
                var type = (string)layer["type"];
                var sourceLayer = (string)layer["source-layer"];
                var id = (string)layer["id"];
                var (property, color) =
                    type == "background" ? ("background-color", land) :
                    type == "fill" && sourceLayer == "water" ? ("fill-color", water) :
                    type == "line" && sourceLayer == "waterway" ? ("line-color", water) :
                    type == "fill" && sourceLayer == "building" ? ("fill-color", building) :
                    type == "fill" && greenAreas.Any(id.Contains) ? ("fill-color", green) :
                    (null, null);
                if (property == null) continue;

                var paint = layer["paint"] as JsonObject ?? new JsonObject();
                paint[property] = color;
                layer["paint"] = paint;
            }

            return document;
        }

        private async Task ApplyAsync()
        {
            if (!IsLoaded || _published == null) return;
            _style = ComposeStyle();
            await Map.Basemap.SetStyleAsync(_style);
        }

        private async void Option_Changed(object sender, RoutedEventArgs e) => await ApplyAsync();

        private async void Palette_SelectionChanged(object sender, SelectionChangedEventArgs e) => await ApplyAsync();

        private void WashSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            _applyTimer.Stop();
            _applyTimer.Start();
        }

        private void Layer_Changed(object sender, RoutedEventArgs e)
        {
            if (sender is not CheckBox { DataContext: BasemapLayer layer } box) return;

            var visible = box.IsChecked == true;
            if (visible) _hiddenLayers.Remove(layer.Id); else _hiddenLayers.Add(layer.Id);
            _style?.SetLayerVisibility(layer.Id, visible);
        }

        private sealed record BasemapLayer(string Id, string Type);
    }
}
