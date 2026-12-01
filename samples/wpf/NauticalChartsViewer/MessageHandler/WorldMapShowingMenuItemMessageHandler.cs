using System.Windows;
using ThinkGeo.UI.Wpf;
using ThinkGeo.Core;

namespace NauticalChartsViewer
{
    internal class WorldMapShowingMenuItemMessageHandler : MenuItemMessageHandler
    {
        private const string thinkGeoCloudMapsOverlayName = "ThinkGeoCloudMapsOverlay";
        private const string thinkGeoCloudClientId = "AOf22-EmFgIEeK4qkdx5HhwbkBjiRCmIDbIYuP8jWbc~";
        private const string thinkGeoCloudClientSecret = "xK0pbuywjaZx4sqauaga8DMlzZprz0qQSjLTow90EhBx5D8gFd2krw~~";

        public async override void Handle(Window owner, MapView map, MenuItemMessage message)
        {
            /*===========================================
               Backgrounds for this sample are powered by ThinkGeo Cloud Maps and require
               a Client ID and Secret. These were sent to you via email when you signed up
               with ThinkGeo, or you can register now at https://cloud.thinkgeo.com.
            ===========================================*/
            ThinkGeoCloudRasterMapsOverlay backgroundOverlay;
            if (map.Overlays.Contains(thinkGeoCloudMapsOverlayName))
            {
                backgroundOverlay = map.Overlays[thinkGeoCloudMapsOverlayName] as ThinkGeoCloudRasterMapsOverlay;
            }
            else
            {
                backgroundOverlay = new ThinkGeoCloudRasterMapsOverlay(thinkGeoCloudClientId, thinkGeoCloudClientSecret);
                map.Overlays.Insert(0, thinkGeoCloudMapsOverlayName, backgroundOverlay);
            }

            backgroundOverlay.IsVisible = true;
            switch (message.MenuItem.Action.ToLowerInvariant())
            {
                case "light":
                    backgroundOverlay.MapType = ThinkGeoCloudRasterMapsMapType.Light_V1_X1;
                    break;

                case "aerial":
                    backgroundOverlay.MapType = ThinkGeoCloudRasterMapsMapType.Aerial_V1_X1;
                    break;

                case "hybrid":
                    backgroundOverlay.MapType = ThinkGeoCloudRasterMapsMapType.Hybrid_V1_X1;
                    break;

                case "none":
                    backgroundOverlay.IsVisible = false;
                    break;
            }

            await map.RefreshAsync(backgroundOverlay);
        }

        public override string[] Actions
        {
            get { return new[] { "light", "aerial", "hybrid", "none" }; }
        }
    }
}