# ClimateDial Agent Notes

## Project Overview

- Cities: Skylines II code + UI mod for changing the loaded city's climate.
- C# project: `ClimateDial/ClimateDial.csproj`.
- UI project: `ClimateDial/UI`, bundled by MSBuild after deploy.
- Mod id / assembly target: `ChangeClimate`.

## Build And Test Commands

- Full mod build: `dotnet build .\ClimateDial.sln`
- UI-only build: run `npm run build` from `ClimateDial\UI`
- UI output deploys to `%USERPROFILE%\AppData\LocalLow\Colossal Order\Cities Skylines II\Mods\ChangeClimate`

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
- The UMM button keeps the custom `climate-icon.svg` logo and an explicit outer `Tooltip`; do not replace the logo with built-in media or remove tooltip behavior.
- Prefer official `cs2/ui` components for the panel shell, dropdowns, scrolling, and dragging.
- ClimateDial's compact detail block intentionally uses a lightweight custom row layout instead of `PanelSection` / `PanelSectionRow`; in this panel, `PanelSection` removes the original inset/border feel by making the detail/dropdown area read too edge-to-edge.

## Reference Sources

- Paradox Wiki UI Modding, oldid 6262, verified for game version 1.5.7 f1: https://cs2.paradoxwikis.com/index.php?title=UI_Modding&oldid=6262
- Local official UI implementation inspected from installed game on 2026-06-03, Steam build id 23468665: `Cities2_Data/Content/Game/UI/index.js`
- Local binding API inspected from installed game on 2026-06-03: `Cities2_Data/Managed/Colossal.UI.Binding.dll`
