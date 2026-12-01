using System.Windows;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;
using ThinkGeo.UI.Wpf;

namespace MapDemo;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private async void mapView_Loaded(object sender, RoutedEventArgs e)
    {
        // The map is in Web Mercator (meters), the projection the tiles use.
        mapView.MapUnit = GeographyUnit.Meter;

        // Where the basemap tiles come from, with a cache on disk so each tile is downloaded once.
        var cloud = new ThinkGeoVectorTileSource("SGjwpxF60knqZi3R0A9RRE3GqiuRA1LsnxHMot7rJ58~")
        {
            VectorTileCache = new FileTileCache(@".\cache")
        };

        // The style document that draws them, and the basemap that holds it.
        mapView.Basemap = new GpuBasemap(new MapStyle(ThinkGeoVectorStyles.Light, cloud));

        mapView.CurrentExtent = MaxExtents.ThinkGeoMaps;
        await mapView.RefreshAsync();
    }
}
