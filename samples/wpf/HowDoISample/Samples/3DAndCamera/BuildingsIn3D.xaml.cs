using System;
using System.Windows;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;
using ThinkGeo.UI.Wpf;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// Manhattan's buildings standing up from the basemap style, on a tilted map, in a light or a dark theme.
    /// </summary>
    public partial class BuildingsIn3D
    {
        // Fifth Avenue in the eighties, where the Upper East Side meets Central Park.
        private static readonly PointShape HomeCenter = new PointShape(-8_233_300, 4_980_400);

        private readonly ThinkGeoVectorTileSource _cloud = new ThinkGeoVectorTileSource(SampleShared.CloudApiKey) { VectorTileCache = new FileTileCache(SampleShared.VectorTileCacheFolder) };
        private MapStyle _lightStyle;
        private MapStyle _darkStyle;

        public BuildingsIn3D()
        {
            InitializeComponent();

            Map.MapUnit = GeographyUnit.Meter;
            Map.IsTiltEnabled = true;
        }

        private void Map_Loaded(object sender, RoutedEventArgs e)
        {
            Map.Basemap = new GpuBasemap(StyleFor(DarkTheme.IsChecked == true));
            Map.CenterPoint = HomeCenter;
            Map.CurrentScale = 18_000;
            Map.TiltAngle = 60;
            _ = Map.RefreshAsync();
        }

        private async void DarkTheme_Changed(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded) return;

            try
            {
                await Map.Basemap.SetStyleAsync(StyleFor(DarkTheme.IsChecked == true));
                StatusText.Text = string.Empty;
                _ = Map.RefreshAsync();
            }
            catch (Exception ex)
            {
                StatusText.Text = ex.Message;
            }
        }

        private MapStyle StyleFor(bool dark) => dark
            ? _darkStyle ??= new MapStyle(ThinkGeoVectorStyles.Dark, _cloud)
            : _lightStyle ??= new MapStyle(ThinkGeoVectorStyles.Light, _cloud);
    }
}
