using System.Windows;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;
using ThinkGeo.UI.Wpf;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// A scale line and a scale bar that report ground distance, in the unit system you choose, with the scale line's text styles.
    /// </summary>
    public partial class ScaleLineAndScaleBar
    {
        private ScaleLineAdornmentLayer _scaleLineAdornmentLayer;
        private ScaleBarAdornmentLayer _scaleBarAdornmentLayer;

        public ScaleLineAndScaleBar()
        {
            InitializeComponent();
        }

        private void Map_Loaded(object sender, RoutedEventArgs e)
        {
            Map.MapUnit = GeographyUnit.Meter;
            Map.Basemap = new GpuBasemap(new MapStyle(ThinkGeoVectorStyles.Dark, new ThinkGeoVectorTileSource(SampleShared.CloudApiKey) { VectorTileCache = new FileTileCache(SampleShared.VectorTileCacheFolder) }));

            // The map's own projection lets the adornments convert the bar's ends to
            // lat/lon and measure the ground distance between them.
            var projection = new Projection(3857);

            _scaleLineAdornmentLayer = new ScaleLineAdornmentLayer
            {
                Projection = projection,
                BackgroundMask = AreaStyle.CreateSimpleAreaStyle(GeoColors.LightBlue, GeoColors.Red)
            };

            _scaleBarAdornmentLayer = new ScaleBarAdornmentLayer
            {
                YOffsetInPixel = -50,
                Projection = projection,
                BackgroundMask = AreaStyle.CreateSimpleAreaStyle(GeoColors.LightBlue, GeoColors.Red)
            };

            Map.AdornmentOverlay.Layers.Add(_scaleLineAdornmentLayer);
            Map.AdornmentOverlay.Layers.Add(_scaleBarAdornmentLayer);
            ApplyUnitSystem();

            Map.CenterPoint = new PointShape(-10778000, 3912000);
            Map.CurrentScale = 77000;

            _ = Map.RefreshAsync();
        }

        private void UnitSystem_Checked(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded) return;

            ApplyUnitSystem();
            _ = Map.AdornmentOverlay.RefreshAsync();
        }

        /// <summary>One system, set on both adornments at once.</summary>
        private void ApplyUnitSystem()
        {
            if (UnitsImperial.IsChecked == true)
            {
                _scaleLineAdornmentLayer.UnitSystem = ScaleLineUnitSystem.ImperialAndMetric;
                _scaleBarAdornmentLayer.UnitFamily = UnitSystem.Imperial;
            }
            else if (UnitsNautical.IsChecked == true)
            {
                _scaleLineAdornmentLayer.UnitSystem = ScaleLineUnitSystem.NauticalMileAndImperial;
                _scaleBarAdornmentLayer.UnitFamily = UnitSystem.NauticalMile;
            }
            else
            {
                _scaleLineAdornmentLayer.UnitSystem = ScaleLineUnitSystem.Default;
                _scaleBarAdornmentLayer.UnitFamily = UnitSystem.Metric;
            }
        }

        private void ChkCustomTextStyles_OnChecked(object sender, RoutedEventArgs e)
        {
            _scaleLineAdornmentLayer.AboveLabelTextStyle = new TextStyle(string.Empty, new GeoFont("Arial", 16, DrawingFontStyles.Italic), GeoBrushes.Blue);
            _scaleLineAdornmentLayer.AboveLabelTextStyle.TextPlacement = TextPlacement.Left;
            _scaleLineAdornmentLayer.AboveLabelTextStyle.YOffsetInPixel = -2;

            _scaleLineAdornmentLayer.BelowLabelTextStyle = new TextStyle(string.Empty, new GeoFont("Arial", 16), GeoBrushes.Red);
            _scaleLineAdornmentLayer.BelowLabelTextStyle.TextPlacement = TextPlacement.Left;
            _scaleLineAdornmentLayer.BelowLabelTextStyle.YOffsetInPixel = 2;

            _ = Map.AdornmentOverlay.RefreshAsync();
        }

        private void ChkCustomTextStyles_OnUnchecked(object sender, RoutedEventArgs e)
        {
            // Null text styles fall back to the defaults.
            _scaleLineAdornmentLayer.AboveLabelTextStyle = null;
            _scaleLineAdornmentLayer.BelowLabelTextStyle = null;

            _ = Map.AdornmentOverlay.RefreshAsync();
        }
    }
}
