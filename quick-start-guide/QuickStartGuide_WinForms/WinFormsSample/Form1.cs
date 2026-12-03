using ThinkGeo.Core;
using ThinkGeo.Core.Styling;
using ThinkGeo.UI.WinForms;

namespace WinFormsSample
{
    public partial class Form1 : Form
    {
        private readonly MapView mapView = new MapView { Dock = DockStyle.Fill };

        public Form1()
        {
            InitializeComponent();
            Controls.Add(mapView);
            Load += Form1_Load;
        }

        private async void Form1_Load(object? sender, EventArgs e)
        {
            // The map is in Web Mercator (meters), the projection the tiles use.
            mapView.MapUnit = GeographyUnit.Meter;

            // Where the basemap tiles come from, with a cache on disk so each tile is downloaded once.
            var cloud = new ThinkGeoVectorTileSource("SGjwpxF60knqZi3R0A9RRE3GqiuRA1LsnxHMot7rJ58~")
            {
                VectorTileCache = new FileTileCache(@".\cache")
            };

            // Read the shapefile and cut it into tiles. The file is in decimal degrees (EPSG:4326);
            // the map is Web Mercator (EPSG:3857), so the source reprojects as it reads.
            var capitals = new FeatureSourceVectorTileSource();
            capitals.FeatureSources.Add(new ShapeFileFeatureSource(@"..\..\..\AppData\WorldCapitals.shp")
            {
                ProjectionConverter = new ProjectionConverter(4326, 3857)
            });

            // A style document for the capitals: white circles with a black outline.
            // "source-layer" is the shapefile's name, which the source uses for its tiles.
            var capitalsJson = @"{
              ""layers"": [
                { ""type"": ""circle"",
                  ""source-layer"": ""WorldCapitals"",
                  ""paint"": {
                      ""circle-radius"": 4,
                      ""circle-color"": ""#FFFFFF"",
                      ""circle-stroke-color"": ""#000000"",
                      ""circle-stroke-width"": 2 } }
              ]
            }";

            // One style for the whole map: the Cloud basemap first, the capitals drawn above it.
            var style = new MapStyle(ThinkGeoVectorStyles.Light, cloud);
            style.AddStyle(capitalsJson, capitals);
            mapView.Basemap = new GpuBasemap(style);

            // Open on the whole world: the center of the map and the scale to show it at.
            mapView.CenterPoint = new PointShape(0, 0);
            mapView.CurrentScale = 200_000_000;
            await mapView.RefreshAsync();
        }
    }
}
