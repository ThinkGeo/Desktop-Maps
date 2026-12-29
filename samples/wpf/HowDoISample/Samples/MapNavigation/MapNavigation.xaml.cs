using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;
using ThinkGeo.UI.Wpf;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// Pan, zoom, rotate and tilt the map with the mouse, touch or code, choose what a resize keeps, and watch the events the map raises.
    /// </summary>
    public partial class MapNavigation
    {
        // Index 0 is the most zoomed out: the wheel indexes the ladder from there, and clamps to its ends.
        private static readonly Collection<double> PrintedMapScales = new Collection<double>
        {
            100000000, 50000000, 25000000, 10000000, 5000000, 2500000,
            1000000, 500000, 250000, 100000, 50000, 25000,
            10000, 5000, 2500, 1000, 500,
        };

        private PointShape _empireStateBuildingPosition;
        private ShapeFileFeatureSource _friscoBoundary;
        private Collection<double> _defaultScales;
        private CancellationTokenSource _rotationCancellation = new CancellationTokenSource();
        private bool _syncingRotation;
        private int _turnsFromSlider;
        private int _logIndex;

        public ObservableCollection<string> LogMessages { get; } = new ObservableCollection<string>();

        public MapNavigation()
        {
            InitializeComponent();
            DataContext = this;
        }

        private void Map_Loaded(object sender, RoutedEventArgs e)
        {
            Map.MapUnit = GeographyUnit.Meter;

            // Right-drag turns and tilts the map.
            Map.IsTiltEnabled = true;

            var shapefilePath = SampleShared.Shapefile("City_ETJ.shp");
            var boundary = new FeatureSourceVectorTileSource();
            boundary.FeatureSources.Add("boundary", new ShapeFileFeatureSource(shapefilePath) { ProjectionConverter = new ProjectionConverter(2276, 3857) });
            var cloud = new ThinkGeoVectorTileSource(SampleShared.CloudApiKey) { VectorTileCache = new FileTileCache(SampleShared.VectorTileCacheFolder) };
            Map.Basemap = new GpuBasemap(new MapStyle(ThinkGeoVectorStyles.Dark, cloud).AddStyle((string)Resources["StyleJson"], boundary));

            // A second reader for the extent the "Layer extent" button targets, so it never
            // opens the file under the tiles being cut from it.
            _friscoBoundary = new ShapeFileFeatureSource(shapefilePath) { ProjectionConverter = new ProjectionConverter(2276, 3857) };

            var markerOverlay = new SimpleMarkerOverlay();
            Map.Overlays.Add(markerOverlay);

            _empireStateBuildingPosition = ProjectionConverter.Convert(4326, 3857, new PointShape(-73.9856654, 40.74843661));

            Map.RotationAngle = -30;
            Map.CurrentScale = 100000;
            Map.CenterPoint = _empireStateBuildingPosition;
            _defaultScales = Map.ZoomScales;

            markerOverlay.Markers.Add(new Marker(_empireStateBuildingPosition)
            {
                ImageSource = new BitmapImage(new Uri("/Resources/empire_state_building.png", UriKind.RelativeOrAbsolute)),
                Width = 32,
                Height = 64,
                YOffset = -32
            });

            _ = Map.RefreshAsync();
        }

        public static readonly DependencyProperty TxtCoordinatesProperty =
            DependencyProperty.Register(
                nameof(TxtCoordinates),
                typeof(string),
                typeof(MapNavigation),
                null);

        /// <summary>The center of the view, in latitude and longitude, for the readout.</summary>
        public string TxtCoordinates
        {
            get => (string)GetValue(TxtCoordinatesProperty);
            set => SetValue(TxtCoordinatesProperty, value);
        }

        private void Map_CurrentExtentChanged(object sender, CurrentExtentChangedMapViewEventArgs e)
        {
            if (!IsLoaded) return;

            var centerInDecimalDegrees = ProjectionConverter.Convert(3857, 4326, Map.CenterPoint);
            TxtCoordinates = $"Center Point: (Lat: {centerInDecimalDegrees.Y:N4}, Lon: {centerInDecimalDegrees.X:N4})";
            AppendLog($"CurrentExtentChanged: center {centerInDecimalDegrees.Y:N4}, {centerInDecimalDegrees.X:N4}");
        }

        private void Map_CurrentScaleChanged(object sender, CurrentScaleChangedMapViewEventArgs e)
        {
            if (!IsLoaded) return;

            AppendLog($"CurrentScaleChanged: 1:{e.OldScale:N0} to 1:{e.NewScale:N0}");
        }

        private void Map_MapClick(object sender, MapClickMapViewEventArgs e)
        {
            AppendLog($"MapClick: {e.MouseButton} at ({e.WorldLocation.X:N0}, {e.WorldLocation.Y:N0})");
        }

        private void Map_MapDoubleClick(object sender, MapClickMapViewEventArgs e)
        {
            AppendLog($"MapDoubleClick: {e.MouseButton} at ({e.WorldLocation.X:N0}, {e.WorldLocation.Y:N0})");
        }

        private void AppendLog(string message)
        {
            LogMessages.Add($"{_logIndex++}: {message}");
            LogListBox.ScrollIntoView(LogMessages[LogMessages.Count - 1]);
        }

        private void ClearLog_Click(object sender, RoutedEventArgs e)
        {
            LogMessages.Clear();
        }

        private void CompassButton_Click(object sender, RoutedEventArgs e)
        {
            _ = Map.ZoomToAsync(Map.CenterPoint, Map.CurrentScale, 0);
        }

        private void DefaultExtentButton_Click(object sender, RoutedEventArgs e)
        {
            _ = Map.ZoomToAsync(_empireStateBuildingPosition, 100000, -30);
        }

        private void ZoomIn_Click(object sender, RoutedEventArgs e) => _ = Map.ZoomInAsync();

        private void ZoomOut_Click(object sender, RoutedEventArgs e) => _ = Map.ZoomOutAsync();

        // Any scale is reachable: ZoomScales are where the wheel rests, not a limit on ZoomToAsync.
        private void ZoomToScale_Click(object sender, RoutedEventArgs e)
        {
            if (double.TryParse(ZoomScale.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var scale))
            {
                _ = Map.ZoomToAsync(scale);
            }
        }

        private void LayerExtent_Click(object sender, RoutedEventArgs e)
        {
            _friscoBoundary.Open();
            var extent = _friscoBoundary.GetBoundingBox();
            _friscoBoundary.Close();
            _ = Map.ZoomToAsync(extent.GetCenterPoint(), MapUtil.GetScale(Map.MapUnit, extent, Map.MapWidth, Map.MapHeight));
        }

        private void CenterAt_Click(object sender, RoutedEventArgs e)
        {
            _ = Map.CenterAtAsync(ProjectionConverter.Convert(4326, 3857, new PointShape(-73.9855, 40.7580)));
        }

        private void PrintScales_Changed(object sender, RoutedEventArgs e)
        {
            Map.ZoomScales = PrintScales.IsChecked == true ? PrintedMapScales : _defaultScales;

            // With a basemap one wheel notch is 0.15 of a level, a glide that passes between
            // the scales. A whole level per notch is what makes the wheel rest on them.
            Map.ExtentOverlay.ZoomStep = PrintScales.IsChecked == true ? 1 : 0.15;
        }

        private void Map_RotationAngleChanging(object sender, RotationAngleChangingMapViewEventArgs e)
        {
            // A turn the slider started passes through the angles in between; putting those
            // back on the slider would pull the thumb away from the mouse that is dragging it.
            if (_turnsFromSlider > 0) return;

            _syncingRotation = true;
            RotationSlider.Value = Math.Round(e.NewRotationAngle);
            _syncingRotation = false;
        }

        private async void RotationSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_syncingRotation || !IsLoaded) return;

            _rotationCancellation.Cancel();
            _rotationCancellation = new CancellationTokenSource();
            _turnsFromSlider++;
            try
            {
                await Map.ZoomToAsync(Map.CenterPoint, Map.CurrentScale, e.NewValue, _rotationCancellation.Token);
            }
            catch (OperationCanceledException)
            {
                // The slider moved on before the turn finished.
            }
            finally
            {
                _turnsFromSlider--;
            }
        }

        private void ResizeMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            Map.MapResizeMode = (MapResizeMode)ResizeModeChoice.SelectedItem;
        }
    }
}
