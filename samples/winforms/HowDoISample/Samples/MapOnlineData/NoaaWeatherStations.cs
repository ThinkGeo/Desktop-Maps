using System;
using System.Windows.Forms;
using ThinkGeo.Core;

namespace ThinkGeo.UI.WinForms.HowDoI
{
    public class NoaaWeatherStations : UserControl
    {
        public delegate void InvokeDelegate();
        public NoaaWeatherStations()
        {
            InitializeComponent();
        }

        private async void Form_Load(object sender, EventArgs e)
        {
            try
            {
                // It is important to set the map unit first to either feet, meters or decimal degrees.
                mapView.MapUnit = GeographyUnit.Meter;

                // Create background world map with vector tile requested from ThinkGeo Cloud Service. 
                var thinkGeoVectorTileOverlay = new ThinkGeoVectorTileOverlay(SampleKeys.ApiKey);
                // Set up the tile cache for the ThinkGeoVectorTileOverlay, passing in the location and an ID to distinguish the cache. 
                thinkGeoVectorTileOverlay.TileCache = new FileRasterTileCache(@".\cache", "thinkgeo_vector_tile_light");
                mapView.Overlays.Add(thinkGeoVectorTileOverlay);

                // Set the extent to a view of the US
                mapView.CurrentExtent = new RectangleShape(-14927495, 8262593, -6686622, 1827556);
                await mapView.RefreshAsync();

                // Create a new overlay that will hold our new layer and add it to the map.
                var weatherOverlay = new LayerOverlay
                {
                    TileType = TileType.SingleTile
                };
                mapView.Overlays.Add("Weather", weatherOverlay);

                // Create the new layer and set the projection as the data is in srid 4326 and our background is srid 3857 (spherical mercator).
                var noaaWeatherStationLayer = new NoaaWeatherStationFeatureLayer
                {
                    FeatureSource =
                    {
                        ProjectionConverter = new ProjectionConverter(4326, 3857)
                    }
                };
                // Create the weather stations style and add it on zoom level 1 and then apply it to all zoom levels up to 20.
                noaaWeatherStationLayer.ZoomLevelSet.ZoomLevel01.CustomStyles.Add(new NoaaWeatherStationStyle());
                noaaWeatherStationLayer.ZoomLevelSet.ZoomLevel01.ApplyUntilZoomLevel = ApplyUntilZoomLevel.Level20;

                // Add the new layer to the overlay we created earlier
                weatherOverlay.Layers.Add(noaaWeatherStationLayer);
                await mapView.RefreshAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error");
            }
        }

        #region Component Designer generated code

        private MapView mapView;

        private void InitializeComponent()
        {
            mapView = new MapView();
            SuspendLayout();
            // 
            // mapView
            // 
            mapView.Anchor = AnchorStyles.Top | AnchorStyles.Bottom
            | AnchorStyles.Left
            | AnchorStyles.Right;
            mapView.BackColor = System.Drawing.Color.White;
            mapView.CurrentScale = 0D;
            mapView.Location = new System.Drawing.Point(0, 0);
            mapView.MapResizeMode = MapResizeMode.PreserveScale;
            mapView.MaximumScale = 1.7976931348623157E+308D;
            mapView.MinimumScale = 200D;
            mapView.Name = "mapView";
            mapView.RestrictExtent = null;
            mapView.RotationAngle = 0F;
            mapView.Size = new System.Drawing.Size(1202, 611);
            mapView.TabIndex = 0;
            // 
            // NoaaWeatherStations
            // 
            Controls.Add(mapView);
            Name = "NoaaWeatherStations";
            Size = new System.Drawing.Size(1202, 611);
            Load += new EventHandler(Form_Load);
            ResumeLayout(false);

        }

        #endregion Component Designer generated code
    }
}