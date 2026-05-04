import React from "react";
import { bindValue, trigger, useValue } from "cs2/api";
import { useLocalization } from "cs2/l10n";
import { getModule } from "cs2/modding";
import { Button, Dropdown, DropdownItem, DropdownToggle, Panel, Scrollable, Tooltip } from "cs2/ui";
import ClimateIcon from "./climate-icon.svg";
import styles from "./climate-dial.module.scss";

type ClimateOption = {
  name: string;
  current: boolean;
  temperatureMin?: number;
  temperatureMax?: number;
  precipitation?: number;
};

const group = "ChangeClimate";
const climatesJsonBinding = bindValue<string>(group, "climatesJson", "[]");
const currentClimateBinding = bindValue<string>(group, "currentClimate", "");
const selectedClimateBinding = bindValue<string>(group, "selectedClimate", "");
const dropdownTheme = getModule("game-ui/menu/themes/dropdown.module.scss", "classes");
const temperatureUnits = {
  celsius: 0,
  fahrenheit: 1,
  kelvin: 2,
};
const labels = {
  title: "Change Climate",
  currentClimate: "Current climate",
  temperature: "Temperature",
  precipitation: "Precipitation",
};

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

function parseClimates(value: string): ClimateOption[] {
  try {
    const parsed = JSON.parse(value);
    return Array.isArray(parsed)
      ? parsed.filter((item) => typeof item?.name === "string")
      : [];
  } catch {
    return [];
  }
}

function stringValue(value: unknown): string {
  return typeof value === "string" ? value : "";
}

function formatInteger(value: number) {
  return `${Math.round(value)}`;
}

function convertTemperature(value: number, temperatureUnit: number) {
  switch (temperatureUnit) {
    case temperatureUnits.fahrenheit:
      return value * 9 / 5 + 32;
    case temperatureUnits.kelvin:
      return value + 273.15;
    case temperatureUnits.celsius:
    default:
      return value;
  }
}

function temperatureSuffix(temperatureUnit: number) {
  switch (temperatureUnit) {
    case temperatureUnits.fahrenheit:
      return "\u00b0F";
    case temperatureUnits.kelvin:
      return "K";
    case temperatureUnits.celsius:
    default:
      return "\u00b0C";
  }
}

function formatTemperature(climate: ClimateOption | undefined, temperatureUnit: number) {
  if (typeof climate?.temperatureMin !== "number" || typeof climate?.temperatureMax !== "number") {
    return "-";
  }

  const min = convertTemperature(climate.temperatureMin, temperatureUnit);
  const max = convertTemperature(climate.temperatureMax, temperatureUnit);

  return `${formatInteger(min)}-${formatInteger(max)} ${temperatureSuffix(temperatureUnit)}`;
}

function formatPrecipitation(climate?: ClimateOption) {
  if (typeof climate?.precipitation !== "number") {
    return "-";
  }

  return `${formatInteger(climate.precipitation * 100)}%`;
}

function formatClimateStats(climate: ClimateOption | undefined, temperatureUnit: number) {
  return `T ${formatTemperature(climate, temperatureUnit)}  P ${formatPrecipitation(climate)}`;
}

function ClimateLine({
  climate,
  name,
  temperatureUnit,
  marker,
  justify = "start",
  showStats = true,
}: {
  climate: ClimateOption | undefined;
  name: string;
  temperatureUnit: number;
  marker?: string;
  justify?: "start" | "between";
  showStats?: boolean;
}) {
  return (
    <div className={`${styles.climateLine} ${justify === "between" ? styles.climateLineBetween : ""}`}>
      <span className={styles.climateName}>{marker ? `${name} (${marker})` : name}</span>
      {showStats ? <span className={styles.climateStats}>{formatClimateStats(climate, temperatureUnit)}</span> : null}
    </div>
  );
}

function ClimateMenuLine({
  climate,
  marker,
}: {
  climate: ClimateOption;
  marker?: string;
}) {
  return (
    <div className={styles.menuLine}>
      <span className={styles.climateName}>{marker ? `${climate.name} (${marker})` : climate.name}</span>
    </div>
  );
}

export const ClimateDialToolButton = () => {
  const enabled = usePanelOpen();

  return (
    <Tooltip tooltip={labels.title} delayTime={0}>
      <Button
        variant="floating"
        className={styles.toolButton}
        src={ClimateIcon}
        selected={enabled}
        tooltipLabel={labels.title}
        onSelect={() => setPanelOpen(!enabled)}
      />
    </Tooltip>
  );
};

export const ClimateDialPanel = () => {
  const loc = useLocalization();
  const { unitSettings } = loc;
  const enabled = usePanelOpen();
  const panelRef = React.useRef<HTMLDivElement>(null);
  const [position, setPosition] = React.useState<{ x: number; y: number } | null>(null);
  const climates = parseClimates(stringValue(useValue(climatesJsonBinding)));
  const currentClimate = stringValue(useValue(currentClimateBinding));
  const selectedClimate = stringValue(useValue(selectedClimateBinding)) || currentClimate;
  const wasEnabled = React.useRef(false);

  const selectedOption = climates.find((climate) => climate.name === selectedClimate);
  const currentOption = climates.find((climate) => climate.name === currentClimate);
  const climateOptions = climates.map((climate) => (
    <DropdownItem
      key={climate.name}
      value={climate.name}
      selected={climate.name === selectedClimate}
      theme={dropdownTheme}
      closeOnSelect={true}
      onChange={(value: string) => trigger(group, "selectAndApplyClimate", value)}
    >
      <ClimateMenuLine climate={climate} />
    </DropdownItem>
  ));
  const panelStyle = position
    ? {
        left: `${position.x}px`,
        top: `${position.y}px`,
        right: "auto",
        bottom: "auto",
      }
    : undefined;

  const onHeaderMouseDown = (event: React.MouseEvent) => {
    const rect = panelRef.current?.getBoundingClientRect();
    if (!rect) {
      return;
    }

    event.preventDefault();

    const offsetX = event.clientX - rect.left;
    const offsetY = event.clientY - rect.top;
    const move = (moveEvent: MouseEvent) => {
      const margin = 10;
      const maxX = window.innerWidth - rect.width - margin;
      const maxY = window.innerHeight - rect.height - margin;
      setPosition({
        x: Math.max(margin, Math.min(maxX, moveEvent.clientX - offsetX)),
        y: Math.max(margin, Math.min(maxY, moveEvent.clientY - offsetY)),
      });
    };
    const stop = () => {
      window.removeEventListener("mousemove", move);
      window.removeEventListener("mouseup", stop);
    };

    window.addEventListener("mousemove", move);
    window.addEventListener("mouseup", stop);
  };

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
    <div ref={panelRef} className={styles.panelAnchor} style={panelStyle}>
      <Panel
        className={styles.panel}
        contentClassName={styles.body}
        header={
          <div className={styles.title} onMouseDown={onHeaderMouseDown}>
            {labels.title}
          </div>
        }
        onClose={() => setPanelOpen(false)}
      >
        <div className={styles.details}>
          <div className={styles.detailRow}>
            <span className={styles.detailLabel}>{labels.currentClimate}</span>
            <span className={styles.detailValue}>{currentClimate}</span>
          </div>
          <div className={styles.detailRow}>
            <span className={styles.detailLabel}>{labels.temperature}</span>
            <span className={styles.detailValue}>
              {formatTemperature(currentOption, unitSettings.temperatureUnit)}
            </span>
          </div>
          <div className={styles.detailRow}>
            <span className={styles.detailLabel}>{labels.precipitation}</span>
            <span className={styles.detailValue}>{formatPrecipitation(currentOption)}</span>
          </div>
        </div>
        <Dropdown
          alignment="right"
          theme={dropdownTheme}
          content={
            <Scrollable vertical className={styles.dropdownList}>
              {climates.length === 0 ? <div className={styles.dropdownEmpty}>{labels.title}</div> : climateOptions}
            </Scrollable>
          }
        >
          <DropdownToggle>
            <div className={styles.toggleLine}>
              <ClimateLine
                climate={selectedOption}
                name={selectedClimate || labels.title}
                temperatureUnit={unitSettings.temperatureUnit}
                justify="between"
                showStats={false}
              />
            </div>
          </DropdownToggle>
        </Dropdown>
      </Panel>
    </div>
  );
};
