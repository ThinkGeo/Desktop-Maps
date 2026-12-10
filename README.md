# ThinkGeo Desktop Maps

Samples for ThinkGeo's map controls on the Windows desktop. `ThinkGeo.UI.Wpf` and
`ThinkGeo.UI.WinForms` put a ThinkGeo map in a WPF or WinForms app; the samples here show what
that map can do and how little code each thing takes.

<img src="samples/wpf/HowDoISample/Screenshots/Terrain-and-Hillshade.webp" width="720" alt="Terrain and Hillshade in the WPF How Do I gallery: satellite imagery draped over Mount Rainier, the camera turning">

## The map is drawn on the GPU, from ThinkGeo 15

A ThinkGeo 15 map is described by one style document, a `MapStyle`, and handed to the map view as
a `GpuBasemap`:

```csharp
var style = new MapStyle(ThinkGeoVectorStyles.Light,
    new ThinkGeoVectorTileSource("your ThinkGeo Cloud API key"));

mapView.MapUnit = GeographyUnit.Meter;
mapView.Basemap = new GpuBasemap(style);
await mapView.RefreshAsync();
```

A map drawn this way can be tilted and rotated, and it is what 3D terrain, the globe, heatmaps,
isolines and animated weather are built on - each of them is a sample in the WPF gallery below.
The classic overlays of ThinkGeo 14 - `LayerOverlay`, `FeatureLayer`, `ZoomLevelSet` and the
`Style` classes - are still there, so ThinkGeo 14 code keeps running, and they are how a map is
drawn on .NET Framework.

| | |
|---|---|
| Packages | `ThinkGeo.UI.Wpf` or `ThinkGeo.UI.WinForms`, on [nuget.org](https://www.nuget.org/packages/ThinkGeo.UI.Wpf). Everything in this repository is built against **15.2.0-beta008**. |
| Requires | Windows. The GPU map needs .NET 8 or later; the classic overlays also run on .NET Framework 4.6.2 or later. The galleries here target .NET 10, and the classic ones .NET Framework 4.8 as well. |

## What is here

| Folder | |
|---|---|
| [`quick-start-guide`](quick-start-guide) | The place to start: the finished projects of the [quick start guide](https://docs.thinkgeo.com/products/desktop-maps/quickstart/), a map and a shapefile in a window, for [WPF](quick-start-guide/QuickStartGuide_Wpf) and [WinForms](quick-start-guide/QuickStartGuide_WinForms). |
| [`samples/wpf/HowDoISample`](samples/wpf/HowDoISample) | The How Do I gallery for WPF: 61 samples, every one drawn on the GPU. Start here. |
| [`samples/wpf/HowDoISample.Classic`](samples/wpf/HowDoISample.Classic) | The How Do I gallery for the classic overlays, for .NET 10 and .NET Framework 4.8. |
| [`samples/winforms/HowDoISample`](samples/winforms) | The How Do I gallery for WinForms, on the classic overlays, for .NET 10 and .NET Framework 4.8. |
| [`samples/wpf/NauticalChartsViewer`](samples/wpf/NauticalChartsViewer) | A viewer for S-57 nautical charts drawn with their S-52 styling. |
| [`tools`](tools) | ThinkGeo.Serialization, which saves and restores a `MapView`'s classic overlays as JSON (not the ThinkGeo 15 `Basemap`), and the MbTiles Extractor (no longer maintained). |

## The How Do I Gallery for WPF

`samples/wpf/HowDoISample/HowDoI.v15.sln` is one WPF app with a menu of 61 samples, with each
sample's source beside its map.

| Buildings in 3D | Weather Radar, Grids and Alerts | Globe and Projections | Live Flights |
|---|---|---|---|
| <img src="samples/wpf/HowDoISample/Screenshots/Buildings-in-3D.webp" width="200" alt="Buildings in 3D"> | <img src="samples/wpf/HowDoISample/Screenshots/Weather-Radar-Grids-and-Alerts.webp" width="200" alt="Weather Radar, Grids and Alerts"> | <img src="samples/wpf/HowDoISample/Screenshots/Globe-and-Projections.webp" width="200" alt="Globe and Projections"> | <img src="samples/wpf/HowDoISample/Screenshots/Live-Flights.webp" width="200" alt="Live Flights"> |

More animations, and every sample with a link to its source, are in the gallery's
[README](samples/wpf/HowDoISample/README.md).

Open `HowDoI.v15.sln` in Visual Studio and press F5. It needs Windows and the .NET 10 SDK, builds
against the published NuGet packages and builds for x64. The samples carry a ThinkGeo Cloud key
for evaluation; sign up at [https://cloud.thinkgeo.com](https://cloud.thinkgeo.com) for a key of
your own.

## More

- Documentation: [https://docs.thinkgeo.com](https://docs.thinkgeo.com). The desktop
  [quick start](https://docs.thinkgeo.com/products/desktop-maps/quickstart/) there builds the
  projects in [`quick-start-guide`](quick-start-guide) step by step.
- Questions: [https://community.thinkgeo.com](https://community.thinkgeo.com/c/thinkgeo-ui-for-desktop)
- ThinkGeo 10 samples: the [`support/v10`](https://gitlab.com/thinkgeo/public/thinkgeo-desktop-maps/-/tree/support/v10) branch.
