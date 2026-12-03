using System;
using System.Collections.ObjectModel;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using ThinkGeo.Core;

namespace ThinkGeo.UI.WinForms.HowDoI
{
    public class NoaaWeatherWarnings : UserControl
    {
        public delegate void InvokeDelegate();
        public NoaaWeatherWarnings()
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
                mapView.Overlays.Add(thinkGeoVectorTileOverlay);

                // Create a new overlay that will hold our new layer and add it to the map.
                var noaaWeatherWarningsOverlay = new LayerOverlay();
                mapView.Overlays.Add("Noaa Weather Warning", noaaWeatherWarningsOverlay);

                // Create the new layer and set the projection as the data is in srid 4326 and our background is srid 3857 (spherical mercator).
                var noaaWeatherWarningsFeatureLayer = new NoaaWeatherWarningsFeatureLayer
                {
                    FeatureSource =
                    {
                        ProjectionConverter = new ProjectionConverter(4326, 3857)
                    }
                };

                // Add the new layer to the overlay we created earlier
                noaaWeatherWarningsOverlay.Layers.Add("Noaa Weather Warning", noaaWeatherWarningsFeatureLayer);

                // Get the layers feature source and set up an event that will refresh the map when the data refreshes
                var featureSource = (NoaaWeatherWarningsFeatureSource)noaaWeatherWarningsFeatureLayer.FeatureSource;

                // Create the weather warnings style and add it on zoom level 1 and then apply it to all zoom levels up to 20.
                noaaWeatherWarningsFeatureLayer.ZoomLevelSet.ZoomLevel01.CustomStyles.Add(new NoaaWeatherWarningsStyle());
                noaaWeatherWarningsFeatureLayer.ZoomLevelSet.ZoomLevel01.ApplyUntilZoomLevel = ApplyUntilZoomLevel.Level20;

                // Set the extent to a view of the US
                mapView.CurrentExtent = new RectangleShape(-14927495.374917, 8262593.0543992, -6686622.84891633, 1827556.23117885);

                // Add a PopupOverlay to the map, to display feature information
                var popupOverlay = new PopupOverlay();
                mapView.Overlays.Add("Info Popup Overlay", popupOverlay);

                // Refresh the map.
                await mapView.RefreshAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error");
            }
        }

        private async void mapView_MapClick(object sender, MapClickMapViewEventArgs e)
        {
            // Get the selected feature based on the map click location
            Collection<Feature> selectedFeatures = GetFeaturesFromLocation(e.WorldLocation);

            // If a feature was selected, get the data from it and display it
            if (selectedFeatures != null)
            {
                await DisplayFeatureInfoAsync(selectedFeatures);
            }
        }
        private Collection<Feature> GetFeaturesFromLocation(PointShape location)
        {
            // Get the parks layer from the MapView
            var weatherWarnings = mapView.FindFeatureLayer("Noaa Weather Warning");

            // Find the feature that was clicked on by querying the layer for features containing the clicked coordinates            
            Collection<Feature> selectedFeatures = weatherWarnings.QueryTools.GetFeaturesContaining(location, ReturningColumnsType.AllColumns);

            return selectedFeatures;
        }

        /// <summary>
        /// Display a popup containing a feature's info
        /// </summary>
        private async Task DisplayFeatureInfoAsync(Collection<Feature> features)
        {
            if (features.Count > 0)
            {
                var weatherWarningString = new StringBuilder();

                // Each column in a feature is a data attribute
                // Add all attribute pairs to the info string


                foreach (var feature in features)
                {
                    weatherWarningString.AppendLine($"{feature.ColumnValues["TITLE"]}");
                }

                // Create a new popup with the park info string
                var popupOverlay = (PopupOverlay)mapView.Overlays["Info Popup Overlay"];
                var popup = new Popup(features[0].GetShape().GetCenterPoint())
                {
                    Content = weatherWarningString.ToString(),
                    FontSize = 10d,
                    FontFamily = new System.Windows.Media.FontFamily("Verdana")
                };

                // Clear the popup overlay and add the new popup to it
                popupOverlay.Popups.Clear();
                popupOverlay.Popups.Add(popup);

                // Refresh the overlay to redraw the popups
                await popupOverlay.RefreshAsync();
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
            mapView.Size = new System.Drawing.Size(1377, 743);
            mapView.TabIndex = 0;
            mapView.MapClick += new EventHandler<MapClickMapViewEventArgs>(mapView_MapClick);
            // 
            // NoaaWeatherWarnings
            // 
            Controls.Add(mapView);
            Name = "NoaaWeatherWarnings";
            Size = new System.Drawing.Size(1377, 743);
            Load += new EventHandler(Form_Load);
            ResumeLayout(false);

        }

        #endregion Component Designer generated code
    }
}