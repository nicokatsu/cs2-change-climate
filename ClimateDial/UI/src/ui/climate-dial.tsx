import React from "react";
import { bindValue, trigger, useValue } from "cs2/api";
import { Localized, LocalizedPercentage } from "cs2/l10n";
import { getModule } from "cs2/modding";
import {
  Button,
  Dropdown,
  DropdownItem,
  DropdownToggle,
  Panel,
  Scrollable,
  Tooltip,
} from "cs2/ui";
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
const climatesBinding = bindValue<ClimateOption[]>(group, "climates", []);
const currentClimateBinding = bindValue<string>(group, "currentClimate", "");
const selectedClimateBinding = bindValue<string>(group, "selectedClimate", "");
const dropdownTheme = getModule("game-ui/game/themes/game-dropdown.module.scss", "classes");
const floatingButtonTheme = getModule("game-ui/common/input/button/floating-icon-button.module.scss", "classes");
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

function ClimateName({ name }: { name: string }) {
  return <span className={styles.climateName}>{name}</span>;
}

export const ClimateDialToolButton = () => {
  const enabled = usePanelOpen();

  return (
    <Tooltip tooltip={labels.title} delayTime={0}>
      <Button
        variant="floating"
        theme={floatingButtonTheme}
        src={ClimateIcon}
        selected={enabled}
        tooltipLabel={labels.title}
        onSelect={() => setPanelOpen(!enabled)}
      />
    </Tooltip>
  );
};

export const ClimateDialPanel = () => {
  const enabled = usePanelOpen();
  const climates = useValue(climatesBinding);
  const currentClimate = stringValue(useValue(currentClimateBinding));
  const selectedClimate = stringValue(useValue(selectedClimateBinding)) || currentClimate;
  const wasEnabled = React.useRef(false);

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
      <ClimateName name={climate.name} />
    </DropdownItem>
  ));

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
      header={<div className={styles.title}>{labels.title}</div>}
      onClose={() => setPanelOpen(false)}
    >
      <div className={styles.details}>
        <div className={styles.detailRow}>
          <span className={styles.detailLabel}>{labels.currentClimate}</span>
          <span className={styles.detailValue}>{currentClimate || "-"}</span>
        </div>
        <div className={styles.detailRow}>
          <span className={styles.detailLabel}>{labels.temperature}</span>
          <span className={styles.detailValue}>
            <ClimateTemperature climate={currentOption} />
          </span>
        </div>
        <div className={styles.detailRow}>
          <span className={styles.detailLabel}>{labels.precipitation}</span>
          <span className={styles.detailValue}>
            <ClimatePrecipitation climate={currentOption} />
          </span>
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
            <ClimateName name={selectedClimate || labels.title} />
          </div>
        </DropdownToggle>
      </Dropdown>
    </Panel>
  );
};
