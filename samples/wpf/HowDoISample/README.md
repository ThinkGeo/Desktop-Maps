# The How Do I Gallery for WPF

One WPF app with a menu of 66 samples, each showing one thing a ThinkGeo map can do, with its
source beside the map. Every sample draws its map on the GPU, from a style document, through
`GpuBasemap` - `ThinkGeo.UI.Wpf` and `ThinkGeo.Gpu` **15.1.0**.

| Terrain and Hillshade | Buildings in 3D | Weather Grids | Lane-Level Navigation |
|---|---|---|---|
| <img src="Screenshots/Terrain-and-Hillshade.webp" width="240" alt="Terrain and Hillshade"> | <img src="Screenshots/Buildings-in-3D.webp" width="240" alt="Buildings in 3D"> | <img src="Screenshots/Weather-Grids.webp" width="240" alt="Weather Grids"> | <img src="Screenshots/Lane-Level-Navigation.webp" width="240" alt="Lane-Level Navigation"> |
| **Heatmap** | **Globe and Projections** | **Live Flights** | **Weather Radar** |
| <img src="Screenshots/Heatmap.webp" width="240" alt="Heatmap"> | <img src="Screenshots/Globe-and-Projections.webp" width="240" alt="Globe and Projections"> | <img src="Screenshots/Live-Flights.webp" width="240" alt="Live Flights"> | <img src="Screenshots/Weather-Radar.webp" width="240" alt="Weather Radar"> |

## The samples

| Group | Sample | What it shows | Where to look |
|---|---|---|---|
| Start Here | [Start here](Shell/HomePage.xaml.cs) | Every sample in one table, with what it does, the API to search for and what it draws with | `SampleCatalog` |
|  | [GPU or Classic?](Shell/RendererGuidePage.xaml.cs) | Why a map is drawn with a style document, which way each kind of data goes, where the classic overlays still belong, and what overlays do when the map tilts | `GpuBasemap` |
|  | [Migrate a Classic Layer](Samples/StartHere/MigrateAClassicLayer.xaml.cs) | Translate FeatureLayers styled on their ZoomLevelSets and add them to a MapStyle, beside the classic renderer drawing the same layers, with what does not translate listed | `AddFeatureLayer` |
|  | [Frequently Asked Questions](Samples/StartHere/FaqViewer.cs) | Which gallery to open, style document or classic overlays, API keys, tile caches, blank maps, style.json errors, touch, canceling async calls and click events | `MarkdownDocumentViewer` |
| Maps from a Service - Vector | [Vector Map Providers](Samples/MapsFromAServiceVector/VectorMapProviders.xaml.cs) | ThinkGeo Cloud (light, dark) and OpenFreeMap's free keyless styles, any MVT server by the URL of its style document, and the keyed providers - Mapbox, Esri, TomTom and more - as a page of their style URLs | `ThinkGeoVectorTileSource` |
|  | [WFS](Samples/MapsFromAServiceVector/Wfs.xaml.cs) | Dutch cadastral parcels from PDOK's WFS V2 service merged into the basemap style, numbered from their own attributes once you zoom in | `WfsV2AsyncFeatureSource` |
|  | [OGC API Feature Server](Samples/MapsFromAServiceVector/OgcApiFeatureServer.xaml.cs) | The named places of Spain from IGN's OGC API Features service, merged into the basemap style as dots labeled from their own attributes | `OgcApiAsyncFeatureSource` |
|  | [NOAA Weather](Samples/MapsFromAServiceVector/NoaaWeather.xaml.cs) | NOAA's live feeds over the basemap - weather stations as dots colored by their current temperature, or the active weather warnings as areas colored by severity | `NoaaWeatherStationFeatureSource` |
| Maps from a Service - Raster | [Raster Map Providers](Samples/MapsFromAServiceRaster/RasterMapProviders.xaml.cs) | ThinkGeo Cloud (light, dark, aerial, hybrid), OpenStreetMap and any {z}/{x}/{y} tile server you type the URL of, one tile source each, and the keyed providers - Azure Maps, Google Maps, HERE and Mapbox - as a page of their classes and one-line usage | `ThinkGeoRasterTileSource` |
|  | [WMS](Samples/MapsFromAServiceRaster/Wms.xaml.cs) | NASA GIBS true-color imagery of the Earth two days ago over the basemap - one GetMap request per web-mercator tile | `WmsRasterTileSource` |
|  | [WMTS](Samples/MapsFromAServiceRaster/Wmts.xaml.cs) | The Swiss national map from swisstopo's WMTS server as the basemap, read through its web-mercator tile matrix set | `WmtsRasterTileSource` |
| Your Data | [Vector File Formats](Samples/YourData/VectorFileFormats.xaml.cs) | Open a vector file - a shapefile, GeoJSON, KML, GPX, MapInfo TAB, TinyGeo, CAD, a GeoPDF - or features built in code, all drawn by one style; reading the format is the only line that differs | `FeatureSourceVectorTileSource` |
|  | [Raster File Formats](Samples/YourData/RasterFileFormats.xaml.cs) | Open a raster file - GeoTIFF, JPEG 2000, MrSID, or a plain JPEG with its world file read by GdalRasterSource itself - warped to Web Mercator once and served as tiles | `ClassicRasterTileSource` |
|  | [Databases](Samples/YourData/Databases.xaml.cs) | Open a table from a database - SQLite, a GeoPackage, an Esri file geodatabase, PostgreSQL / PostGIS or SQL Server; the connection is the only line that differs | `FeatureSourceVectorTileSource` |
|  | [Offline Tiles](Samples/YourData/OfflineTiles.xaml.cs) | Serve tiles off disk with no network - an MBTiles or PMTiles archive, vector or raster, or a folder of z/x/y images written by QGIS; opening the archive is the only line that differs | `MbTilesVectorTileSource` |
|  | [Nautical Charts](Samples/YourData/NauticalCharts.xaml.cs) | Draw an S-57 chart with its embedded S-52 styling, colored for the ship's draft, and ask it at every step of a ship's route about the depth under her keel, the aids to navigation and hazards nearby, and the restricted areas she is in | `NauticalChartsFeatureLayer` |
| Styling | [Render Points, Lines and Polygons](Samples/Styling/RenderPointsLinesAndPolygons.xaml.cs) | Parks, streets and hotels styled and labeled from the style document beside the map, editable while it runs, and exported from the same document to a vector PDF | `GpuBasemap` |
|  | [Render Based on Rules](Samples/Styling/RenderBasedOnRules.xaml.cs) | One world map styled five ways - by value, by range, by filter, by condition and by zoom level - each document editable while the map runs | `SetStyleAsync` |
|  | [Hatch Styles](Samples/Styling/HatchStyles.xaml.cs) | Parks filled with any classic GeoHatchStyle pattern - the picked brush is registered through MapStyle.Images under the name the document's fill-pattern uses; hover a row to preview it | `MapStyle.Images` |
|  | [Advanced Labels](Samples/Styling/AdvancedLabels.xaml.cs) | Seven label lessons on crafted data: text bends along its line, anchors from its own column, yields to priority, wraps and recases, keeps its icon when crowded, writes CJK vertically, and joins several columns into one label - each document editable while it runs | `SetStyleAsync` |
|  | [Local Fonts](Samples/Styling/LocalFonts.xaml.cs) | Labels in six scripts drawn offline from glyph files the style points at, from font files in a folder, or from the installed fonts and the built-in Noto Sans - each source drawing what the one before it lacks | `GpuBasemap.LocalFontsDirectory` |
|  | [Render Based on Code](Samples/Styling/RenderBasedOnCode.xaml.cs) | Day and night sweep the world's capitals as the clock switches code-built layers on and off, a C# paint lambda shades the US states by population density, or dots generated as data show owners and renters in each state - and every basemap layer has its own switch | `StyleLayer.CreateFill` |
|  | [Insert a Layer Under the Labels](Samples/Styling/InsertALayerUnderTheLabels.xaml.cs) | Aerial imagery under vector streets and labels, with a translucent wash inserted above the roads and below the labels - a slot no overlay can reach, because an overlay is always above everything | `GpuBasemap` |
|  | [Heatmap](Samples/Styling/Heatmap.xaml.cs) | Render point observations as a heatmap, with radius, intensity, opacity and color ramp on live controls | `SetHeatmapPaint` |
|  | [Isolines](Samples/Styling/Isolines.xaml.cs) | Contour lines interpolated from mosquito counts at scattered points, labeled, with filled bands, levels, line width and interpolation on live controls | `AddIsolines` |
| Dynamic Data | [Dynamic Rendering](Samples/DynamicData/DynamicRendering.xaml.cs) | State populations from 1950 to 2020 as circles that grow and change color as you drag or play the year slider | `DynamicSource.SetPoint` |
|  | [Live Flights](Samples/DynamicData/LiveFlights.xaml.cs) | Every aircraft OpenSky reports airborne, flying across the map at a speed you set; hover one for its callsign, altitude and trail | `DynamicSource` |
|  | [GPS Navigation](Samples/DynamicData/GpsNavigation.xaml.cs) | A car drives a recorded GPS route to the Empire State Building, the camera following and turning with it, or holding still over the whole route | `DynamicSource.SetLine` |
|  | [Weather Radar](Samples/DynamicData/WeatherRadar.xaml.cs) | The latest US radar composite over the basemap, looping through the last half hour | `GeoImageRasterTileSource` |
|  | [Weather Grids](Samples/DynamicData/WeatherGrids.xaml.cs) | Two NDFD forecasts over the US: sky cover played hour by hour - drag through the hours or switch color ramps - and surface wind as streaming particles or arrows | `InMemoryGridSource` |
| 3D & Camera | [Buildings in 3D](Samples/3DAndCamera/BuildingsIn3D.xaml.cs) | Manhattan's buildings standing up from the basemap style on a map that opens tilted over Fifth Avenue and Central Park; switch between the light and the dark theme | `TiltAngle` |
|  | [Terrain and Hillshade](Samples/3DAndCamera/TerrainAndHillshade.xaml.cs) | Aerial imagery draped over Mount Rainier's terrain, or a vector map of the same ground shaded by a hillshade layer; click two points for an elevation profile along the ground | `MapStyle.SetTerrain` |
|  | [Lane-Level Navigation](Samples/3DAndCamera/LaneLevelNavigation.xaml.cs) | An in-car view driving 3.7 km through the Wolfsburg OpenDRIVE HD map: every surveyed lane and its paint, a follow camera, the basemap's buildings, and a card with the current lane and the distance to the next lane change | `FeatureSourceVectorTileSource` |
| Map Navigation | [Map Navigation](Samples/MapNavigation/MapNavigation.xaml.cs) | Pan, zoom, rotate and tilt around the Empire State Building with the mouse, touch or code - zoom in and out, to a typed scale, to a layer's extent or to a point, rotate with a slider, make the wheel stop at printed-map scales, choose what a resize keeps - and watch the map's events arrive in a log | `ZoomToAsync` |
|  | [Restrict Map Extent](Samples/MapNavigation/RestrictMapExtent.xaml.cs) | Pan, zoom and tilt inside a red box over downtown Dallas: RestrictExtent keeps the view inside it, MaximumScale and MinimumScale hold the zoom between 1:2,000 and 1:50,000, and each can be switched off | `RestrictExtent` |
|  | [Overview Map](Samples/MapNavigation/OverviewMap.xaml.cs) | A small overview map whose red frame follows and turns with the main map's view; click the overview to recenter the main map there | `CurrentExtentChanged` |
| Markers & Popups | [Markers](Samples/MarkersAndPopups/Markers.xaml.cs) | Click the map to add a marker, drag one to move it, click one to remove it, beside a marker whose content is an animated WPF control - and tilt the map, the markers keep their ground position | `SimpleMarkerOverlay` |
|  | [Popups](Samples/MarkersAndPopups/Popups.xaml.cs) | Hotel names in popups you can turn off, and a popup that opens where you click the map with that point's latitude and longitude | `PopupOverlay` |
|  | [Cluster Markers](Samples/MarkersAndPopups/ClusterMarkers.xaml.cs) | Points clustered into markers recomputed for the view: zoom and the clusters split, click one to zoom into it | `SimpleMarkerOverlay` |
| Map Tools & Adornments | [Map Tool Controls](Samples/MapToolsAndAdornments/MapToolControls.xaml.cs) | Turn the map's built-in tools on and off - pan zoom bar, logo, mouse coordinates - format the coordinates, and read how MapTools differ from adornment layers and the measure overlay | `MapTools` |
|  | [Drag/Resize Adornments](Samples/MapToolsAndAdornments/DragResizeAdornments.xaml.cs) | Let the user drag and resize the scale line, scale bar, logo, legend and a compass showing true north and magnetic north | `AdornmentLayer` |
|  | [Scale Line and Scale Bar](Samples/MapToolsAndAdornments/ScaleLineAndScaleBar.xaml.cs) | A scale line and a scale bar given the map's projection so they report ground distance; switch both between metric, imperial and nautical units, and the scale line's text styles | `ScaleLineAdornmentLayer` |
|  | [Graticule Lines and Legend](Samples/MapToolsAndAdornments/GraticuleLinesAndLegend.xaml.cs) | US states shaded by population under a degree grid labeled at the map's edges, with a legend whose swatches are the styles the map draws with | `LegendAdornmentLayer` |
|  | [Measure Distance and Area](Samples/MapToolsAndAdornments/MeasureDistanceAndArea.xaml.cs) | Measure distance and area on the map with the overlay that annotates as you draw | `MeasureInteractiveOverlay` |
| Draw & Edit | [Edit Features](Samples/DrawAndEdit/EditFeatures.xaml.cs) | Draw points, lines and polygons, edit them with handles and vertices, delete them, measure them, and watch the TrackOverlay and EditOverlay events in a log | `EditOverlay` |
|  | [Edit with Snapping and Constraints](Samples/DrawAndEdit/EditWithSnappingAndConstraints.xaml.cs) | Snap a dragged vertex onto a nearby school, or keep vertices at least 300 m apart on the ground, keep a rectangle rectangular and type exact coordinates - each rule a vertex event that adjusts or cancels the edit | `VertexMovingEditInteractiveOverlayEventArgs` |
| Shapes & Spatial Queries | [Get Data from Features](Samples/ShapesAndSpatialQueries/GetDataFromFeatures.xaml.cs) | Click a Frisco park to read its column values in a popup, or list every park's columns and pick one | `ColumnValues` |
|  | [Find Features by Spatial Relation](Samples/ShapesAndSpatialQueries/FindFeaturesBySpatialRelation.xaml.cs) | Pick a relation and see which of Frisco's zoning parcels match the point, line or polygon you draw - and, for equal, which subdivision plats were recorded again with the same boundary | `QueryTools` |
|  | [Shape Operations](Samples/ShapesAndSpatialQueries/ShapeOperations.xaml.cs) | Transform a shape - union, buffer, simplify, rotate, scale, translate, convex hull, envelope, intersection or difference - or measure it - area, perimeter, center point in longitude and latitude, the shortest line to where you click, or a stretch of its boundary - each one a single call on the shape | `BaseShape` |
|  | [Validate Topology](Samples/ShapesAndSpatialQueries/ValidateTopology.xaml.cs) | Every rule TopologyValidator checks - what points may touch, what lines may cross, what polygons may leave between them - on shapes small enough to see the answer | `TopologyValidator` |
| Projections | [Project Features](Samples/Projections/ProjectFeatures.xaml.cs) | Frisco's subdivisions projected by their source as it reads them, or longitude/latitude WKT you type converted to web mercator by ProjectionConverter or by the ThinkGeo Cloud | `ProjectionConverter` |
|  | [Reproject a Raster](Samples/Projections/ReprojectARaster.xaml.cs) | World.tif warped into EPSG:9311, or ThinkGeo Cloud or OpenStreetMap tiles warped into EPSG:4326 - the same GdalProjectionConverter on the layer either way | `GdalProjectionConverter` |
|  | [Globe and Projections](Samples/Projections/GlobeAndProjections.xaml.cs) | Satellite imagery or vector streets morphing between a globe, Web Mercator, Robinson, Mollweide and more projections - zoom and pan as usual | `DisplayProjection` |
|  | [Cross the Dateline](Samples/Projections/CrossTheDateline.xaml.cs) | A flight from Los Angeles to Shanghai over the antimeridian: route, corridor and aircraft stored with continuous longitudes, whole on the globe and whole on both sides of the seam in Web Mercator | `DisplayProjection.Globe` |
|  | [Measure in the Right Projection](Samples/Projections/MeasureInTheRightProjection.xaml.cs) | Drag Greenland toward the equator: the ground it covers never changes, the area Web Mercator gives it falls from several times too big to the truth | `ProjectionConverter` |
|  | [CPU vs GPU Projection](Samples/Projections/CpuVsGpuProjection.xaml.cs) | The same world shapefile projected by the CPU as it is read on the left and by the GPU as it is drawn on the right, with what each switch costs | `ProjectionConverter` |
| Cloud Services | [Geocoding](Samples/CloudServices/Geocoding.xaml.cs) | Type an address to see the matches listed and drawn on the map, or click the map to list the addresses and places around that point | `GeocodingCloudClient` |
|  | [Routing](Samples/CloudServices/Routing.xaml.cs) | Driving directions through five stops, in the order given or in the shortest order, or the areas you can reach in 15 to 60 minutes from a point you click | `RoutingCloudClient` |
|  | [Elevation](Samples/CloudServices/Elevation.xaml.cs) | Draw a point, a line or an area and see the elevation along it, with the average, highest and lowest | `ElevationCloudClient` |
|  | [Time Zone](Samples/CloudServices/Timezone.xaml.cs) | Click anywhere to see its time zone drawn on the map, with the local time and whether daylight saving time is on | `TimeZoneCloudClient` |
|  | [Color Utilities](Samples/CloudServices/ColorUtilities.xaml.cs) | Frisco's census blocks shaded by housing units in a family of colors - hue, triad, analogous and more - generated by the ThinkGeo Cloud | `ColorCloudClient` |
| Printing & Export | [Print the Map](Samples/PrintingAndExport/PrintTheMap.xaml.cs) | A page of map, legend, scale bar, title and table you can rearrange on screen, then save as a PDF; the map can come from feature layers or from a style document | `PrinterLayoutDocument` |
|  | [Export an Image](Samples/PrintingAndExport/ExportAnImage.xaml.cs) | Save the map as a PNG - a snapshot of what is on screen, or layers drawn off screen into an image - with a world file if you want it placed in a GIS | `GetSnapshot` |
| Extending the SDK | [Custom Feature Source](Samples/ExtendingTheSdk/CustomFeatureSources.xaml.cs) | Points read from a CSV file by a FeatureSource subclass, drawn by the style document like any built-in source | `GetAllFeaturesCore` |
|  | [Handle Tile Failures](Samples/ExtendingTheSdk/HandleTileFailures.xaml.cs) | An aerial layer whose key is wrong fails every tile; TileLoadFailed reports each failure, raster and vector tiles alike (e.Kind), and the handler chooses what is drawn in its place and whether it is asked for again | `TileLoadFailed` |
|  | [Custom Adornment Layer](Samples/ExtendingTheSdk/CustomAdornmentLayer.xaml.cs) | Range rings around the center of the view, drawn over the map by an AdornmentLayer subclass that paints straight onto the canvas | `AdornmentLayer` |

## How the source is laid out

| | |
|---|---|
| [`Samples`](Samples) | The samples. Each one is a XAML page and its code-behind, in a folder named after its group: *3D & Camera > Terrain and Hillshade* is `Samples/3DAndCamera/TerrainAndHillshade.xaml.cs`. |
| [`Shell`](Shell) | The menu, the search, the code pane and the start pages. The menu is the list in [`Shell/SampleCatalog.cs`](Shell/SampleCatalog.cs). |
| [`Data`](Data) | The sample data, copied to the output folder. |
| [`samples.json`](samples.json) | The menu as JSON, for the documentation and for AI assistants. It is written from the catalog by running the gallery with `--export-catalog <folder>`. |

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
