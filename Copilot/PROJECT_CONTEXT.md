# ProgressMap: Project Context

> Handoff document for continuing development in a new Copilot chat. Based on our discussion and the latest `ProvinceMapControl` source pasted into chat. Verify against the repository before changing code.

## Project goal

ProgressMap is a personal productivity visualization game built in **C# / WPF**. Real-life missions and chores earn points; the map visualizes discovery, progress toward controlling cities, and territorial expansion. Keep game mechanics simple and separate from the visual component. Future scope includes Europe and the Middle East, not just Poland. Expansion should favor neighboring/connected locations. Possible future features include cities needing assistance and delegated leaders, but neither is implemented.

## Working style

- Work **one small, focused set of changes per response**, ideally one file at a time.
- Give exact locations and code edits, then let the developer build/debug before proceeding.
- Propose concise, implementation-focused Git commit messages at completed milestones. Don't call a first implementation a refactor in its commit message.
- Prefer readable helper methods, simple extendable architecture, and no premature frameworks.
- User develops in Visual Studio and prefers inspecting the debugger rather than temporary MessageBoxes.

## Technology and organization

- Solution/project/root namespace: `ProgressMap`.
- WPF with **CommunityToolkit.Mvvm** already installed.
- MVVM: ViewModels hold application state; custom WPF controls render and handle low-level mouse interactions.
- GeoJSON loaded with `System.Text.Json`; files marked **Content** and **Copy if newer**.
- Suggested folders: `Models`, `ViewModels`, `Views`, `Controls`, `Services`, `Data`, `Rendering`, later `Navigation` and `Interaction`.
- The app uses `MainWindow.xaml` and `MainWindow.xaml.cs` as its initial composition root.

## Geographic datasets

- `Data/Poland_Cities.json`: curated **49 playable settlements** across 16 Polish voivodeships, approximately 2–4 per province. The virtual settlement **Trójmiasto** combines Gdańsk, Gdynia, and Sopot. Neighborhoods/districts (e.g. Świerczewo) excluded. Each city has ID, name, province ID, longitude, latitude, population. Source population reference years may vary.
- `Data/Poland_Provinces.json`: **16 provincial geometries**, with `shapeISO`, `shapeName`, Polygon/MultiPolygon coordinates.
- The original files discussed were `cities-&-towns-poland.json` and `geoBoundaries-POL-ADM1_simplified.json`; filtered city output was called `poland_cities_filtered.geojson`. Local file names above are those the developer actually uses.
- Geographic data and progress data must remain separate. Avoid hardcoded Poland-only viewport limits.

## Models and loaders

- `Models/City.cs`: `Id`, `Name`, `ProvinceId`, `Latitude`, `Longitude`, `Population`.
- `Models/Province.cs`: `Id`, `Name`, `List<GeoPolygon> Polygons`; `GeoPolygon` has `List<List<GeoPoint>> Rings`; `GeoPoint` has `Longitude` and `Latitude`. First ring is outer boundary, subsequent rings are holes; multiple polygons support disconnected areas.
- `Models/CityProgress.cs`: `CityId`, `CurrentPoints`, `RequiredPoints`, computed `Percentage` clamped 0–100 (returns 0 when required points <= 0). Currently ordinary mutable properties, not observable.
- `Services/CityLoader.cs`: `CityLoader.Load(path)` reads GeoJSON features, property names `id`, `name`, `provinceId`, `population`, and point coordinates `[longitude, latitude]`.
- `Services/ProvinceLoader.cs`: `ProvinceLoader.Load(path)` reads 16 features, preserving Polygon/MultiPolygon ring hierarchy.
- `Services/MapProjection.cs`: `MapProjection.Project(GeoPoint)` returns WPF `Point(longitude, -latitude)` (simple projection, not accurate geodesy).

## MVVM wiring

`MainWindow.xaml.cs` loads datasets and assigns:

```csharp
var polishCities = CityLoader.Load("Data/Poland_Cities.json");
var provinces = ProvinceLoader.Load("Data/Poland_Provinces.json");
DataContext = new MapViewModel(polishCities, provinces);
```

`MapViewModel : ObservableObject` exposes `IReadOnlyList<City> Cities`, `IReadOnlyList<Province> Provinces`, `[ObservableProperty] City? selectedCity`, and a dictionary of city progress (`CityProgress`, keyed by ID). For prototype tests, every city was assigned `36 / 345 PP`. `SelectedProvinceName` resolves province name from selected city's `ProvinceId`, and `SelectedCityProgress` resolves the selected city's progress. Generated `OnSelectedCityChanged` partial method notifies dependent properties.

`MainWindow.xaml` contains a custom `<controls:ProvinceMapControl>` bound to `Provinces`, `Cities`, `CityProgress`, and two-way `SelectedCity`. A contextual selected-city details panel shows city, province, population, points, and a progress bar; it is collapsed when `SelectedCity` is null. A large normal window size (suggested 1600×900), not maximized/fullscreen, was preferred.

## Map implementation: last known state

`Controls/ProvinceMapControl.cs` inherits `FrameworkElement` and exposes WPF dependency properties `Provinces`, `Cities`, `CityProgress`, `SelectedCity`. `AffectsRender` is used; selected city binds two-way. It draws a transparent hit-test surface in `OnRender`.

Rendering pipeline:
1. Calculate bounds of loaded province points.
2. Compute fit scale and centered offset; apply zoom and pan.
3. Apply drawing transforms; render province geometry, city markers, city labels/progress; pop transforms.
4. Province geometry uses `StreamGeometry` and `FillRule.EvenOdd` for holes.
5. City markers have fixed screen-space radius (`CityMarkerRadius / scale`), with gold normal, white hovered, green selected.
6. Labels use `FormattedText` and inverse scale to maintain font size. Progress text (`36 / 345 PP (10.4%)`) and rounded amber/green bars are shown at zoom >= 1.5; selected city's progress was intended to remain visible at any zoom.
7. City label collision avoidance reserves rectangles in screen coordinates, processes selected city first, hides overlapping lower-priority labels. **Known inconsistency:** the collision reservation condition includes selected-city progress at low zoom, but the actual draw condition in the latest pasted source uses only `ShowCityProgress`.

Navigation and interaction:
- Mouse-wheel zoom toward cursor, clamped 0.5–5.0, factor 1.15.
- Edge scrolling when cursor is within 30 px of map viewport edge; last pasted speed `1500` px/s; movement constrained to geographic bounds with **100 px external margin**.
- Hold left mouse on empty space to drag, with inverted movement and `DragSpeedMultiplier = 2.0`; last pasted `DragHoldDuration = TimeSpan.FromSeconds(0.05)` (this supersedes the earlier 0.25 s mentioned by the user). Dragging does not start on a city; edge scrolling is paused during pending/active drag.
- Left-click city marker/label/progress selects it via `SetCurrentValue(SelectedCityProperty, city)`; clicking empty space clears selection. Hover highlights city. Marker hit testing takes priority over label hit testing; nearest marker/label wins when areas overlap.
- **Known issue:** hit testing still considers labels hidden by collision avoidance. Fix by sharing label layout/visibility results between drawing and hit testing.
- WPF control has scroll and drag `DispatcherTimer`s. A future improvement is actual elapsed-time measurement and timer lifecycle/focus cleanup.

## Refactoring status

The control became too large. Agreed incremental target structure:

```text
Controls/ProvinceMapControl.cs     # coordinator, dependency properties, WPF events
Rendering/ProvinceRenderer.cs      # province geometry and drawing
Rendering/CityRenderer.cs          # city markers, names, progress
Rendering/CityLabelLayout.cs       # shared label bounds, overlap/visibility
Navigation/MapViewport.cs          # zoom, pan, transforms, bounds
Interaction/CityHitTester.cs       # city selection/hover hit tests
```

**Most recent completed step:** Extracted `Rendering/ProvinceRenderer.cs` and replaced `DrawProvinces` call with `ProvinceRenderer.Draw(drawingContext, Provinces ?? Array.Empty<Province>(), BorderThickness)`; removed `DrawProvinces`, `CreateProvinceGeometry`, `DrawRing` from `ProvinceMapControl`. Developer said **Done**. This extraction was intended to preserve behavior.

**Next proposed step:** Extract `MapViewport` in a small, independently testable change, but do not bundle it with other refactors. Alternatively, first address the collision-hidden label hit-testing bug if prioritized.

## Decisions and deferred work

- No general GIS map library initially: custom WPF vector renderer with `StreamGeometry` and `DrawingContext`.
- Province fog/discovery/control states, province selection, connectivity-based unlocks, and gameplay integration are future work.
- Progress should eventually update observably rather than using static prototype dictionary values.
- For expansion beyond Poland, separate viewport world bounds from discovered/rendered geometry as needed.
- Keep marker/label click behavior consistent; labels should not block neighboring city markers.
- Rendering performance optimization (cached province geometry) is deferred.

## Suggested prompt for a new chat

> I'm continuing my C# WPF project `ProgressMap`. Read the attached `PROJECT_CONTEXT.md` first. We use CommunityToolkit.Mvvm and custom GeoJSON rendering. Please work in **one small set of changes at a time**, give exact code edits and wait for my test result. We just extracted `ProvinceRenderer`; next, help me gradually extract `MapViewport` from `ProvinceMapControl`, preserving behavior. Ask for the latest source file only if essential.

## Handoff caution

This document summarizes discussion and code pasted into chat; it is not an automated inspection of the latest local repository. Some intermediate instructions were repeated or revised. The repository is authoritative for exact method signatures and current behavior.
