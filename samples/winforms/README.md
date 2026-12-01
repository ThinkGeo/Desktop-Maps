# WinForms Samples

These are the samples for ThinkGeo Desktop Maps for WinForms.

## HowDoI Sample

`HowDoISample` is a gallery of over 100 small samples for the ThinkGeo WinForms `MapView`, grouped into menus such as Map Navigation, Map Online Data, Map Offline Data, Vector Data Styling and Vector Data Spatial Query. Pick a sample from the menu to run it; the source code of the sample can be shown beside the map.

The gallery uses the classic ThinkGeo API: layers, overlays and styles from `ThinkGeo.Core`, shown in the `ThinkGeo.UI.WinForms` map control. All ThinkGeo components come from NuGet packages.

- Targets `net10.0-windows` and `net48`.
- Builds for x64, because `ThinkGeo.FileGeoDatabase` uses a native library that is 64-bit only.
- Sample data lives in the `Data` folder and is copied to the output folder. Samples that show ThinkGeo Cloud maps or other online services need an internet connection.

## Build and run

You need Windows and the .NET 10 SDK (or Visual Studio 2026).

In Visual Studio, open `HowDoISample/HowDoI.sln`, pick the `net10.0-windows` or `net48` target framework, and press F5.

From the command line, in this folder:

```
dotnet build HowDoISample/HowDoI.sln -c Release
dotnet run --project HowDoISample/HowDoI.csproj -c Release -f net10.0-windows
```

## More

- [ThinkGeo Desktop Maps documentation](https://docs.thinkgeo.com/products/desktop-maps/quickstart/)
