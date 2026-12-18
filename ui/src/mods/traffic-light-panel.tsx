import { useState } from "react";
import type { CSSProperties } from "react";
import { bindValue, trigger, useValue } from "cs2/api";
import { useLocalization } from "cs2/l10n";
import { Dropdown, DropdownItem, DropdownToggle, FloatingButton, Tooltip } from "cs2/ui";

interface Movement {
    approach: number;
    exit: number;
    turn: number;
    crosswalk: boolean;
    laneNumber: number;
}

interface AssignmentView extends Movement {
    index: number;
    movement: boolean;
    resolved: boolean;
    phase: number;
    propIndex: number;
    propVersion: number;
    hasPosition: boolean;
    x: number;
    y: number;
    z: number;
}

interface State {
    ready: boolean;
    canEdit: boolean;
    importFailed: boolean;
    canImport: boolean;
    revision: number;
    active: boolean;
    hasSelection: boolean;
    selected: number;
    movements: Movement[];
    assignments: AssignmentView[];
}

const stateBinding = bindValue<State | null>("TLA", "state", null);

const toolbarSlot: CSSProperties = {
    position: "relative",
    alignSelf: "flex-start",
    flexShrink: 0,
};

const panel: CSSProperties = {
    position: "absolute",
    top: "100%",
    marginTop: "6rem",
    left: 0,
    zIndex: 1,
    background: "rgba(20, 24, 30, 0.95)",
    color: "#f2f4f7",
    borderRadius: 8,
    padding: 12,
    width: 335,
    fontSize: 14,
    boxSizing: "border-box",
};

const button: CSSProperties = {
    background: "#3a6fd8",
    color: "#ffffff",
    border: "none",
    borderRadius: 4,
    padding: "6px 10px",
    marginRight: 6,
    marginTop: 6,
    cursor: "pointer",
};

const danger: CSSProperties = { ...button, background: "#a63732" };

export const TrafficLightPanel = () => {
    const state = useValue(stateBinding);
    const { translate } = useLocalization();
    const [open, setOpen] = useState(false);

    if (!state?.ready) return null;

    const t = (id: string) => translate(`TLA.${id}`) ?? id;
    const movementName = (movement: Movement) => t("MOVEMENT_NAME")
        .replace("{from}", t(`BEARING_${movement.approach}`))
        .replace("{to}", t(`BEARING_${movement.exit}`))
        .replace("{turn}", t(`TURN_${movement.turn}`));
    const close = () => {
        if (state.active) trigger("TLA", "toggleTool");
        setOpen(false);
    };
    const laneName = (movement: Movement) => {
        if (movement.crosswalk) {
            const name = t("CROSSWALK_NAME")
                .replace("{from}", t(`BEARING_${movement.approach}`))
                .replace("{to}", t(`BEARING_${movement.exit}`));
            return movement.laneNumber > 0
                ? t("CROSSWALK_NUMBER").replace("{crosswalk}", name).replace("{number}", String(movement.laneNumber))
                : name;
        }
        return movement.laneNumber > 0
            ? t("LANE_NAME").replace("{movement}", movementName(movement)).replace("{number}", String(movement.laneNumber))
            : movementName(movement);
    };
    const movementLabels = state.movements.map(laneName);

    return (
        <div style={toolbarSlot}>
            <Tooltip tooltip={t("TOOL_NAME")}>
                <FloatingButton
                    src="Media/Game/Icons/TrafficLights.svg"
                    tinted={false}
                    selected={open}
                    aria-label={t("TOOL_NAME")}
                    aria-expanded={open}
                    onSelect={open ? close : () => setOpen(true)}
                />
            </Tooltip>
            {open && (
                <div style={panel}>
                    <div style={{ display: "flex", alignItems: "center", justifyContent: "space-between" }}>
                        <strong>{t("TOOL_NAME")}</strong>
                        <button type="button" style={button} onClick={close}>{t("CLOSE")}</button>
                    </div>
                    {state.canEdit ? (
                        <button style={button} onClick={() => trigger("TLA", "toggleTool")}>
                            {t(state.active ? "EXIT" : "START")}
                        </button>
                    ) : <div role="status">{t("STORAGE_UNAVAILABLE")}</div>}

                    {state.active && (
                        <div style={{ marginTop: 8 }}>
                            <div>{t(!state.hasSelection ? "PICK_NODE" : !state.movements.length
                                ? "NO_MOVEMENTS" : state.selected < 0 ? "PICK_LANE" : "PICK_PROP")}</div>
                            {state.movements.length > 0 && (
                                <div style={{ marginTop: 6 }}>
                                    <div>{t("MOVEMENT")}</div>
                                    <Dropdown
                                        alignment="left"
                                        content={movementLabels.map((label, index) => (
                                            <DropdownItem
                                                key={index}
                                                value={index}
                                                selected={index === state.selected}
                                                onChange={value => trigger("TLA", "selectMovement", value)}
                                            >
                                                {label}
                                            </DropdownItem>
                                        ))}
                                    >
                                        <DropdownToggle aria-label={t("MOVEMENT")}>
                                            {movementLabels[state.selected] ?? t("MOVEMENT")}
                                        </DropdownToggle>
                                    </Dropdown>
                                </div>
                            )}
                            {state.hasSelection && (
                                <button style={button} onClick={() => trigger("TLA", "clearSelection")}>
                                    {t("CHANGE_NODE")}
                                </button>
                            )}
                        </div>
                    )}

                    {state.importFailed && <div role="alert" style={{ marginTop: 8 }}>{t("IMPORT_FAILED")}</div>}
                    {state.canImport && (
                        <div style={{ marginTop: 8 }}>
                            <div>{t("LEGACY_HINT")}</div>
                            <button style={button} onClick={() => trigger("TLA", "importLegacy")}>{t("IMPORT")}</button>
                        </div>
                    )}

                    {state.active && state.hasSelection && (
                        <div style={{ maxHeight: 220, overflowY: "auto", marginTop: 10, borderTop: "1px solid #3a414c", paddingTop: 8 }}>
                        {state.assignments.length === 0 && <div>{t("EMPTY")}</div>}
                        {state.assignments.map(assignment => (
                            <div key={assignment.index} style={{ display: "flex", alignItems: "center", justifyContent: "space-between" }}>
                                <div>
                                    <div>{assignment.movement ? laneName(assignment) : t("LEGACY_PHASE").replace("{number}", String(assignment.phase))}</div>
                                    {assignment.hasPosition && (
                                        <div>{`(${assignment.x.toFixed(1)}, ${assignment.y.toFixed(1)}, ${assignment.z.toFixed(1)})`}</div>
                                    )}
                                    {!assignment.resolved && <div>{t("UNRESOLVED")}</div>}
                                </div>
                                <div style={{ display: "flex", flexDirection: "column", flexShrink: 0 }}>
                                    {assignment.propIndex > 0 && (
                                        <button style={button} onClick={() => trigger("camera", "focusEntity", {
                                            index: assignment.propIndex,
                                            version: assignment.propVersion,
                                        })}>
                                            {t("LOCATE_PROP")}
                                        </button>
                                    )}
                                    <button style={danger} onClick={() => trigger("TLA", "remove", assignment.index, state.revision)}>
                                        {t("REMOVE")}
                                    </button>
                                </div>
                            </div>
                        ))}
                        </div>
                    )}
                </div>
            )}
        </div>
    );
};
