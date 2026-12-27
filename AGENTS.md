# ClimateDial Agent Notes

## Project Overview

- Cities: Skylines II code + UI mod for changing the loaded city's climate.
- C# project: `ClimateDial/ClimateDial.csproj`.
- UI project: `ClimateDial/UI`, bundled by MSBuild after deploy.
- Mod id / assembly target: `ChangeClimate`.

## Build And Test Commands

- Full mod build: `dotnet build .\ClimateDial.sln`
- UI-only build: run `npm run build` from `ClimateDial\UI`
- For UI iteration on Windows, run `npm.cmd run dev` in `ClimateDial\UI` to watch and rebuild the installed UI bundle and stylesheet.
- UI output deploys to `%USERPROFILE%\AppData\LocalLow\Colossal Order\Cities Skylines II\Mods\ChangeClimate`

## Release Packaging

- For v2.0, build Release with the game closed and compare the deployed UI bundle, CSS and prefixed cover image with the locally tested files. UI watch builds can leave obsolete images in the deploy folder.
- The v2.0 upload to Paradox Mods used the official `NewVersion` command with a clean staging folder under `ClimateDial/obj`. Include the managed DLL, three native companions, UI bundle, CSS, `images/ChangeClimate-Thumbnail.png`, the Webpack license notice and React's MIT license. Exclude PDBs. The publish XML supplies the screenshot and cover separately.

## Logging Conventions

- Route code through `Mod.LogEssential`, `Mod.LogDiagnostic`, or `Mod.LogException`; avoid direct `Mod.log.Info` outside the wrapper.
- Release builds should only emit essential load/UI binding, loaded/current climate, climate override, and failure logs. Debug builds emit available-climate enumeration through `[Conditional("DEBUG")]` `LogDiagnostic` calls.
- Keep all mod diagnostics at `Info` level. Use `[ERROR]` in the message/wrapper for failure severity instead of warning/error logger levels.

## UI Architecture Notes

- UI bindings use group `ChangeClimate`.
- Climate list data should be exposed as the typed `climates` binding from C# using `Colossal.UI.Binding` writers; avoid hand-written JSON strings in C# and `JSON.parse` in React.
- For `IJsonWritable` DTO maps, use `writer.MapBegin(propertyCount)` followed by `writer.Write("key")` / `writer.Write(value)` pairs. `writer.PropertyName(...)` is for `TypeBegin` / `TypeEnd` objects; mixing it with `MapBegin` can trigger Cohtml `Object size mismatch` and crash the game.
- Avoid importing `LocElementType` from `cs2/l10n` in runtime React code. The local declarations expose it, but the game runtime may not; use the concrete localization type string such as `Game.UI.Localization.LocalizedBounds` when passing values to `Localized`.
- Universal Mod Menu registration stays `moduleRegistry.append("UniversalModMenu", ClimateDialToolButton)`.
- The UMM button uses the same `Properties/Thumbnail.png` as the mod cover. Keep the outer `Tooltip` and the circular crop in `.menuIcon`. Webpack prefixes the asset with the mod ID in the shared UI image directory.
- Prefer official `cs2/ui` components for the panel shell, dropdowns, scrolling, and dragging.
- Climate and terrain use the same native section, label row, and full-width dropdown layout. The panel body owns the horizontal inset. Native `PanelSection` adds 6rem of padding and `PanelSectionRow` adds another 10rem horizontally in 1.7.0f1, so reset both within these sections. Keep the temperature and precipitation detail rows compact beneath the climate selector.

## Localization (1.7.0f1)

- Use `useLocalization()` from `cs2/l10n` in the mounted UI with English fallbacks so language changes refresh the panel and both UMM tooltip labels. Only `ChangeClimate.TITLE` is mod-owned. `ModLocalization` registers the 12 official locales with `MemorySource` and removes those same instances on disposal.
- Reuse `GameListScreen.CLIMATE_LABEL`, `GameListScreen.BIOME_LABEL`, and `Editor.CLIMATE_CURVE_FIELD[Temperature]` / `[Precipitation]`. Keep all climate and terrain prefab names verbatim. Only generic terrain sources carry a `sourceKey` (`ToolOptions.TOOLTIP_TITLE[AssetPack.BaseGame]` or `GameListScreen.MAP_LABEL`). Keep real source names and IDs literal and count the optional field in `MapBegin`.
- When updating game versions, compare the title locales and six keys against every `.loc` in `Content/Game/Locale.cok`. Test changing language with the panel open and check that the selected presets stay unchanged. Registration and failures use `[Localization]` in `Logs/ClimateDial.Mod.log`.
- Checked 2026-12-06, Steam build 26983845, in `Cities2_Data/Content/Game/Locale.cok`, `Content/Game/UI/index.js`, `Managed/Colossal.Localization.dll`, and the official `ColossalOrder.ModTemplate.1.0.0.nupkg`. Wiki guide [Localize your mod, oldid 4770](https://cs2.paradoxwikis.com/index.php?title=Localize_your_mod&oldid=4770).

## Climate Selection (1.7.0f1)

- Climate and terrain share load-scoped preset IDs, source labels and availability checks. Keep the climate map at eight fields plus optional `sourceKey`. Bind selection and details to the current entity, never to its display name.
- Only explicit selections synchronize latitude, longitude and sun limits. Native `DropdownItem` sends a reselect through `onToggleSelected`; reject stale sunlight requests without switching climate. Loading, opening the panel and observing external changes must leave simulation state alone.
- Checked Steam build 26983845 in local `Game.dll` (`ClimateSystem`, `ClimatePanelSystem`, `PlanetarySystem`, `PrefabSystem`) and `Content/Game/UI/index.js`. Native saves restore climate references and may fall back to the new-map default if unresolved. Compare `[Climate]` load, selection and external change records in `Logs/ClimateDial.Mod.log`. Test duplicate names, reselection, city changes and save/reload on a copy with daylight visuals enabled.

## Terrain Presets (1.7.0f1)

- Label the two selectors `Climate` and `Biome` in English and display each terrain prefab's registered name verbatim. For duplicate names, show the source separately in the list. Temperature and precipitation use the game's existing unit formatters.
- `SkyshiftSystem.Terrain.cs` enumerates registered `PrefabData` on panel open and after changes, filters by non-null `TerrainRenderSettingsPrefab` and content availability, and uses load-scoped entity IDs for UI selection. The stock prefab does not add the ECS marker `TerrainRenderSettingsData`. A successful generic `TryGetPrefab<T>` can still yield a null cast.
- Use the native editor's `TerrainMaterialSystem.currentTerrainRenderSettings` setter. It applies terrain materials and rock colors, updates the spawn filter on the game's next terrain update, and is serialized by the game. The terrain control uses `PanelSection` / `PanelSectionRow` below the climate controls. Mount it only while the panel is open so its binding subscription controls enumeration.
- Map Texture Replacer v4.0 (2026-12-03) reads biome prefabs as texture sources and reapplies its active overrides after the game applies terrain settings. A ClimateDial preset change can therefore update the city's native preset and spawn filter while overridden surfaces retain the other mod's textures. Source review: [prefab texture selection](https://github.com/Cgameworld/MapTextureReplacer/blob/d2299cf9571697574486582327b070d27d75ceae/Systems/MapTextureReplacerSystem.cs#L479-L489), [game hook](https://github.com/Cgameworld/MapTextureReplacer/blob/d2299cf9571697574486582327b070d27d75ceae/Patches/TerrainMaterialSystemPatches.cs#L8-L18), [override application](https://github.com/Cgameworld/MapTextureReplacer/blob/d2299cf9571697574486582327b070d27d75ceae/Systems/MapTextureReplacerSystem.Adjustments.cs#L129-L138).
- Reference inspected on 2026-12-02, Steam build 26983845: `Cities2_Data/Managed/Game.dll` (`EnvironmentPanelSystem`, `TerrainMaterialSystem`, `SpawnableFilterSystem`, `PrefabSystem`). Official biome description, 2026-10-29: https://www.paradoxinteractive.com/games/cities-skylines-ii/news/shaping-the-environment
- The 1.7.0f1 toolchain uses the existing shared MSBuild imports and net48 publish profiles. UI declarations come from the installed game's `Cities2_Data/Content/Game/.ModdingToolchain/npx-create-csii-ui-mod/template/types`. Keep the local `DropdownItemData<T>` name and its use in `DropdownItemProps<T>` when syncing `ui.d.ts`: the generated `DropdownItem<T>` interface shadows the JSX component export (TS2693). Runtime exports were checked in this build's `Content/Game/UI/index.js`.
- Check UI types with `.\node_modules\.bin\tsc.cmd --noEmit` in `ClimateDial/UI`, then build the solution and verify the DLL, UI bundle, CSS and icon in the deploy folder. Manually test a preset switch on an existing city, independent climate changes, save/reload, and a second city. For custom presets, check source labels and select two identically named presets independently. Detailed preset IDs and availability go to `Logs/ClimateDial.Mod.log` in Debug.

## Reference Sources

- Paradox Wiki UI Modding, oldid 6262, verified for game version 1.5.7 f1: https://cs2.paradoxwikis.com/index.php?title=UI_Modding&oldid=6262
- Local official UI implementation inspected from installed game on 2026-06-03, Steam build id 23468665: `Cities2_Data/Content/Game/UI/index.js`
- Local binding API inspected from installed game on 2026-06-03: `Cities2_Data/Managed/Colossal.UI.Binding.dll`
