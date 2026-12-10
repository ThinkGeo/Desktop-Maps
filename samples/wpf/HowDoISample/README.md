# The How Do I Gallery for WPF

One WPF app with a menu of 61 samples, each covering one kind of task a ThinkGeo map can do, with its
source beside the map. Every sample draws its map on the GPU, from a style document, through
`GpuBasemap` - `ThinkGeo.UI.Wpf` and `ThinkGeo.Gpu` **15.2.0-beta008**.

| Terrain and Hillshade | Buildings in 3D | Weather Radar, Grids and Alerts: forecasts | Lane-Level Navigation |
|---|---|---|---|
| <img src="Screenshots/Terrain-and-Hillshade.webp" width="240" alt="Terrain and Hillshade"> | <img src="Screenshots/Buildings-in-3D.webp" width="240" alt="Buildings in 3D"> | <img src="Screenshots/Weather-Grids.webp" width="240" alt="Weather Radar, Grids and Alerts: forecasts"> | <img src="Screenshots/Lane-Level-Navigation.webp" width="240" alt="Lane-Level Navigation"> |
| **Heatmap** | **Globe and Projections** | **Live Flights** | **Weather Radar, Grids and Alerts: radar and alerts** |
| <img src="Screenshots/Heatmap.webp" width="240" alt="Heatmap"> | <img src="Screenshots/Globe-and-Projections.webp" width="240" alt="Globe and Projections"> | <img src="Screenshots/Live-Flights.webp" width="240" alt="Live Flights"> | <img src="Screenshots/Weather-Radar-Grids-and-Alerts.webp" width="240" alt="Weather Radar, Grids and Alerts: radar and alerts"> |

## The samples

| Group | Sample | What it shows | Where to look |
|---|---|---|---|
| Start Here | [Start here](Shell/HomePage.xaml.cs) | Every sample in one table, with what it does, the API to search for and what it draws with | `SampleCatalog` |
|  | [GPU or Classic?](Shell/RendererGuidePage.xaml.cs) | Why a map is drawn with a style document, which way each kind of data goes, where the classic overlays still belong, and what overlays do when the map tilts | `GpuBasemap` |
|  | [Migrate a Classic Layer](Samples/StartHere/MigrateAClassicLayer.xaml.cs) | Translate FeatureLayers styled on their ZoomLevelSets and add them to a MapStyle, beside the classic renderer drawing the same layers, with what does not translate listed | `AddFeatureLayer` |
|  | [Frequently Asked Questions](Samples/StartHere/FaqViewer.cs) | Which gallery to open, style document or classic overlays, API keys, tile caches, blank maps, style.json errors, touch, canceling async calls and click events | `MarkdownDocumentViewer` |
| Maps from a Service - Vector | [Vector Map Providers](Samples/MapsFromAServiceVector/VectorMapProviders.xaml.cs) | ThinkGeo Cloud and OpenFreeMap vector styles, any MVT server by its style URL, and the style URLs of Mapbox, Esri, TomTom and other keyed providers | `ThinkGeoVectorTileSource` |
|  | [WFS and OGC API Features](Samples/MapsFromAServiceVector/WfsAndOgcApiFeatures.xaml.cs) | Pick a layer from a WFS or an OGC API Features service, read the features in the view or under a click, and filter them by their attributes | `WfsV2AsyncFeatureSource` |
| Maps from a Service - Raster | [Raster Map Providers](Samples/MapsFromAServiceRaster/RasterMapProviders.xaml.cs) | ThinkGeo Cloud raster maps, OpenStreetMap and any {z}/{x}/{y} server, and how to use the keyed providers - Azure Maps, Google Maps, HERE and Mapbox | `ThinkGeoRasterTileSource` |
|  | [WMS and WMTS](Samples/MapsFromAServiceRaster/WmsAndWmts.xaml.cs) | A WMS layer picked from the server's capabilities and asked for a day of your choosing, or a WMTS server's tiles as the basemap | `WmsRasterTileSource` |
| Your Data | [Vector File Formats](Samples/YourData/VectorFileFormats.xaml.cs) | A shapefile, GeoJSON, KML, GPX, MapInfo TAB, TinyGeo, CAD, GeoPDF or features built in code, all drawn by one style - only the source line differs | `FeatureSourceVectorTileSource` |
|  | [Raster File Formats](Samples/YourData/RasterFileFormats.xaml.cs) | Open a raster file - GeoTIFF, JPEG 2000, MrSID, or a plain JPEG with its world file read by GdalRasterSource itself - warped to Web Mercator once and served as tiles | `ClassicRasterTileSource` |
|  | [Databases](Samples/YourData/Databases.xaml.cs) | Open a table from a database - SQLite, a GeoPackage, an Esri file geodatabase, PostgreSQL / PostGIS or SQL Server; the connection is the only line that differs | `FeatureSourceVectorTileSource` |
|  | [Offline Tiles (MBTiles, PMTiles)](Samples/YourData/OfflineTiles.xaml.cs) | Tiles off disk with no network: MBTiles and PMTiles archives, vector or raster, and a folder of z/x/y images written by QGIS | `MbTilesVectorTileSource` |
|  | [Nautical Charts (S-57)](Samples/YourData/NauticalCharts.xaml.cs) | An S-57 chart drawn with its S-52 styling for the ship's draft, and asked along a route about the depth, the hazards nearby and the restricted areas | `NauticalChartsFeatureLayer` |
| Styling | [Render Points, Lines and Polygons](Samples/Styling/RenderPointsLinesAndPolygons.xaml.cs) | Parks, streets and hotels styled and labeled from the style document beside the map, editable while it runs, and exported from the same document to a vector PDF | `GpuBasemap` |
|  | [Render Based on Rules](Samples/Styling/RenderBasedOnRules.xaml.cs) | One world map styled five ways - by value, by range, by filter, by condition and by zoom level - each document editable while the map runs | `SetStyleAsync` |
|  | [Render Based on Code](Samples/Styling/RenderBasedOnCode.xaml.cs) | What a style document cannot hold: layers switched by the clock, a C# paint function over each state, and dot-density points generated as data | `StyleLayer.CreateFill` |
|  | [Icons, Hatches and Dash Patterns](Samples/Styling/IconsHatchesAndDashPatterns.xaml.cs) | Frisco drawn with everything beyond a plain color: hatched parks, trails dashed by kind, a dash-dot city limit, and icons from a classic point style and a PNG file | `MapStyle.Images` |
|  | [Labels and Fonts](Samples/Styling/LabelsAndFonts.xaml.cs) | Eight label lessons in editable documents: curved text, anchors, priority, wrapping, optional text, vertical CJK, several columns and offline fonts | `SetStyleAsync` |
|  | [Customize the Basemap](Samples/Styling/CustomizeTheBasemap.xaml.cs) | Aerial imagery under the basemap's roads and labels, its colors changed, its layers switched one by one, and your own layer inserted where you choose in its stack | `MapStyle.MoveLayer` |
|  | [Heatmap](Samples/Styling/Heatmap.xaml.cs) | Render point observations as a heatmap, with radius, intensity, opacity and color ramp on live controls | `SetHeatmapPaint` |
|  | [Isolines](Samples/Styling/Isolines.xaml.cs) | Contour lines interpolated from mosquito counts at scattered points, labeled, with filled bands, levels, line width and interpolation on live controls | `AddIsolines` |
|  | [Color Utilities](Samples/Styling/ColorUtilities.xaml.cs) | Frisco's census blocks shaded by housing units in a family of colors - hue, triad, analogous and more - generated by the ThinkGeo Cloud | `ColorCloudClient` |
| Dynamic Data | [Dynamic Rendering](Samples/DynamicData/DynamicRendering.xaml.cs) | State populations from 1950 to 2020 as circles that grow and change color as you drag or play the year slider | `DynamicSource.SetPoint` |
|  | [Live Flights](Samples/DynamicData/LiveFlights.xaml.cs) | Every aircraft OpenSky reports airborne, flying across the map at a speed you set; hover one for its callsign, altitude and trail | `DynamicSource` |
|  | [GPS Navigation](Samples/DynamicData/GpsNavigation.xaml.cs) | A car drives a recorded GPS route to the Empire State Building, the camera following and turning with it, or holding still over the whole route | `DynamicSource.SetLine` |
|  | [Weather Radar, Grids and Alerts](Samples/DynamicData/WeatherRadarGridsAndAlerts.xaml.cs) | US weather as layers that stack: the radar loop, sky cover and wind forecasts, NOAA's warnings and station temperatures | `GeoImageRasterTileSource` |
| 3D & Camera | [Buildings in 3D](Samples/3DAndCamera/BuildingsIn3D.xaml.cs) | Manhattan's buildings standing up from the basemap style on a map that opens tilted over Fifth Avenue and Central Park; switch between the light and the dark theme | `TiltAngle` |
|  | [Extrude Your Own Data in 3D](Samples/3DAndCamera/ExtrudeYourOwnDataIn3D.xaml.cs) | US states standing as tall as their population, or Frisco's census blocks as tall as their housing units: a fill-extrusion layer over your own shapefile, on a tilted map | `fill-extrusion` |
|  | [Terrain and Hillshade](Samples/3DAndCamera/TerrainAndHillshade.xaml.cs) | Aerial imagery draped over Mount Rainier's terrain, or a vector map shaded by a hillshade, with an elevation profile between two clicks | `MapStyle.SetTerrain` |
|  | [Lane-Level Navigation](Samples/3DAndCamera/LaneLevelNavigation.xaml.cs) | An in-car view through the Wolfsburg OpenDRIVE HD map: every lane and its paint, a follow camera, the current lane and the next lane change | `FeatureSourceVectorTileSource` |
|  | [Camera Flights](Samples/3DAndCamera/CameraFlights.xaml.cs) | Fly from city to city: up and over the map, then down onto the next place, turning to its heading and tilting to look along its streets - or let it tour them all | `ZoomToAsync` |
| Map Navigation | [Map Navigation](Samples/MapNavigation/MapNavigation.xaml.cs) | Pan, zoom, rotate and tilt around the Empire State Building by mouse, touch or code, and watch the map's events arrive in a log | `ZoomToAsync` |
|  | [Restrict Map Extent](Samples/MapNavigation/RestrictMapExtent.xaml.cs) | Keep the view inside a box over downtown Dallas and the zoom between 1:2,000 and 1:50,000, each limit switchable | `RestrictExtent` |
|  | [Overview Map](Samples/MapNavigation/OverviewMap.xaml.cs) | A small overview map whose red frame follows and turns with the main map's view; click the overview to recenter the main map there | `CurrentExtentChanged` |
| Markers & Popups | [Markers and Popups](Samples/MarkersAndPopups/MarkersAndPopups.xaml.cs) | Frisco's hotels as markers that open popups with their data; add, drag and remove markers, one an animated WPF control, on a tilting map | `SimpleMarkerOverlay` |
|  | [Cluster Markers](Samples/MarkersAndPopups/ClusterMarkers.xaml.cs) | Points clustered into markers recomputed for the view: zoom and the clusters split, click one to zoom into it | `SimpleMarkerOverlay` |
| Map Tools & Adornments | [Map Tool Controls](Samples/MapToolsAndAdornments/MapToolControls.xaml.cs) | The map's built-in tools - pan zoom bar, logo, mouse coordinates in three formats - turned on and off, and how they differ from adornments | `MapTools` |
|  | [Scale Bar, Legend and North Arrow](Samples/MapToolsAndAdornments/ScaleBarLegendAndNorthArrow.xaml.cs) | A scale line and bar in three unit systems, a legend that shares the map's styles, a true and magnetic north compass and a logo, all draggable | `AdornmentLayer` |
|  | [Graticule Lines](Samples/MapToolsAndAdornments/GraticuleLines.xaml.cs) | A latitude and longitude grid labeled in degrees at the map's edges, finer as you zoom in | `GraticuleAdornmentLayer` |
|  | [Measure Distance and Area](Samples/MapToolsAndAdornments/MeasureDistanceAndArea.xaml.cs) | Measure distance and area on the map with the overlay that annotates as you draw | `MeasureInteractiveOverlay` |
| Draw & Edit | [Edit Features](Samples/DrawAndEdit/EditFeatures.xaml.cs) | Draw points, lines and polygons, edit them with handles and vertices, delete them, measure them, and watch the TrackOverlay and EditOverlay events in a log | `EditOverlay` |
|  | [Edit with Snapping and Constraints](Samples/DrawAndEdit/EditWithSnappingAndConstraints.xaml.cs) | Snap vertices to schools, keep them 300 m apart, keep rectangles rectangular and type exact coordinates - each rule a vertex event | `VertexMovingEditInteractiveOverlayEventArgs` |
| Shapes & Spatial Queries | [Identify and Query Features](Samples/ShapesAndSpatialQueries/IdentifyAndQueryFeatures.xaml.cs) | Select Frisco's parks by a click, a box or their attributes, see them highlighted, and read their columns in a table that flies the map to each | `GetFeaturesByColumnValue` |
|  | [Find Features by Spatial Relation](Samples/ShapesAndSpatialQueries/FindFeaturesBySpatialRelation.xaml.cs) | Draw a point, line or polygon and see which Frisco zoning parcels match each spatial relation; equal finds subdivision plats recorded twice | `QueryTools` |
|  | [Shape Operations](Samples/ShapesAndSpatialQueries/ShapeOperations.xaml.cs) | Union, buffer, simplify, rotate, scale, hull, intersection and more, and the measurements - area, perimeter, center, shortest line - one call each | `BaseShape` |
|  | [Validate Topology](Samples/ShapesAndSpatialQueries/ValidateTopology.xaml.cs) | Every rule TopologyValidator checks - what points may touch, what lines may cross, what polygons may leave between them - on shapes small enough to see the answer | `TopologyValidator` |
| Projections | [Project Features](Samples/Projections/ProjectFeatures.xaml.cs) | Frisco's subdivisions projected by their source as it reads them, and typed longitude/latitude converted locally or by the ThinkGeo Cloud | `ProjectionConverter` |
|  | [Reproject a Raster](Samples/Projections/ReprojectARaster.xaml.cs) | World.tif warped into EPSG:9311, or ThinkGeo Cloud or OpenStreetMap tiles warped into EPSG:4326 - the same GdalProjectionConverter on the layer either way | `GdalProjectionConverter` |
|  | [Globe and Projections](Samples/Projections/GlobeAndProjections.xaml.cs) | Satellite imagery or vector streets morphing between a globe, Web Mercator, Robinson, Mollweide and more projections - zoom and pan as usual | `DisplayProjection` |
|  | [Cross the Dateline](Samples/Projections/CrossTheDateline.xaml.cs) | A Los Angeles to Shanghai flight across the antimeridian, stored with continuous longitudes so it stays whole on the globe and in Web Mercator | `DisplayProjection.Globe` |
|  | [Measure in the Right Projection](Samples/Projections/MeasureInTheRightProjection.xaml.cs) | Drag Greenland toward the equator: the ground it covers never changes, the area Web Mercator gives it falls from several times too big to the truth | `ProjectionConverter` |
|  | [CPU vs GPU Projection](Samples/Projections/CpuVsGpuProjection.xaml.cs) | The same world shapefile projected by the CPU as it is read on the left and by the GPU as it is drawn on the right, with what each switch costs | `ProjectionConverter` |
| Cloud Services | [Geocoding and Time Zones](Samples/CloudServices/GeocodingAndTimeZones.xaml.cs) | Type an address to see the matches on the map, or click the map for the addresses and places around that point and the time zone it is in, with the local time | `GeocodingCloudClient` |
|  | [Routing and Drive-Time Areas](Samples/CloudServices/Routing.xaml.cs) | Driving directions through five stops, in the order given or in the shortest order, or the areas you can reach in 15 to 60 minutes from a point you click | `RoutingCloudClient` |
|  | [Elevation](Samples/CloudServices/Elevation.xaml.cs) | Draw a point, a line or an area and see the elevation along it, with the average, highest and lowest | `ElevationCloudClient` |
| Printing & Export | [Print the Map](Samples/PrintingAndExport/PrintTheMap.xaml.cs) | A page of map, legend, scale bar, title and table you can rearrange on screen, then save as a PDF; the map can come from feature layers or from a style document | `PrinterLayoutDocument` |
|  | [Export an Image](Samples/PrintingAndExport/ExportAnImage.xaml.cs) | Save the map as a PNG - a snapshot of what is on screen, or layers drawn off screen into an image - with a world file if you want it placed in a GIS | `GetSnapshot` |
| Extending the SDK | [Custom Feature Source](Samples/ExtendingTheSdk/CustomFeatureSources.xaml.cs) | Points read from a CSV file by a FeatureSource subclass, drawn by the style document like any built-in source | `GetAllFeaturesCore` |
|  | [Custom Tile Source](Samples/ExtendingTheSdk/CustomTileSource.xaml.cs) | Raster tiles made in code by a RasterTileSource subclass: the tile grid with each tile's z/x/y address over the basemap, or the Mandelbrot set computed for each tile | `RasterTileSource` |
|  | [Handle Tile Failures](Samples/ExtendingTheSdk/HandleTileFailures.xaml.cs) | An aerial layer with a wrong key fails every tile; TileLoadFailed reports each one, and the handler decides what is drawn and whether to retry | `TileLoadFailed` |
|  | [Custom Adornment Layer](Samples/ExtendingTheSdk/CustomAdornmentLayer.xaml.cs) | Range rings around the center of the view, drawn over the map by an AdornmentLayer subclass that paints straight onto the canvas | `AdornmentLayer` |

## How the source is laid out

| | |
|---|---|
| [`Samples`](Samples) | The samples. Each one is a XAML page and its code-behind, in a folder named after its group: *3D & Camera > Terrain and Hillshade* is `Samples/3DAndCamera/TerrainAndHillshade.xaml.cs`. |
| [`Shell`](Shell) | The menu, the search, the code pane and the start pages. The menu is the list in [`Shell/SampleCatalog.cs`](Shell/SampleCatalog.cs). |
| [`Data`](Data) | The sample data, copied to the output folder. |
| [`samples.json`](samples.json) | The menu as JSON, for the documentation and for AI assistants. It is written from the catalog by running the gallery with `--export-catalog <folder>`; `--sample <name>` opens the gallery on one sample, by its class name or title. |

## Building it

Open `HowDoI.v15.sln` in Visual Studio and press F5. From a command line, in this folder:

```
dotnet run --project ThinkGeo.UI.Wpf.HowDoI.v15.csproj -c Release
```

- It needs Windows and the .NET 10 SDK. The ThinkGeo packages themselves support .NET 8 and later.
- It builds for x64, because `ThinkGeo.FileGeoDatabase` uses a native library that is 64-bit only.
- The project builds against the published NuGet packages, so a clone of this repository is all
  it needs. Samples that show ThinkGeo Cloud maps or other online services need an internet
  connection.

The samples carry a ThinkGeo Cloud key for evaluation, in `Samples/SampleShared.cs`. Sign up at
[https://cloud.thinkgeo.com](https://cloud.thinkgeo.com) for a key of your own.

New to ThinkGeo on the desktop? The [quick start guide](https://docs.thinkgeo.com/products/desktop-maps/quickstart/)
puts a first map in a window; its finished project is in
[`quick-start-guide`](../../../quick-start-guide/QuickStartGuide_Wpf). For the classic overlays
and .NET Framework, see the [classic gallery](../HowDoISample.Classic).
