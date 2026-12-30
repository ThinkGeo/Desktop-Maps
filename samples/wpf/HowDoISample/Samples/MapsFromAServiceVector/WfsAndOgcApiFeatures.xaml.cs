using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;
using ThinkGeo.Gpu;
using ThinkGeo.UI.Wpf;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// Read features from the two standard feature services: list the layers a WFS or an OGC API Features service publishes, draw the one you pick, read the features in the view or under a click, and filter them by their attributes.
    /// </summary>
    public partial class WfsAndOgcApiFeatures
    {
        private const string PdokUrl = "https://service.pdok.nl/kadaster/kadastralekaart/wfs/v5_0";
        private const string IgnUrl = "https://api-features.ign.es";
        private static readonly HttpClient Http = new HttpClient();

        // The column a layer is labeled by, for the layers that have one worth showing.
        private static readonly Dictionary<string, string> LabelColumns = new Dictionary<string, string>
        {
            ["kadastralekaart:Perceel"] = "perceelnummer",
            ["namedplace"] = "etiqueta",
        };

        private readonly DynamicSource _highlight = new DynamicSource();
        private readonly Dictionary<DataRow, Feature> _rowFeatures = new Dictionary<DataRow, Feature>();
        private ThinkGeoVectorTileSource _basemapTiles;
        private AsyncFeatureSource _query;
        private DataTable _table;
        private int _serviceRequest;
        private int _readRequest;

        public WfsAndOgcApiFeatures()
        {
            InitializeComponent();
        }

        private bool IsWfs => WfsService.IsChecked == true;

        // Below this zoom no tile asks the service: a tile there would be a bounding-box
        // query for tens of thousands of parcels, or the places of a whole province.
        private int MinDataZoom => IsWfs ? 15 : 12;

        // The scale of that zoom: the panel reads no more than the tiles would.
        private double MaxReadScale => IsWfs ? 17000 : 136000;

        private async void Map_Loaded(object sender, RoutedEventArgs e)
        {
            Map.MapUnit = GeographyUnit.Meter;
            _basemapTiles = new ThinkGeoVectorTileSource(SampleShared.CloudApiKey) { VectorTileCache = new FileTileCache(SampleShared.VectorTileCacheFolder) };
            await ShowServiceAsync();
        }

        private async void Service_Checked(object sender, RoutedEventArgs e)
        {
            if (IsLoaded) await ShowServiceAsync();
        }

        /// <summary>
        /// The service's layers, as its capabilities list them; picking one draws it.
        /// </summary>
        private async Task ShowServiceAsync()
        {
            var request = ++_serviceRequest;
            LayerList.ItemsSource = null;
            LayerCaption.Text = "Reading the service's layers...";
            if (IsWfs)
            {
                Map.CenterPoint = new PointShape(544950, 6867650);
                Map.CurrentScale = 4000;
            }
            else
            {
                Map.CenterPoint = new PointShape(235690, 5057360);
                Map.CurrentScale = 36200;
            }

            IList<string> layers;
            try
            {
                layers = IsWfs ? await WfsV2AsyncLayer.GetLayersAsync(PdokUrl) : await GetCollectionsAsync();
            }
            catch (Exception ex)
            {
                if (request == _serviceRequest) LayerCaption.Text = "The service did not answer: " + ex.Message;
                return;
            }

            if (request != _serviceRequest) return;
            LayerCaption.Text = IsWfs ? $"{layers.Count} feature types in the capabilities" : $"{layers.Count} collections";
            LayerList.ItemsSource = layers;
            LayerList.SelectedItem = IsWfs ? "kadastralekaart:Perceel" : "namedplace";
        }

        /// <summary>
        /// OGC API Features lists its collections as JSON at /collections.
        /// </summary>
        private static async Task<IList<string>> GetCollectionsAsync()
        {
            using var document = JsonDocument.Parse(await Http.GetStringAsync(IgnUrl + "/collections?f=json"));
            return document.RootElement.GetProperty("collections").EnumerateArray()
                .Select(collection => collection.GetProperty("id").GetString())
                .ToList();
        }

        private AsyncFeatureSource CreateSource(string layer)
        {
            if (IsWfs)
            {
                // The service's own CRS is EPSG:28992, but it also publishes EPSG:3857 -
                // ask it for web mercator rather than converting afterwards: the server
                // holds the datum transformation for its national grid, and a generic
                // client-side conversion lands the parcels about 170 m off the basemap.
                return new WfsV2AsyncFeatureSource(PdokUrl, layer)
                {
                    TimeoutInSeconds = 120,
                    Crs = "urn:ogc:def:crs:EPSG::3857",
                };
            }

            return new OgcApiAsyncFeatureSource(IgnUrl, layer)
            {
                // The boundary collections answer a small view with a whole region's outline:
                // tens of megabytes, more than the default 20 seconds.
                TimeoutInSeconds = 120,
                ProjectionConverter = new ProjectionConverter(4326, 3857),
            };
        }

        private async void LayerList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (LayerList.SelectedItem is not string layer) return;

            var tiles = new FeatureSourceVectorTileSource { MinDataZoom = MinDataZoom };
            tiles.FeatureSources.Add("features", CreateSource(layer));

            // The panel reads through a source of its own: the tile cutter reads its
            // source on its own threads.
            _query = CreateSource(layer);

            var json = ((string)Resources["StyleJson"]).Replace("LABEL_COLUMN", LabelColumns.TryGetValue(layer, out var column) ? column : "");
            var style = new MapStyle(ThinkGeoVectorStyles.Dark, _basemapTiles)
                .AddStyle(json, tiles)
                .AddDynamic(_highlight);
            ShowFeatures(Array.Empty<Feature>(), "");
            Status.Text = "";

            if (Map.Basemap == null) Map.Basemap = new GpuBasemap(style);
            else await Map.Basemap.SetStyleAsync(style);

            // The map credits the basemap, but not a FeatureSource's data, so the service's credit is here.
            DataCredit.Text = IsWfs ? "Data © Kadaster" : "Data © IGN España";
            await Map.RefreshAsync();
        }

        private async void ReadView_Click(object sender, RoutedEventArgs e)
        {
            if (Map.CurrentScale > MaxReadScale)
            {
                Status.Text = "Zoom in until the features draw, then read them.";
                return;
            }

            await ReadAsync(Map.CurrentExtent, "in view", null);
        }

        /// <summary>
        /// A click reads the features in a small box around it; of the areas among them,
        /// only the ones the click is inside count.
        /// </summary>
        private async void Map_MapClick(object sender, MapClickMapViewEventArgs e)
        {
            if (_query == null || Map.CurrentScale > MaxReadScale) return;

            var half = Map.CurrentResolution * 6;
            var box = new RectangleShape(e.WorldLocation.X - half, e.WorldLocation.Y + half, e.WorldLocation.X + half, e.WorldLocation.Y - half);
            await ReadAsync(box, "under the click", e.WorldLocation);
        }

        private async Task ReadAsync(RectangleShape box, string where, PointShape click)
        {
            var request = ++_readRequest;
            var query = _query;
            Status.Text = "Reading...";
            try
            {
                if (!query.IsOpen) await query.OpenAsync();
                IEnumerable<Feature> features = await query.GetFeaturesInsideBoundingBoxAsync(box);
                if (request != _readRequest) return;

                if (click != null)
                {
                    var inside = features.Where(feature => feature.GetShape() is not AreaBaseShape area || area.Contains(click)).ToList();
                    features = inside;
                }

                ShowFeatures(features.ToList(), where);
            }
            catch (Exception ex)
            {
                if (request == _readRequest) Status.Text = "The service did not answer: " + ex.Message;
            }

            await Map.RefreshAsync();
        }

        /// <summary>
        /// The features go into a table with a column for every attribute any of them fills in.
        /// </summary>
        private void ShowFeatures(IReadOnlyCollection<Feature> features, string where)
        {
            _table = new DataTable();
            _rowFeatures.Clear();
            var names = features.SelectMany(feature => feature.ColumnValues.Where(value => !string.IsNullOrEmpty(value.Value)).Select(value => value.Key)).Distinct();
            foreach (var name in names)
            {
                _table.Columns.Add(name);
            }

            foreach (var feature in features)
            {
                var row = _table.NewRow();
                foreach (var value in feature.ColumnValues.Where(value => _table.Columns.Contains(value.Key)))
                {
                    row[value.Key] = value.Value;
                }

                _table.Rows.Add(row);
                _rowFeatures[row] = feature;
            }

            _table.ExtendedProperties["where"] = where;
            Results.ItemsSource = _table.DefaultView;
            ApplyFilter();
        }

        private async void Filter_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!IsLoaded || _table == null) return;

            ApplyFilter();
            await Map.RefreshAsync();
        }

        /// <summary>
        /// A row stays when any of its columns contains the filter text. What a click found,
        /// and what a filter keeps, is highlighted on the map.
        /// </summary>
        private void ApplyFilter()
        {
            // In a RowFilter LIKE pattern, * % [ ] are wildcards and ' ends the string.
            var text = Filter.Text.Trim()
                .Replace("[", "[[]").Replace("]", "[]]").Replace("*", "[*]").Replace("%", "[%]").Replace("'", "''");
            _table.DefaultView.RowFilter = text.Length == 0
                ? ""
                : string.Join(" OR ", _table.Columns.Cast<DataColumn>().Select(column => $"[{column.ColumnName.Replace("]", "\\]")}] LIKE '%{text}%'"));

            var where = (string)_table.ExtendedProperties["where"];
            var shown = _table.DefaultView.Cast<DataRowView>().Select(view => _rowFeatures[view.Row]).ToList();
            _highlight.Clear();
            if (text.Length > 0 || where == "under the click")
            {
                for (var i = 0; i < shown.Count; i++)
                {
                    Highlight("f" + i, shown[i]);
                }
            }

            Status.Text = where.Length == 0 ? ""
                : shown.Count == _table.Rows.Count ? $"{shown.Count} features {where}"
                : $"{shown.Count} of {_table.Rows.Count} features {where}";
        }

        private void Highlight(string id, Feature feature)
        {
            switch (feature.GetWellKnownType())
            {
                case WellKnownType.Point:
                case WellKnownType.Multipoint:
                    _highlight.SetPoint(id, feature, color: GeoColors.Yellow);
                    break;
                case WellKnownType.Line:
                case WellKnownType.Multiline:
                    _highlight.SetLine(id, feature, GeoColors.Yellow, 4f);
                    break;
                default:
                    _highlight.SetArea(id, feature, new GeoColor(140, GeoColors.Yellow), GeoColors.Yellow, 3f);
                    break;
            }
        }

        private void Results_AutoGeneratingColumn(object sender, DataGridAutoGeneratingColumnEventArgs e)
        {
            // A header shows "_" only doubled, and a column name with a dot would read as a
            // binding path; the indexer takes the name as it is.
            e.Column.Header = e.PropertyName.Replace("_", "__");
            if (e.Column is DataGridBoundColumn column) column.Binding = new Binding($"[{e.PropertyName}]");
        }

        /// <summary>
        /// A row picked in the table: the map flies to that feature.
        /// </summary>
        private async void Results_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (Results.SelectedItem is not DataRowView view) return;

            var bounds = _rowFeatures[view.Row].GetBoundingBox();
            var scale = Math.Min(MapUtil.GetScale(Map.MapUnit, bounds, Map.MapWidth, Map.MapHeight) * 2, MaxReadScale);
            try
            {
                await Map.ZoomToAsync(bounds.GetCenterPoint(), Math.Max(scale, 1000));
            }
            catch (OperationCanceledException)
            {
                // A newer move took over.
            }
        }
    }
}
