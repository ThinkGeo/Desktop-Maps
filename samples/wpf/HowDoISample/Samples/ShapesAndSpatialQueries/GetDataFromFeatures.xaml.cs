using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;
using ThinkGeo.UI.Wpf;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// Read the column values of the features in a shapefile - the one you click, or all of them.
    /// </summary>
    public partial class GetDataFromFeatures
    {
        private readonly PopupOverlay _popups = new PopupOverlay();
        private FeatureSource _parks;
        private Collection<Feature> _allParks;

        public GetDataFromFeatures()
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

            Map.Basemap = new GpuBasemap(new MapStyle(ThinkGeoVectorStyles.Dark, new ThinkGeoVectorTileSource(SampleShared.CloudApiKey) { VectorTileCache = new FileTileCache(SampleShared.VectorTileCacheFolder) })
                .AddStyle((string)Resources["StyleJson"], tiles));
            Map.Overlays.Add(_popups);

            _parks.Open();
            _allParks = _parks.GetAllFeatures(ReturningColumnsType.AllColumns);
            var bounds = _parks.GetBoundingBox();
            _parks.Close();

            ParkList.ItemsSource = _allParks.Select(ColumnText).ToList();

            Map.CenterPoint = bounds.GetCenterPoint();
            // Half the scale that fits every park: the city's middle, where most of them are.
            Map.CurrentScale = MapUtil.GetScale(Map.MapUnit, bounds, Map.MapWidth, Map.MapHeight) / 2;
            await Map.RefreshAsync();
        }

        /// <summary>
        /// The park under the click: the feature of the source that contains the clicked point.
        /// </summary>
        private async void Map_MapClick(object sender, MapClickMapViewEventArgs e)
        {
            _parks.Open();
            var park = _parks.SpatialQuery(e.WorldLocation, QueryType.Contains, ReturningColumnsType.AllColumns).FirstOrDefault();
            _parks.Close();

            if (park != null)
            {
                await ShowColumnsAsync(park);
            }
        }

        private async void ParkList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ParkList.SelectedIndex < 0) return;

            var park = _allParks[ParkList.SelectedIndex];
            Map.CenterPoint = park.GetShape().GetCenterPoint();
            await ShowColumnsAsync(park);
            await Map.RefreshAsync();
        }

        private async Task ShowColumnsAsync(Feature park)
        {
            _popups.Popups.Clear();
            _popups.Popups.Add(new Popup(park.GetShape().GetCenterPoint())
            {
                Content = ColumnText(park),
                FontSize = 10d,
                FontFamily = new System.Windows.Media.FontFamily("Verdana"),
            });
            await _popups.RefreshAsync();
        }

        /// <summary>
        /// One line per column: each column of a feature is a data attribute.
        /// </summary>
        private static string ColumnText(Feature feature) =>
            string.Join(Environment.NewLine, feature.ColumnValues.Select(column => $"{column.Key}: {column.Value}"));
    }
}
