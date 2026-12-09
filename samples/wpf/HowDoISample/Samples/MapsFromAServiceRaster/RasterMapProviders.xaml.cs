using System;
using System.Threading.Tasks;
using System.Windows;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;
using ThinkGeo.UI.Wpf;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// Show a hosted raster map - ThinkGeo Cloud, OpenStreetMap or any {z}/{x}/{y} tile server - as one tile source each.
    /// </summary>
    public partial class RasterMapProviders
    {
        // OpenStreetMap's tile policy asks every application for a descriptive user agent.
        private const string UserAgent = "ThinkGeo HowDoI Sample (support@thinkgeo.com)";


        public RasterMapProviders()
        {
            InitializeComponent();
            Map.MapUnit = GeographyUnit.Meter;
        }

        private async void Map_Loaded(object sender, RoutedEventArgs e)
        {
            Map.CenterPoint = new PointShape(-10778800, 3915300);
            // Raster tiles carry their labels as pixels: a zoom of their own draws them crisp,
            // a scale between two shrinks or stretches them.
            Map.CurrentScale = new ZoomLevelSet().ZoomLevel13.Scale;
            await ShowChosenAsync();
        }

        private async void Provider_Checked(object sender, RoutedEventArgs e)
        {
            if (IsLoaded) await ShowChosenAsync();
        }

        private async void Load_Click(object sender, RoutedEventArgs e)
        {
            if (IsLoaded) await ShowChosenAsync();
        }

        /// <summary>A new provider is a new style on the same basemap, so the camera holds.</summary>
        private async Task ShowChosenAsync()
        {
            CustomXyzPanel.Visibility = CustomXyz.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            if (KeyedProviders.IsChecked == true)
            {
                KeyedProvidersPage.Content ??= new ThirdPartyBasemaps();
                KeyedProvidersPage.Visibility = Visibility.Visible;
                Status.Text = string.Empty;
                return;
            }

            KeyedProvidersPage.Visibility = Visibility.Collapsed;
            try
            {
                var source = OpenChosen();
                var style = new MapStyle().AddRaster(source);
                if (Map.Basemap == null)
                {
                    Map.Basemap = new GpuBasemap(style);
                }
                else
                {
                    await Map.Basemap.SetStyleAsync(style);
                }

                Status.Text = source.GetType().Name;
            }
            catch (Exception exception)
            {
                Status.Text = "Unavailable: " + exception.Message.Split('\n')[0];
            }

            await Map.RefreshAsync();
        }

        /// <summary>The line that differs: which class serves the tiles.</summary>
        private RasterTileSource OpenChosen()
        {
            if (ThinkGeoLight.IsChecked == true)
                return new ThinkGeoRasterTileSource(SampleShared.CloudApiKey, ThinkGeoCloudRasterMapsMapType.Light_V2_X1);
            if (ThinkGeoDark.IsChecked == true)
                return new ThinkGeoRasterTileSource(SampleShared.CloudApiKey, ThinkGeoCloudRasterMapsMapType.Dark_V2_X1);
            if (ThinkGeoAerial.IsChecked == true)
                return new ThinkGeoRasterTileSource(SampleShared.CloudApiKey, ThinkGeoCloudRasterMapsMapType.Aerial_V2_X1);
            if (ThinkGeoHybrid.IsChecked == true)
                return new ThinkGeoRasterTileSource(SampleShared.CloudApiKey, ThinkGeoCloudRasterMapsMapType.Hybrid_V2_X1);
            if (Osm.IsChecked == true)
                return new OpenStreetMapRasterTileSource(UserAgent);

            // ThinkGeo Cloud and OpenStreetMap credit their own data. Any other server's credit
            // is the text its terms ask for; the URL in the box is OpenStreetMap's.
            return new XyzRasterTileSource(XyzUrlBox.Text.Trim())
            {
                UserAgent = UserAgent,
                Attribution = "© OpenStreetMap contributors",
            };
        }
    }
}
