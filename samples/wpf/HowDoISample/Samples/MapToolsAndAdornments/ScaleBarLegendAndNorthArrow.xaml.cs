using System;
using System.IO;
using System.Linq;
using System.Windows;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;
using ThinkGeo.UI.Wpf;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// The furniture of a map: a scale line and a scale bar in the units you pick, a legend whose swatches are the styles
    /// the map draws with, a compass with true and magnetic north, and a logo - each one an adornment layer the user can
    /// drag and resize.
    /// </summary>
    public partial class ScaleBarLegendAndNorthArrow
    {
        private ScaleLineAdornmentLayer _scaleLine;
        private ScaleBarAdornmentLayer _scaleBar;

        public ScaleBarLegendAndNorthArrow()
        {
            InitializeComponent();
        }

        private void Map_Loaded(object sender, RoutedEventArgs e)
        {
            Map.MapUnit = GeographyUnit.Meter;
            Map.Basemap = new GpuBasemap(new MapStyle(ThinkGeoVectorStyles.Light, new ThinkGeoVectorTileSource(SampleShared.CloudApiKey) { VectorTileCache = new FileTileCache(SampleShared.VectorTileCacheFolder) }));

            var housingUnits = new ShapeFileFeatureLayer(SampleShared.Shapefile("Frisco 2010 Census Housing Units.shp"));
            housingUnits.FeatureSource.ProjectionConverter = new ProjectionConverter(2276, 3857);

            var legend = new LegendAdornmentLayer
            {
                Title = new LegendItem
                {
                    TextStyle = new TextStyle("Housing Units", new GeoFont("Verdana", 10, DrawingFontStyles.Bold), GeoBrushes.Black),
                },
                Location = AdornmentLocation.UpperRight,
            };
            AddClassBreakStyle(housingUnits, legend);

            var layerOverlay = new LayerOverlay { TileType = TileType.SingleTile };
            layerOverlay.Layers.Add(housingUnits);
            Map.Overlays.Add(layerOverlay);

            // The map's own projection lets the adornments convert screen points to
            // lat/lon: the ground distance of the bar, and the direction of north.
            var projection = new Projection(3857);
            _scaleLine = new ScaleLineAdornmentLayer
            {
                Projection = projection,
                Location = AdornmentLocation.LowerLeft,
            };
            _scaleBar = new ScaleBarAdornmentLayer
            {
                Projection = projection,
                Location = AdornmentLocation.LowerLeft,
                YOffsetInPixel = -45,
            };
            ApplyUnitSystem();

            var compass = new MagneticDeclinationAdornmentLayer(AdornmentLocation.UpperLeft)
            {
                Projection = projection,
                // Clear of the map's zoom bar, which sits in the same corner.
                XOffsetInPixel = 60,
                YOffsetInPixel = 30,
            };
            compass.TrueNorthPointStyle.SymbolSize = 25;
            compass.TrueNorthLineStyle.InnerPen.Width = 2f;
            compass.TrueNorthLineStyle.OuterPen.Width = 5f;
            compass.MagneticNorthLineStyle.InnerPen.Width = 2f;
            compass.MagneticNorthLineStyle.OuterPen.Width = 5f;

            // The lower right corner belongs to the basemap's attribution.
            var logo = new LogoAdornmentLayer(new GeoImage(Path.Combine(AppContext.BaseDirectory, "Resources", "generic-logo.png")))
            {
                Location = AdornmentLocation.LowerRight,
                YOffsetInPixel = -24,
            };

            Map.AdornmentOverlay.Layers.Add(legend);
            Map.AdornmentOverlay.Layers.Add(_scaleLine);
            Map.AdornmentOverlay.Layers.Add(_scaleBar);
            Map.AdornmentOverlay.Layers.Add(compass);
            Map.AdornmentOverlay.Layers.Add(logo);
            ApplyInteraction();

            housingUnits.Open();
            var bounds = housingUnits.GetBoundingBox();
            housingUnits.Close();
            Map.CenterPoint = bounds.GetCenterPoint();
            Map.CurrentScale = MapUtil.GetScale(Map.MapUnit, bounds, Map.MapWidth, Map.MapHeight) * 1.5;

            _ = Map.RefreshAsync();
        }

        /// <summary>
        /// The legend item and the map share one style object: a swatch that is built
        /// separately is a swatch that can lie.
        /// </summary>
        private static void AddClassBreakStyle(FeatureLayer layer, LegendAdornmentLayer legend)
        {
            var housingUnitsStyle = new ClassBreakStyle("H_UNITS");

            var classBreakIntervals = new double[] { 0, 1000, 2000, 3000, 4000, 5000 };
            var colors = GeoColor.GetColorsInHueFamily(GeoColors.Red, classBreakIntervals.Length).Reverse().ToList();

            for (var i = 0; i < classBreakIntervals.Length; i++)
            {
                var classBreak = new ClassBreak(classBreakIntervals[i], AreaStyle.CreateSimpleAreaStyle(new GeoColor(192, colors[i]), GeoColors.White));
                housingUnitsStyle.ClassBreaks.Add(classBreak);

                legend.LegendItems.Add(new LegendItem
                {
                    ImageStyle = classBreak.DefaultAreaStyle,
                    TextStyle = new TextStyle($@">{classBreak.Value} units", new GeoFont("Verdana", 10), GeoBrushes.Black),
                });
            }

            layer.ZoomLevelSet.ZoomLevel01.CustomStyles.Add(housingUnitsStyle);
            layer.ZoomLevelSet.ZoomLevel01.ApplyUntilZoomLevel = ApplyUntilZoomLevel.Level20;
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
                _scaleLine.UnitSystem = ScaleLineUnitSystem.ImperialAndMetric;
                _scaleBar.UnitFamily = UnitSystem.Imperial;
            }
            else if (UnitsNautical.IsChecked == true)
            {
                _scaleLine.UnitSystem = ScaleLineUnitSystem.NauticalMileAndImperial;
                _scaleBar.UnitFamily = UnitSystem.NauticalMile;
            }
            else
            {
                _scaleLine.UnitSystem = ScaleLineUnitSystem.Default;
                _scaleBar.UnitFamily = UnitSystem.Metric;
            }
        }

        private void CustomTextStyles_Changed(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded) return;

            if (CustomTextStyles.IsChecked == true)
            {
                _scaleLine.AboveLabelTextStyle = new TextStyle(string.Empty, new GeoFont("Arial", 16, DrawingFontStyles.Italic), GeoBrushes.Blue)
                {
                    TextPlacement = TextPlacement.Left,
                    YOffsetInPixel = -2,
                };
                _scaleLine.BelowLabelTextStyle = new TextStyle(string.Empty, new GeoFont("Arial", 16), GeoBrushes.Red)
                {
                    TextPlacement = TextPlacement.Left,
                    YOffsetInPixel = 2,
                };
            }
            else
            {
                // Null text styles fall back to the defaults.
                _scaleLine.AboveLabelTextStyle = null;
                _scaleLine.BelowLabelTextStyle = null;
            }

            _ = Map.AdornmentOverlay.RefreshAsync();
        }

        private void Interaction_Changed(object sender, RoutedEventArgs e)
        {
            if (IsLoaded) ApplyInteraction();
        }

        private void ApplyInteraction()
        {
            var dragMode = Draggable.IsChecked == true ? AdornmentDragMode.Draggable : AdornmentDragMode.Fixed;
            var resizeMode = Resizable.IsChecked == true ? AdornmentResizeMode.MaintainAspectRatio : AdornmentResizeMode.Fixed;

            foreach (var adornment in Map.AdornmentOverlay.Layers)
            {
                adornment.DragMode = dragMode;
                adornment.ResizeMode = resizeMode;
            }

            _ = Map.AdornmentOverlay.RefreshAsync();
        }
    }
}
