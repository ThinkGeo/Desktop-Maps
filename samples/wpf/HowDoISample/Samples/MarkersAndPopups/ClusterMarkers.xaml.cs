using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;
using ThinkGeo.UI.Wpf;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// Cluster points into clickable markers, rebuilt for the view each time it settles.
    /// </summary>
    public partial class ClusterMarkers
    {
        /// <summary>Cluster cell size, in screen pixels.</summary>
        private const double CellPixels = 64;

        private readonly SimpleMarkerOverlay _markers = new SimpleMarkerOverlay();

        // A drag or zoom fires the extent event continuously; recluster once it lands.
        private readonly DispatcherTimer _recluster = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };

        private List<PointShape> _sightings;

        public ClusterMarkers()
        {
            InitializeComponent();
            _recluster.Tick += (_, _) =>
            {
                _recluster.Stop();
                if (IsLoaded)
                {
                    Recluster();
                }
            };
        }

        private void Map_Loaded(object sender, RoutedEventArgs e)
        {
            Map.MapUnit = GeographyUnit.Meter;
            Map.Basemap = new GpuBasemap(new MapStyle(ThinkGeoVectorStyles.Dark, new ThinkGeoVectorTileSource(SampleShared.CloudApiKey) { VectorTileCache = new FileTileCache(SampleShared.VectorTileCacheFolder) }));

            _sightings = ReadSightings();
            Map.Overlays.Add(_markers);

            Map.CenterPoint = new PointShape(-10780320, 3915120);
            Map.CurrentScale = 288900;
            Map.CurrentExtentChanged += (_, _) => { _recluster.Stop(); _recluster.Start(); };

            Recluster();
            _ = Map.RefreshAsync();
        }

        private void Recluster()
        {
            var cell = CellPixels * Map.CurrentResolution;

            var buckets = new Dictionary<(int Column, int Row), List<PointShape>>();
            foreach (var sighting in _sightings)
            {
                var key = ((int)Math.Floor(sighting.X / cell), (int)Math.Floor(sighting.Y / cell));
                if (!buckets.TryGetValue(key, out var bucket))
                {
                    buckets[key] = bucket = new List<PointShape>();
                }

                bucket.Add(sighting);
            }

            _markers.Markers.Clear();
            foreach (var bucket in buckets.Values)
            {
                var center = new PointShape(bucket.Average(p => p.X), bucket.Average(p => p.Y));
                _markers.Markers.Add(bucket.Count == 1
                    ? new Marker(center) { ImageSource = null, Content = FindResource("SightingDot"), ToolTip = "one sighting" }
                    : ClusterMarker(center, bucket));
            }

            _ = _markers.RefreshAsync();
        }

        private Marker ClusterMarker(PointShape at, List<PointShape> members)
        {
            var size = Math.Min(56, 26 + (Math.Sqrt(members.Count) * 4));
            var disc = (FrameworkElement)FindResource("ClusterDisc");
            disc.Width = size;
            disc.Height = size;
            disc.DataContext = members.Count;
            disc.MouseLeftButtonDown += (_, e) =>
            {
                e.Handled = true;
                ZoomInto(members);
            };

            return new Marker(at)
            {
                ImageSource = null,
                Content = disc,
                ToolTip = FormattableString.Invariant($"{members.Count} sightings - click to zoom in"),
            };
        }

        private void ZoomInto(List<PointShape> members)
        {
            var minX = members.Min(p => p.X);
            var maxX = members.Max(p => p.X);
            var minY = members.Min(p => p.Y);
            var maxY = members.Max(p => p.Y);

            Map.CenterPoint = new PointShape((minX + maxX) / 2, (minY + maxY) / 2);

            // A cluster of near-coincident points has no area to zoom to; step the
            // scale instead.
            if (maxX - minX < 1 && maxY - minY < 1)
            {
                Map.CurrentScale /= 4;
            }
            else
            {
                var pad = Math.Max(maxX - minX, maxY - minY) * 0.3;
                var bounds = new RectangleShape(minX - pad, maxY + pad, maxX + pad, minY - pad);
                Map.CurrentScale = MapUtil.GetScale(Map.MapUnit, bounds, Map.MapWidth, Map.MapHeight);
            }

            _ = Map.RefreshAsync();
        }

        private static List<PointShape> ReadSightings()
        {
            var source = new ShapeFileFeatureSource(SampleShared.Shapefile("Frisco_Coyote_Sightings.shp"))
            {
                ProjectionConverter = new ProjectionConverter(2276, 3857),
            };

            source.Open();
            var features = source.GetAllFeatures(ReturningColumnsType.NoColumns);
            source.Close();

            return features.Select(f => f.GetShape()).OfType<PointShape>().ToList();
        }
    }
}
