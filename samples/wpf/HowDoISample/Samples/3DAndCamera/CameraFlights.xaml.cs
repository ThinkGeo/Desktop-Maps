using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;
using ThinkGeo.UI.Wpf;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// Fly the camera from city to city: up and over the map, then down onto the next place, turning to its heading
    /// and tilting to look along its streets - ZoomToAsync for the center, scale and rotation, the tilt stepped beside it.
    /// </summary>
    public partial class CameraFlights
    {
        private static readonly Place[] Destinations =
        {
            new Place("Manhattan, New York", -73.9855, 40.7580, 29, 60, 12000),
            new Place("The Loop, Chicago", -87.6298, 41.8800, 0, 60, 14000),
            new Place("Downtown Seattle", -122.3350, 47.6080, 42, 60, 14000),
            new Place("San Francisco", -122.4000, 37.7900, -45, 55, 18000),
            new Place("Frisco, Texas", -96.8236, 33.1507, -20, 50, 30000),
            new Place("Washington, D.C.", -77.0365, 38.8977, 0, 50, 20000),
        };

        private readonly ProjectionConverter _toMap = new ProjectionConverter(4326, 3857);
        private CancellationTokenSource _flight;
        private int _tour;

        public CameraFlights()
        {
            InitializeComponent();
        }

        private async void Map_Loaded(object sender, RoutedEventArgs e)
        {
            Map.MapUnit = GeographyUnit.Meter;
            Map.IsTiltEnabled = true;
            Map.Basemap = new GpuBasemap(new MapStyle(ThinkGeoVectorStyles.Dark, new ThinkGeoVectorTileSource(SampleShared.CloudApiKey) { VectorTileCache = new FileTileCache(SampleShared.VectorTileCacheFolder) }));
            _toMap.Open();

            // The first place is shown, not flown to.
            var first = Destinations[0];
            Map.CenterPoint = CenterOf(first);
            Map.CurrentScale = first.Scale;
            Map.RotationAngle = first.Heading;
            Map.TiltAngle = first.Tilt;

            Places.ItemsSource = Destinations;
            Places.SelectedIndex = 0;
            await Map.RefreshAsync();
        }

        private async void Places_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!IsLoaded || Places.SelectedItem is not Place place) return;

            await FlyToAsync(place);
        }

        /// <summary>
        /// The tour picks the next place each time a flight lands, after a moment over it.
        /// </summary>
        private async void Tour_Changed(object sender, RoutedEventArgs e)
        {
            // Unchecking and checking again quickly must not leave two tours running.
            var tour = ++_tour;
            while (IsLoaded && Tour.IsChecked == true && tour == _tour)
            {
                Places.SelectedIndex = (Places.SelectedIndex + 1) % Destinations.Length;
                await Task.Delay(TimeSpan.FromSeconds(FlightSeconds.Value + 2.5));
            }
        }

        private async Task FlyToAsync(Place place)
        {
            _flight?.Cancel();
            var flight = _flight = new CancellationTokenSource();
            var seconds = FlightSeconds.Value;

            // Up and over: a scale that holds where the camera is and where it is going.
            var target = CenterOf(place);
            var from = Map.CenterPoint;
            var both = new RectangleShape(
                Math.Min(from.X, target.X), Math.Max(from.Y, target.Y),
                Math.Max(from.X, target.X), Math.Min(from.Y, target.Y));
            var overview = Math.Max(MapUtil.GetScale(Map.MapUnit, both, Map.MapWidth, Map.MapHeight) * 1.6, place.Scale * 4);
            var midpoint = new PointShape((from.X + target.X) / 2, (from.Y + target.Y) / 2);

            try
            {
                await Task.WhenAll(
                    Map.ZoomToAsync(midpoint, overview, 0, Animation(seconds * 0.45), flight.Token),
                    TiltToAsync(0, seconds * 0.45, flight.Token));

                await Task.WhenAll(
                    Map.ZoomToAsync(target, place.Scale, place.Heading, Animation(seconds * 0.55), flight.Token),
                    TiltToAsync(place.Tilt, seconds * 0.55, flight.Token));
            }
            catch (OperationCanceledException)
            {
                // Another place was picked: its flight starts from here.
            }
        }

        private static MapAnimationSettings Animation(double seconds) => new MapAnimationSettings
        {
            Type = MapAnimationType.DrawWithAnimation,
            Duration = (uint)(seconds * 1000),
            Easing = new CubicEase { EasingMode = EasingMode.EaseInOut },
        };

        /// <summary>
        /// ZoomToAsync does not move the tilt, so it is stepped here on the same timing
        /// and the same easing.
        /// </summary>
        private async Task TiltToAsync(double tilt, double seconds, CancellationToken cancellationToken)
        {
            var easing = new CubicEase { EasingMode = EasingMode.EaseInOut };
            var start = Map.TiltAngle;
            var clock = Stopwatch.StartNew();
            while (clock.Elapsed.TotalSeconds < seconds)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Map.TiltAngle = start + ((tilt - start) * easing.Ease(clock.Elapsed.TotalSeconds / seconds));
                await Task.Delay(16, cancellationToken);
            }

            Map.TiltAngle = tilt;
        }

        private PointShape CenterOf(Place place)
        {
            var center = _toMap.ConvertToExternalProjection(place.Longitude, place.Latitude);
            return new PointShape(center.X, center.Y);
        }

        private sealed record Place(string Name, double Longitude, double Latitude, double Heading, double Tilt, double Scale);
    }
}
