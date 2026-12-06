import React from "react";
import { bindValue, trigger, useValue } from "cs2/api";
import { Localized, LocalizedPercentage, useLocalization, type Localization } from "cs2/l10n";
import { getModule } from "cs2/modding";
import {
  Button,
  Dropdown,
  DropdownItem,
  DropdownToggle,
  Panel,
  PanelSection,
  PanelSectionRow,
  Scrollable,
  Tooltip,
} from "cs2/ui";
import climateCover from "../../../Properties/Thumbnail.png";
import styles from "./climate-dial.module.scss";

type ClimateOption = {
  name: string;
  current: boolean;
  temperatureMin?: number;
  temperatureMax?: number;
  precipitation?: number;
};

type TerrainPreset = {
  id: string;
  name: string;
  source: string;
  sourceKey?: string;
  current: boolean;
  available: boolean;
};

const group = "ChangeClimate";
const terrainBinding = bindValue<TerrainPreset[]>(group, "terrainPresets", []);
const climatesBinding = bindValue<ClimateOption[]>(group, "climates", []);
const currentClimateBinding = bindValue<string>(group, "currentClimate", "");
const dropdownTheme = getModule("game-ui/game/themes/game-dropdown.module.scss", "classes");
const floatingButtonTheme = getModule("game-ui/common/input/button/floating-icon-button.module.scss", "classes");

function panelTitle({ translate }: Localization) {
  return translate("ChangeClimate.TITLE") ?? "Change Climate";
}

let panelOpen = false;
const panelListeners = new Set<() => void>();

function setPanelOpen(open: boolean) {
  panelOpen = open;
  panelListeners.forEach((listener) => listener());
}

function usePanelOpen() {
  const [open, setOpen] = React.useState(panelOpen);

  React.useEffect(() => {
    const update = () => setOpen(panelOpen);
    panelListeners.add(update);

    return () => {
      panelListeners.delete(update);
    };
  }, []);

  return open;
}

function stringValue(value: unknown): string {
  return typeof value === "string" ? value : "";
}

function ClimateTemperature({ climate }: { climate: ClimateOption | undefined }) {
  if (typeof climate?.temperatureMin !== "number" || typeof climate?.temperatureMax !== "number") {
    return <>-</>;
  }

  return (
    <Localized
      value={{
        __Type: "Game.UI.Localization.LocalizedBounds",
        min: climate.temperatureMin,
        max: climate.temperatureMax,
        unit: "temperature",
      } as React.ComponentProps<typeof Localized>["value"]}
    />
  );
}

function ClimatePrecipitation({ climate }: { climate: ClimateOption | undefined }) {
  if (typeof climate?.precipitation !== "number") {
    return <>-</>;
  }

  return <LocalizedPercentage value={climate.precipitation} max={1} />;
}

type PresetItem = { id: string; label: string; source?: string; disabled?: boolean };

function PresetSection({ title, children }: React.PropsWithChildren<{ title: string }>) {
  return (
    <PanelSection className={styles.presetSection} disableFocus>
      <div className={styles.sectionContent}>
        <PanelSectionRow className={styles.sectionLabel} left={title} disableFocus />
        {children}
      </div>
    </PanelSection>
  );
}

function PresetDropdown({ items, selected, caption, onSelect, disabled }: {
  items: PresetItem[];
  selected?: string;
  caption: string;
  onSelect: (id: string) => void;
  disabled?: boolean;
}) {
  return (
    <Dropdown alignment="right" theme={dropdownTheme} content={
      <Scrollable vertical className={styles.dropdownList}>
        {items.length === 0 && <div className={styles.dropdownEmpty}>{caption}</div>}
        {items.map(item => (
          <DropdownItem key={item.id} value={item.id} selected={item.id === selected}
            theme={dropdownTheme} closeOnSelect disabled={item.disabled} onChange={onSelect}>
            <span className={styles.climateName}>{item.label}</span>
            {item.source && <small className={styles.presetSource}>{item.source}</small>}
          </DropdownItem>
        ))}
      </Scrollable>
    }>
      <DropdownToggle className={styles.presetToggle} disabled={disabled}>
        <div className={styles.toggleLine}><span className={styles.climateName}>{caption}</span></div>
      </DropdownToggle>
    </Dropdown>
  );
}

function TerrainPresetSection() {
  const { translate } = useLocalization();
  const presets = useValue(terrainBinding);
  const sourceLabel = (preset: TerrainPreset) =>
    preset.sourceKey ? translate(preset.sourceKey) ?? preset.source : preset.source;

  const items = presets.map(preset => {
    const others = presets.filter(other => other.id !== preset.id && other.name === preset.name);
    let source: string | undefined;
    if (others.length) {
      const label = sourceLabel(preset);
      source = others.some(other => sourceLabel(other) === label)
        ? `${label} · ${preset.id}` : label;
    }
    return { id: preset.id, label: preset.name, source, disabled: !preset.available };
  }).sort((a, b) => a.label.localeCompare(b.label));
  const current = presets.find(preset => preset.current);

  return (
    <PresetSection title={translate("GameListScreen.BIOME_LABEL") ?? "Biome"}>
      <PresetDropdown items={items} selected={current?.id} caption={current?.name ?? "—"}
        disabled={!items.some(item => !item.disabled)} onSelect={id => trigger(group, "applyTerrainPreset", id)} />
    </PresetSection>
  );
}

export const ClimateDialToolButton = () => {
  const enabled = usePanelOpen();
  const title = panelTitle(useLocalization());

  return (
    <Tooltip tooltip={title} delayTime={0}>
      <Button
        variant="floating"
        theme={floatingButtonTheme}
        selected={enabled}
        tooltipLabel={title}
        onSelect={() => setPanelOpen(!enabled)}
      >
        <div
          className={`${floatingButtonTheme.icon} ${styles.menuIcon}`}
          style={{ backgroundImage: `url("${climateCover}")` }}
        />
      </Button>
    </Tooltip>
  );
};

export const ClimateDialPanel = () => {
  const enabled = usePanelOpen();
  const loc = useLocalization();
  const climates = useValue(climatesBinding);
  const currentClimate = stringValue(useValue(currentClimateBinding));
  const wasEnabled = React.useRef(false);

  const currentOption = climates.find((climate) => climate.name === currentClimate);

  React.useEffect(() => {
    if (enabled && !wasEnabled.current && currentClimate !== "") {
      trigger(group, "selectClimate", currentClimate);
    }

    wasEnabled.current = enabled;
  }, [enabled, currentClimate]);

  if (!enabled) {
    return null;
  }

  return (
    <Panel
      draggable
      initialPosition={{ x: 0.75, y: 0.72 }}
      className={styles.panel}
      contentClassName={styles.body}
      header={<div className={styles.title}>{panelTitle(loc)}</div>}
      onClose={() => setPanelOpen(false)}
    >
      <PresetSection title={loc.translate("GameListScreen.CLIMATE_LABEL") ?? "Climate"}>
        <PresetDropdown items={climates.map(climate => ({ id: climate.name, label: climate.name }))}
          selected={currentClimate} caption={currentClimate || "—"}
          onSelect={id => trigger(group, "selectAndApplyClimate", id)} />
        <div className={styles.details}>
          <div className={styles.detailRow}>
            <span>{loc.translate("Editor.CLIMATE_CURVE_FIELD[Temperature]") ?? "Temperature"}</span>
            <span className={styles.detailValue}><ClimateTemperature climate={currentOption} /></span>
          </div>
          <div className={styles.detailRow}>
            <span>{loc.translate("Editor.CLIMATE_CURVE_FIELD[Precipitation]") ?? "Precipitation"}</span>
            <span className={styles.detailValue}><ClimatePrecipitation climate={currentOption} /></span>
          </div>
        </div>
      </PresetSection>
      <TerrainPresetSection />
    </Panel>
  );
};
