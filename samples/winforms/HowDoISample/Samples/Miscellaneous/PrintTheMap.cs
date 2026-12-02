using System;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.Windows.Forms;
using ThinkGeo.Core;

namespace ThinkGeo.UI.WinForms.HowDoI
{
    public class PrintTheMap : UserControl
    {
        public PrintTheMap()
        {
            InitializeComponent();
        }

        private async void Form_Load(object sender, EventArgs e)
        {
            SetupMapForPrinting();
            AddPageTitleLabel();
            AddMapLayers();
            AddMosquitoDataGrid();
            await mapView.RefreshAsync();
        }

        /// <summary>
        /// Creates a PrintDocument and draws all the layers for it to print onto.
        /// </summary>
        private async void printMap_Click(object sender, EventArgs e)
        {
            try
            {
                var printerOverlay = (PrinterInteractiveOverlay)mapView.InteractiveOverlays["printerOverlay"];
                var pageLayer = (PagePrinterLayoutAsyncLayer)printerOverlay.PrinterLayoutAsyncLayers["pageLayer"];

                // Create a printDocument that matches the size of our pageLayer
                var printDocument = new PrintDocument
                {
                    DefaultPageSettings =
                    {
                        Landscape = pageLayer.Orientation == PrinterOrientation.Landscape,
                        PaperSize = new PaperSize("AnsiA", 850, 1100)
                    }
                };

                // Create a printerGeoCanvas that will allow us to print Layers onto the printDocument
                var printerGeoCanvas = new PrinterGeoCanvas
                {
                    DrawingArea = new Rectangle(0, 0, (int)printDocument.DefaultPageSettings.PrintableArea.Width, (int)printDocument.DefaultPageSettings.PrintableArea.Height)
                };

                // Start drawing on the printDocument
                printerGeoCanvas.BeginDrawing(printDocument, pageLayer.GetPosition(), mapView.MapUnit);

                // Draw the layout, then send the print commands to the printer
                await BuildLayoutDocument(printerOverlay).DrawAsync(printerGeoCanvas);
                printerGeoCanvas.EndDrawing();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error");
            }
        }

        /// <summary>
        /// Exports the same layout as a cross-platform vector PDF.
        /// </summary>
        private async void exportPdf_Click(object sender, EventArgs e)
        {
            try
            {
                var printerOverlay = (PrinterInteractiveOverlay)mapView.InteractiveOverlays["printerOverlay"];

                var saveFileDialog = new SaveFileDialog
                {
                    Filter = "PDF Document|*.pdf",
                    FileName = "FriscoMosquitoReport.pdf"
                };
                if (saveFileDialog.ShowDialog() != DialogResult.OK) return;

                // The PDF page takes the size of the layout's sheet.
                using (var stream = File.Create(saveFileDialog.FileName))
                {
                    await BuildLayoutDocument(printerOverlay).ExportPdfAsync(stream);
                }

                Process.Start(new ProcessStartInfo(saveFileDialog.FileName) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error");
            }
        }

        /// <summary>
        /// Collects what is on screen into a one page document for output.
        /// </summary>
        private static PrinterLayoutDocument BuildLayoutDocument(PrinterInteractiveOverlay printerOverlay)
        {
            // The page layer is the sheet, so it stays out of the layers: it is drawn on screen to
            // show where the paper is, not printed onto the paper.
            var page = new PrinterLayoutPage((PagePrinterLayoutAsyncLayer)printerOverlay.PrinterLayoutAsyncLayers["pageLayer"]);
            foreach (var layoutLayer in printerOverlay.PrinterLayoutAsyncLayers)
            {
                if (!(layoutLayer is PagePrinterLayoutAsyncLayer))
                {
                    page.Layers.Add(layoutLayer);
                }
            }

            var document = new PrinterLayoutDocument();
            document.Pages.Add(page);
            return document;
        }

        private void SetupMapForPrinting()
        {
            // Set the map's unit of measurement to meters(Spherical Mercator)
            mapView.MapUnit = GeographyUnit.Meter;

            // Set the map's ZoomLevelSet to a set of common printer zoom settings
            var zoomLevelSet = 
                new PrinterZoomLevelSet(GeographyUnit.Meter, PrinterLayoutHelper.GetPointsPerGeographyUnit(GeographyUnit.Meter));
            mapView.ZoomScales = zoomLevelSet.GetScales();
            mapView.MinimumScale = mapView.ZoomScales[19];

            var printerOverlay = new PrinterInteractiveOverlay();
            var pageLayer = new PagePrinterLayoutAsyncLayer(PrinterPageSize.AnsiA, PrinterOrientation.Portrait)
            {
                // Style the pageLayer to appear to look like a piece of paper
                BackgroundMask = AreaStyle.CreateSimpleAreaStyle(GeoColors.White, GeoColors.Black)
            };

            // Add the pageLayer to the printerOverlay
            printerOverlay.PrinterLayoutAsyncLayers.Add("pageLayer", pageLayer);

            // Add the printerOverlay to the map
            mapView.InteractiveOverlays.Add("printerOverlay", printerOverlay);

            // Set the map extent
            mapView.CurrentExtent = pageLayer.GetPosition().GetBoundingBox();
        }

        /// <summary>
        /// Adds a title to the top of the page
        /// </summary>
        private void AddPageTitleLabel()
        {
            var printerOverlay = (PrinterInteractiveOverlay)mapView.InteractiveOverlays["printerOverlay"];

            var titleLabel = new LabelPrinterLayoutAsyncLayer("Frisco Mosquito Report - 5/5/2020", new GeoFont("Verdana", 8), GeoBrushes.Black)
            {
                PrinterWrapMode = PrinterWrapMode.AutoSizeText
            };
            titleLabel.SetPosition(7.5, .5, 0, 4.75, PrintingUnit.Inch);

            printerOverlay.PrinterLayoutAsyncLayers.Add(titleLabel);
        }

        /// <summary>
        /// Creates various layers from shapefile data and adds them to a mapPrinterLayer that will be able to translate the layers into print commands
        /// </summary>
        private void AddMapLayers()
        {
            var printerOverlay = (PrinterInteractiveOverlay)mapView.InteractiveOverlays["printerOverlay"];
            var pageLayer = (PagePrinterLayoutAsyncLayer)printerOverlay.PrinterLayoutAsyncLayers["pageLayer"];

            /***************************
             * Create cityLimits layer *
             ***************************/
            var cityLimits = new ShapeFileFeatureLayer(@"./Data/Shapefile/FriscoCityLimits.shp");

            // Style cityLimits layer
            cityLimits.ZoomLevelSet.ZoomLevel01.DefaultAreaStyle = AreaStyle.CreateSimpleAreaStyle(GeoColors.Transparent, GeoColors.Black, 2);
            cityLimits.ZoomLevelSet.ZoomLevel01.DefaultAreaStyle.DrawingLevel = DrawingLevel.LevelFour;
            cityLimits.ZoomLevelSet.ZoomLevel01.ApplyUntilZoomLevel = ApplyUntilZoomLevel.Level20;

            // Project cityLimits layer to Spherical Mercator to match the mapLayer projection
            cityLimits.FeatureSource.ProjectionConverter = new ProjectionConverter(2276, 3857);

            /************************
             * Create streets layer *
             ************************/
            var streets = new ShapeFileFeatureLayer(@"./Data/Shapefile/Streets.shp");

            // Style streets layer
            var majorStreetsStyle = new FilterStyle();
            majorStreetsStyle.Conditions.Add(new FilterCondition("SUBTYPE", "<= 6"));
            majorStreetsStyle.Styles.Add(LineStyle.CreateSimpleLineStyle(GeoColors.DarkGray, 1, true));
            streets.ZoomLevelSet.ZoomLevel01.CustomStyles.Add(majorStreetsStyle);
            streets.ZoomLevelSet.ZoomLevel01.ApplyUntilZoomLevel = ApplyUntilZoomLevel.Level20;

            // Project streets layer to Spherical Mercator to match the mapLayer projection
            streets.FeatureSource.ProjectionConverter = new ProjectionConverter(2276, 3857);

            /**********************
             * Create parks layer *
             **********************/
            var parks = new ShapeFileFeatureLayer(@"./Data/Shapefile/Parks.shp");

            // Style parks layer
            parks.ZoomLevelSet.ZoomLevel01.DefaultAreaStyle = AreaStyle.CreateSimpleAreaStyle(GeoColors.LightGray, GeoColors.Transparent);
            parks.ZoomLevelSet.ZoomLevel01.ApplyUntilZoomLevel = ApplyUntilZoomLevel.Level20;

            // Project parks layer to Spherical Mercator to match the mapLayer projection
            parks.FeatureSource.ProjectionConverter = new ProjectionConverter(2276, 3857);

            /*************************
             * Create mosquitoSightings layer *
             *************************/
            var mosquitoSightings = new ShapeFileFeatureLayer(@"./Data/Shapefile/Frisco_Mosquitos.shp");

            // Style parks layer
            var mayFifthSightings = new FilterStyle();
            mayFifthSightings.Conditions.Add(new FilterCondition("DateCollec", "20200505"));
            mayFifthSightings.Styles.Add(PointStyle.CreateSimpleCircleStyle(GeoColors.Black, 10, GeoColors.White, 2));
            mayFifthSightings.Styles.Add(TextStyle.CreateSimpleTextStyle("TrapSite", "Verdana", 8, DrawingFontStyles.Bold, GeoColors.Black, GeoColors.White, 2, 0, 6));
            mosquitoSightings.ZoomLevelSet.ZoomLevel01.CustomStyles.Add(mayFifthSightings);
            mosquitoSightings.ZoomLevelSet.ZoomLevel01.DefaultPointStyle.DrawingLevel = DrawingLevel.LevelFour;
            mosquitoSightings.ZoomLevelSet.ZoomLevel01.ApplyUntilZoomLevel = ApplyUntilZoomLevel.Level20;

            // Project parks layer to Spherical Mercator to match the mapLayer projection
            mosquitoSightings.FeatureSource.ProjectionConverter = new ProjectionConverter(2276, 3857);

            /********************************
             * Create mapPrinterLayer layer *
             *******************************/
            // Open cityLimits layer to get the bounding box for the mapLayer
            cityLimits.Open();
            var mapExtent = cityLimits.GetBoundingBox();
            cityLimits.Close();

            // Create the mapPrinterLayer, adding the FeatureLayers that we want to print
            var mapPrinterLayer = new MapPrinterLayoutAsyncLayer(new LayerBase[] { cityLimits, streets, parks, mosquitoSightings }, mapExtent, GeographyUnit.Meter);
            mapPrinterLayer.DrawingMode = MapPrinterDrawingMode.Vector;

            // Set the position of the map using the pageLayer's centerPoint
            var pageCenter = pageLayer.GetPosition().GetCenterPoint();
            mapPrinterLayer.SetPosition(7.5, 5, pageCenter.X, pageCenter.Y + 1.75, PrintingUnit.Inch);

            printerOverlay.PrinterLayoutAsyncLayers.Add(mapPrinterLayer);
        }

        /// <summary>
        /// Creates a DataGridLayer containing mosquito trap data collected on 5/5/2020
        /// </summary>
        private void AddMosquitoDataGrid()
        {
            var printerOverlay = (PrinterInteractiveOverlay)mapView.InteractiveOverlays["printerOverlay"];
            var pageLayer = (PagePrinterLayoutAsyncLayer)printerOverlay.PrinterLayoutAsyncLayers["pageLayer"];

            // Create a table with columns
            var table = new DataTable();
            table.Columns.Add("TRAP SITE");
            table.Columns.Add("ADDRESS");
            table.Columns.Add("MALES");
            table.Columns.Add("FEMALES");
            table.Columns.Add("WEST NILE DETECTED");

            // Load in the mosquito feature source data
            var mosquitoFeatureSource = new ShapeFileFeatureSource(@"./Data/Shapefile/Frisco_Mosquitos.shp");

            // Query the data for all features whose data was collected on 5/5/2020
            mosquitoFeatureSource.Open();
            var trapSites = mosquitoFeatureSource.GetFeaturesByColumnValue("DateCollec", "20200505", ReturningColumnsType.AllColumns);
            mosquitoFeatureSource.Close();

            // Add a row to the table for every feature
            foreach (var trapSite in trapSites)
            {
                table.Rows.Add(trapSite.ColumnValues["TrapSite"], trapSite.ColumnValues["Address"], trapSite.ColumnValues["Male"], trapSite.ColumnValues["Female"], trapSite.ColumnValues["WestNileMo"]);
            }

            // Create the dataGridLayer that will display the mosquito data
            var dataGridLayer = new DataGridPrinterLayoutAsyncLayer(table, new GeoFont("Verdana", 8), new GeoFont("Verdana", 8, DrawingFontStyles.Bold));

            // Set the position of the map using the pageLayer's centerPoint
            var pageCenter = pageLayer.GetPosition().GetCenterPoint();
            dataGridLayer.SetPosition(7.5, 4, pageCenter.X, pageCenter.Y - 3, PrintingUnit.Inch);

            // Add the dataGridLayer to the PrinterLayoutAsyncLayers collection to print later
            printerOverlay.PrinterLayoutAsyncLayers.Add(dataGridLayer);
        }

        #region Component Designer generated code
        private Panel panel1;
        private Button printMap;
        private Button exportPdf;
        private Label label1;


        private MapView mapView;

        private void InitializeComponent()
        {
            this.mapView = new ThinkGeo.UI.WinForms.MapView();
            this.panel1 = new System.Windows.Forms.Panel();
            this.label1 = new System.Windows.Forms.Label();
            this.printMap = new System.Windows.Forms.Button();
            this.exportPdf = new System.Windows.Forms.Button();
            this.panel1.SuspendLayout();
            this.SuspendLayout();
            // 
            // mapView
            // 
            this.mapView.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.mapView.BackColor = System.Drawing.Color.White;
            this.mapView.CurrentScale = 0D;
            this.mapView.Location = new System.Drawing.Point(0, 0);
            this.mapView.MapResizeMode = MapResizeMode.PreserveScale;
            this.mapView.MaximumScale = 1.7976931348623157E+308D;
            this.mapView.MinimumScale = 200D;
            this.mapView.Name = "mapView";
            this.mapView.RestrictExtent = null;
            this.mapView.RotationAngle = 0F;
            this.mapView.Size = new System.Drawing.Size(1242, 620);
            this.mapView.TabIndex = 0;
            // 
            // panel1
            // 
            this.panel1.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top
            | System.Windows.Forms.AnchorStyles.Right)));
            this.panel1.BackColor = System.Drawing.Color.Gray;
            this.panel1.Controls.Add(this.exportPdf);
            this.panel1.Controls.Add(this.printMap);
            this.panel1.Controls.Add(this.label1);
            this.panel1.Location = new System.Drawing.Point(953, 10);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(279, 147);
            this.panel1.TabIndex = 1;
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F);
            this.label1.ForeColor = System.Drawing.Color.White;
            this.label1.Location = new System.Drawing.Point(18, 21);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(135, 25);
            this.label1.TabIndex = 0;
            this.label1.Text = "Print Controls:";
            // 
            // printMap
            // 
            this.printMap.Font = new System.Drawing.Font("Microsoft Sans Serif", 10F);
            this.printMap.ForeColor = System.Drawing.Color.Black;
            this.printMap.Location = new System.Drawing.Point(3, 60);
            this.printMap.Name = "printMap";
            this.printMap.Size = new System.Drawing.Size(273, 33);
            this.printMap.TabIndex = 1;
            this.printMap.Text = "Print Map";
            this.printMap.UseVisualStyleBackColor = true;
            this.printMap.Click += new System.EventHandler(this.printMap_Click);
            //
            // exportPdf
            //
            this.exportPdf.Font = new System.Drawing.Font("Microsoft Sans Serif", 10F);
            this.exportPdf.ForeColor = System.Drawing.Color.Black;
            this.exportPdf.Location = new System.Drawing.Point(3, 99);
            this.exportPdf.Name = "exportPdf";
            this.exportPdf.Size = new System.Drawing.Size(273, 33);
            this.exportPdf.TabIndex = 2;
            this.exportPdf.Text = "Export to PDF";
            this.exportPdf.UseVisualStyleBackColor = true;
            this.exportPdf.Click += new System.EventHandler(this.exportPdf_Click);
            // 
            // PrintTheMap
            // 
            this.Controls.Add(this.panel1);
            this.Controls.Add(this.mapView);
            this.Name = "PrintTheMap";
            this.Size = new System.Drawing.Size(1242, 620);
            this.Load += new System.EventHandler(this.Form_Load);
            this.panel1.ResumeLayout(false);
            this.panel1.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion Component Designer generated code
    }
}