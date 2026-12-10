using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;
using ThinkGeo.Gpu;
using ThinkGeo.UI.Wpf;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// Select features by clicking them, by a box or by their attributes, see the selection highlighted, and read every selected feature's columns in a table linked to the map.
    /// </summary>
    public partial class IdentifyAndQueryFeatures
    {
        private const string AnyType = "Any type";

        private readonly DynamicSource _highlight = new DynamicSource();
        private FeatureSource _parks;
        private Collection<Feature> _allParks;

        public IdentifyAndQueryFeatures()
        {
            InitializeComponent();
        }

        private async void Map_Loaded(object sender, RoutedEventArgs e)
        {
            Map.MapUnit = GeographyUnit.Meter;

            var parks = new ShapeFileFeatureSource(SampleShared.Shapefile("Parks.shp"))
            {
                ProjectionConverter = new ProjectionConverter(2276, 3857),
            };
            var tiles = new FeatureSourceVectorTileSource();
            tiles.FeatureSources.Add("parks", parks);

            // The tile cutter reads the source it is given on its own threads, so a source
            // that is not safe to read from two threads at once is queried through a copy.
            _parks = parks.ConcurrentAccess == ConcurrentAccess.Safe ? parks : parks.CloneDeep();

            // The highlight is a DynamicSource on top of the style: a selection changes it
            // one feature at a time, without cutting the parks' tiles again.
            Map.Basemap = new GpuBasemap(new MapStyle(ThinkGeoVectorStyles.Dark, new ThinkGeoVectorTileSource(SampleShared.CloudApiKey) { VectorTileCache = new FileTileCache(SampleShared.VectorTileCacheFolder) })
                .AddStyle((string)Resources["StyleJson"], tiles)
                .AddDynamic(_highlight));

            _parks.Open();
            _allParks = _parks.GetAllFeatures(ReturningColumnsType.AllColumns);
            var bounds = _parks.GetBoundingBox();
            _parks.Close();

            TypeFilter.ItemsSource = new[] { AnyType }.Concat(_allParks
                .GroupBy(park => park.ColumnValues["P_TYPE"])
                .OrderByDescending(type => type.Count())
                .Select(type => $"{type.Key} ({type.Count()})")).ToList();
            TypeFilter.SelectedIndex = 0;

            Map.TrackOverlay.TrackEnded += TrackOverlay_TrackEnded;
            Map.CenterPoint = bounds.GetCenterPoint();
            Map.CurrentScale = MapUtil.GetScale(Map.MapUnit, bounds, Map.MapWidth, Map.MapHeight);
            ShowSelection(Array.Empty<Feature>());
            await Map.RefreshAsync();
        }

        private void Mode_Checked(object sender, RoutedEventArgs e)
        {
            if (IsLoaded) Map.TrackOverlay.TrackMode = BoxMode.IsChecked == true ? TrackMode.Rectangle : TrackMode.None;
        }

        /// <summary>
        /// The park under the click: the source's features that contain the clicked point.
        /// </summary>
        private async void Map_MapClick(object sender, MapClickMapViewEventArgs e)
        {
            if (ClickMode.IsChecked != true) return;

            _parks.Open();
            var found = _parks.SpatialQuery(e.WorldLocation, QueryType.Contains, ReturningColumnsType.AllColumns);
            _parks.Close();
            ShowSelection(found);
            await Map.RefreshAsync();
        }

        /// <summary>
        /// The parks the dragged box touches. The box itself is not kept on the map.
        /// </summary>
        private async void TrackOverlay_TrackEnded(object sender, TrackEndedTrackInteractiveOverlayEventArgs e)
        {
            _parks.Open();
            var found = _parks.SpatialQuery(e.TrackShape, QueryType.Intersects, ReturningColumnsType.AllColumns);
            _parks.Close();
            Map.TrackOverlay.TrackShapeLayer.InternalFeatures.Clear();
            ShowSelection(found);
            await Map.RefreshAsync();
        }

        private async void Filter_Changed(object sender, EventArgs e)
        {
            if (!IsLoaded || TypeFilter.SelectedItem is not string type) return;

            IEnumerable<Feature> found = _allParks;
            if (type != AnyType)
            {
                _parks.Open();
                found = _parks.GetFeaturesByColumnValue("P_TYPE", type.Split(' ')[0], ReturningColumnsType.AllColumns);
                _parks.Close();
            }

            found = found.Where(park => double.TryParse(park.ColumnValues["ACRES"], NumberStyles.Float, CultureInfo.InvariantCulture, out var acres) && acres >= MinAcres.Value);
            ShowSelection(found.ToList());
            await Map.RefreshAsync();
        }

        private async void Clear_Click(object sender, RoutedEventArgs e)
        {
            ShowSelection(Array.Empty<Feature>());
            await Map.RefreshAsync();
        }

        private void ShowSelection(IReadOnlyCollection<Feature> parks)
        {
            _highlight.Clear();
            foreach (var park in parks)
            {
                _highlight.SetArea(park.Id, park, new GeoColor(90, GeoColors.Yellow), GeoColors.Yellow, 2f);
            }

            Results.ItemsSource = parks.Select(park => new ParkRow(
                park,
                park.ColumnValues["NAME"],
                park.ColumnValues["P_TYPE"],
                double.TryParse(park.ColumnValues["ACRES"], NumberStyles.Float, CultureInfo.InvariantCulture, out var acres) ? acres : 0)).ToList();
            SelectionText.Text = parks.Count == 1 ? "1 park selected" : $"{parks.Count} parks selected";
        }

        /// <summary>
        /// A row picked in the table: the map flies to that park.
        /// </summary>
        private async void Results_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (Results.SelectedItem is not ParkRow row) return;

            var bounds = row.Feature.GetBoundingBox();
            var scale = MapUtil.GetScale(Map.MapUnit, bounds, Map.MapWidth, Map.MapHeight) * 2;
            try
            {
                await Map.ZoomToAsync(bounds.GetCenterPoint(), Math.Max(scale, 5000));
            }
            catch (OperationCanceledException)
            {
                // A newer move took over.
            }
        }

        private sealed record ParkRow(Feature Feature, string Name, string Type, double Acres);
    }
}
