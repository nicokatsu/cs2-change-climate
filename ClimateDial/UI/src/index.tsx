import { ModRegistrar } from "cs2/modding";
import { ClimateDialPanel, ClimateDialToolButton } from "./ui/climate-dial";

const register: ModRegistrar = (moduleRegistry) => {
  console.log("[ChangeClimate] Registering UI module.");
  moduleRegistry.append("UniversalModMenu", ClimateDialToolButton);
  moduleRegistry.append("Game", ClimateDialPanel);
};

export default register;
