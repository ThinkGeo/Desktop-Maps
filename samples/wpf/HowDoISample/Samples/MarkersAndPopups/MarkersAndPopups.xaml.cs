using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;
using ThinkGeo.UI.Wpf;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// Markers you add, drag and remove, a popup that opens on a marker with its data, a marker whose content is an
    /// animated WPF control - and all of them keep their ground points when the map tilts.
    /// </summary>
    public partial class MarkersAndPopups
    {
        private readonly SimpleMarkerOverlay _markerOverlay = new SimpleMarkerOverlay();
        private readonly PopupOverlay _popupOverlay = new PopupOverlay();
        private readonly CustomIcon _animatedIcon = new CustomIcon();
        private Popup _popup;
        private int _logIndex;

        public ObservableCollection<string> LogMessages { get; } = new ObservableCollection<string>();

        public MarkersAndPopups()
        {
            InitializeComponent();
            DataContext = this;
        }

        private void Map_Loaded(object sender, RoutedEventArgs e)
        {
            Map.MapUnit = GeographyUnit.Meter;

            // Tilt with the right mouse button or the slider.
            Map.IsTiltEnabled = true;

            var hotels = new ShapeFileFeatureSource(SampleShared.Shapefile("Hotels.shp"))
            {
                ProjectionConverter = new ProjectionConverter(2276, 3857),
            };
            var hotelTiles = new FeatureSourceVectorTileSource();
            hotelTiles.FeatureSources.Add(hotels);
            Map.Basemap = new GpuBasemap(new MapStyle(ThinkGeoVectorStyles.Dark, new ThinkGeoVectorTileSource(SampleShared.CloudApiKey) { VectorTileCache = new FileTileCache(SampleShared.VectorTileCacheFolder) })
                .AddStyle((string)Resources["HotelsStyle"], hotelTiles));

            Map.CenterPoint = new PointShape(-10777290, 3908740);
            Map.CurrentScale = 18000;

            // A marker's Tag holds what its popup says; a marker with none shows where it is.
            hotels.Open();
            foreach (var hotel in hotels.GetAllFeatures(new[] { "NAME", "ADDRESS", "ROOMS" }))
            {
                var marker = NewMarker(hotel.GetShape().GetCenterPoint());
                marker.Tag = $"{hotel.ColumnValues["NAME"]}\n{hotel.ColumnValues["ADDRESS"]}\n{hotel.ColumnValues["ROOMS"]} rooms";
                _markerOverlay.Markers.Add(marker);
            }
            hotels.Close();

            _animatedIcon.AnimationStarted = Animate.IsChecked == true;
            var animatedMarker = new Marker(-10776790, 3908990)
            {
                Content = _animatedIcon,
                ImageSource = null,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                VerticalContentAlignment = VerticalAlignment.Top,
                Tag = "A marker whose Content is a WPF control",
            };
            animatedMarker.MouseClick += Marker_MouseClick;
            _markerOverlay.Markers.Add(animatedMarker);

            _markerOverlay.MarkerDragging += (_, args) => AppendLog($"MarkerDragging: ({args.WorldCoordinate.X:N0}, {args.WorldCoordinate.Y:N0})");
            _markerOverlay.MarkerDragged += (_, args) => AppendLog($"MarkerDragged: ({args.WorldCoordinate.X:N0}, {args.WorldCoordinate.Y:N0})");
            Map.Overlays.Add(_markerOverlay);
            Map.Overlays.Add(_popupOverlay);

            _ = Map.RefreshAsync();
        }

        private Marker NewMarker(PointShape position)
        {
            var marker = new Marker(position)
            {
                ImageSource = new BitmapImage(new Uri("/Resources/marker.png", UriKind.RelativeOrAbsolute)),
                Width = 20,
                Height = 34,
                YOffset = -17,
            };
            marker.PositionChanged += (_, args) => AppendLog($"PositionChanged: ({args.NewPosition.X:N0}, {args.NewPosition.Y:N0})");
            marker.MouseClick += Marker_MouseClick;
            return marker;
        }

        private void Map_MapClick(object sender, MapClickMapViewEventArgs e)
        {
            if (AddMode.IsChecked != true) return;

            _markerOverlay.Markers.Add(NewMarker(e.WorldLocation));
            AppendLog($"Added: ({e.WorldLocation.X:N0}, {e.WorldLocation.Y:N0})");
            _ = _markerOverlay.RefreshAsync();
        }

        private void Marker_MouseClick(object sender, MouseButtonEventArgs e)
        {
            var marker = (Marker)sender;
            if (RemoveMode.IsChecked == true)
            {
                _markerOverlay.Markers.Remove(marker);
                ClosePopup();
                AppendLog($"Removed: ({marker.Position.X:N0}, {marker.Position.Y:N0})");
                _ = Map.RefreshAsync();
                return;
            }

            ShowPopup(marker);

            // The click opened a popup; it does not also reach the map and add a marker.
            e.Handled = true;
        }

        /// <summary>
        /// One popup at a time, on the clicked marker, above its image.
        /// </summary>
        private void ShowPopup(Marker marker)
        {
            ClosePopup();

            // The popup points at a spot the marker's height above its point, so the
            // marker stays in sight under it.
            var lonLat = ProjectionConverter.Convert(3857, 4326, new PointShape(marker.Position.X, marker.Position.Y));
            _popup = new Popup(marker.Position.X, marker.Position.Y + (marker.ActualHeight * Map.CurrentResolution))
            {
                Content = marker.Tag as string ?? $"Lat {lonLat.Y:N4}, Lon {lonLat.X:N4}",
            };
            _popupOverlay.Popups.Add(_popup);
            _ = _popupOverlay.RefreshAsync();
        }

        private void ClosePopup()
        {
            if (_popup == null) return;

            _popupOverlay.Popups.Remove(_popup);
            _popup = null;
            _ = _popupOverlay.RefreshAsync();
        }

        private void Mode_Checked(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded) return;

            _markerOverlay.DragMode = DragMode.IsChecked == true ? MarkerDragMode.Drag : MarkerDragMode.None;
        }

        private void Animate_Changed(object sender, RoutedEventArgs e)
        {
            _animatedIcon.AnimationStarted = Animate.IsChecked == true;
        }

        private void AppendLog(string message)
        {
            LogMessages.Add($"{_logIndex++}: {message}");
            LogListBox.ScrollIntoView(LogMessages[LogMessages.Count - 1]);
        }
    }
}
