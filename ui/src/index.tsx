import { ModRegistrar } from "cs2/modding";
import { TrafficLightPanel } from "mods/traffic-light-panel";

const register: ModRegistrar = (moduleRegistry) => {
    moduleRegistry.append("GameTopLeft", TrafficLightPanel);
};

export default register;
