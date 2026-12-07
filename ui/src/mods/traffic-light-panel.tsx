import type { CSSProperties } from "react";
import { bindValue, trigger, useValue } from "cs2/api";
import { useLocalization } from "cs2/l10n";

interface AssignmentView {
    index: number;
    phase: number;
    x: number;
    z: number;
}

interface TrafficLightState {
    active: boolean;
    hasSelection: boolean;
    phase: number;
    phaseCount: number;
    assignments: AssignmentView[];
}

const EMPTY_STATE: TrafficLightState = {
    active: false,
    hasSelection: false,
    phase: 0,
    phaseCount: 0,
    assignments: [],
};

// C# publishes the full state as JSON through the "TLA" / "state" binding.
const stateBinding = bindValue<string>("TLA", "state", "{}");

const panelStyle: CSSProperties = {
    background: "rgba(20, 24, 30, 0.9)",
    color: "#f2f4f7",
    borderRadius: 8,
    padding: 12,
    width: 300,
    fontSize: 14,
    boxSizing: "border-box",
};

const buttonStyle: CSSProperties = {
    background: "#3a6fd8",
    color: "#ffffff",
    border: "none",
    borderRadius: 4,
    padding: "6px 10px",
    marginRight: 6,
    marginTop: 6,
    cursor: "pointer",
};

const dangerStyle: CSSProperties = { ...buttonStyle, background: "#b8443a" };

const rowStyle: CSSProperties = {
    display: "flex",
    alignItems: "center",
    justifyContent: "space-between",
    marginTop: 4,
};

function parseState(raw: string): TrafficLightState {
    try {
        return { ...EMPTY_STATE, ...JSON.parse(raw) } as TrafficLightState;
    } catch {
        return EMPTY_STATE;
    }
}

export const TrafficLightPanel = () => {
    const raw = useValue(stateBinding);
    const state = parseState(raw);
    const { translate } = useLocalization();
    const t = (id: string) => translate(id) ?? id;

    let hint: string;
    if (!state.active) {
        hint = t("TLA.HINT_PICK_NODE");
    } else if (!state.hasSelection) {
        hint = t("TLA.HINT_PICK_NODE");
    } else {
        hint = t("TLA.ASSIGNED").replace("{0}", String(state.phase + 1));
    }

    return (
        <div style={panelStyle}>
            <div style={{ fontWeight: 600, fontSize: 16 }}>{t("TLA.TOOL_NAME")}</div>
            <div style={{ marginTop: 6, opacity: 0.85 }}>{hint}</div>

            <div style={rowStyle}>
                <span>{t("TLA.PHASE")}</span>
                <span>
                    {state.hasSelection ? `${state.phase + 1} / ${state.phaseCount}` : "-"}
                </span>
            </div>

            <div>
                <button style={buttonStyle} onClick={() => trigger("TLA", "activate")}>
                    {t("TLA.ASSIGN")}
                </button>
                <button
                    style={buttonStyle}
                    disabled={!state.hasSelection}
                    onClick={() => trigger("TLA", "cyclePhase")}
                >
                    {t("TLA.PHASE")} +1
                </button>
                <button
                    style={buttonStyle}
                    disabled={!state.hasSelection}
                    onClick={() => trigger("TLA", "clearSelection")}
                >
                    {t("TLA.CLEAR")}
                </button>
            </div>

            <div style={{ marginTop: 10, borderTop: "1px solid #3a414c", paddingTop: 8 }}>
                {state.assignments.length === 0 && <div style={{ opacity: 0.6 }}>-</div>}
                {state.assignments.map((a) => (
                    <div key={a.index} style={rowStyle}>
                        <span>
                            {`#${a.index + 1}  ${t("TLA.PHASE")} ${a.phase + 1}  (${a.x.toFixed(0)}, ${a.z.toFixed(0)})`}
                        </span>
                        <button
                            style={dangerStyle}
                            onClick={() => trigger("TLA", "remove", a.index)}
                        >
                            {t("TLA.CLEAR")}
                        </button>
                    </div>
                ))}
            </div>

            {state.assignments.length > 0 && (
                <div style={{ marginTop: 8 }}>
                    <button style={dangerStyle} onClick={() => trigger("TLA", "clearAll")}>
                        {t("TLA.CLEAR_ALL")}
                    </button>
                </div>
            )}
        </div>
    );
};
