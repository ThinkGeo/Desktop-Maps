# AGENTS.md (thinkgeo-desktop-maps)

Repository root: `.`

## 1) Path Convention

- Use repository-relative paths in this file and command examples.

## 2) Common Solutions

- `quick-start-guide/QuickStartGuide_WinForms/WinFormsSample.sln`
- `quick-start-guide/QuickStartGuide_Wpf/WpfSample.sln`
- `samples/winforms/HowDoISample/HowDoI.sln`
- `samples/wpf/HowDoISample/HowDoI.v15.sln`
- `samples/wpf/HowDoISample.Classic/HowDoI.sln`
- `samples/wpf/NauticalChartsViewer/NauticalChartsViewer.sln`
- `tools/ThinkGeo.Serialization/ThinkGeo.Serialization.sln`
- `tools/MbTilesExtractor/MbTilesExtractor.sln`

## 3) Main Areas

- Quick start samples: `quick-start-guide`
- Product samples: `samples`
- Tools: `tools`

## 4) Typical Validation

- Build the sample solution affected by your change.
- Run the sample and verify map load/pan/zoom/layer rendering.

## 5) Release Tags

- A release tag is the plain version number, without `v`: `15.1.0`, not `v15.1.0`. It matches the ThinkGeo package version and the thinkgeosdk tags.
- It is an annotated tag (`Finish 15.1.0`) on master's `Finish 15.1.0` merge, as git-flow's release finish makes it.
- No tag has a `v`. The ThinkGeo 10 samples are kept at the `10.6.7` tag; the `support/v10` branch is deleted once master's README links to the tag.
