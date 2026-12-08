import { useState } from "react";
import type { CSSProperties } from "react";
import { bindValue, trigger, useValue } from "cs2/api";
import { useLocalization } from "cs2/l10n";
import { Dropdown, DropdownItem, DropdownToggle, FloatingButton, Tooltip } from "cs2/ui";

interface Movement {
    approach: number;
    exit: number;
    turn: number;
    laneNumber: number;
}

interface AssignmentView extends Movement {
    movement: boolean;
    resolved: boolean;
    phase: number;
    propIndex: number;
    propVersion: number;
    x: number;
    y: number;
    z: number;
}

interface State {
    ready: boolean;
    canEdit: boolean;
    writeFailed: boolean;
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
    top: "calc(100% + 6rem)",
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
    const [clearRevision, setClearRevision] = useState<number | null>(null);

    if (!state?.ready) return null;

    const t = (id: string) => translate(`TLA.${id}`) ?? id;
    const movementName = (movement: Movement) => t("MOVEMENT_NAME")
        .replace("{from}", t(`BEARING_${movement.approach}`))
        .replace("{to}", t(`BEARING_${movement.exit}`))
        .replace("{turn}", t(`TURN_${movement.turn}`));
    const close = () => {
        if (state.active) trigger("TLA", "toggleTool");
        setClearRevision(null);
        setOpen(false);
    };
    const confirming = clearRevision === state.revision;
    const laneName = (movement: Movement) => movement.laneNumber > 0
        ? t("LANE_NAME").replace("{movement}", movementName(movement)).replace("{number}", String(movement.laneNumber))
        : movementName(movement);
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
                    {state.canEdit ? (
                        <button style={button} onClick={() => trigger("TLA", "toggleTool")}>
                            {t(state.active ? "EXIT" : "START")}
                        </button>
                    ) : <div role="status">{t("STORAGE_UNAVAILABLE")}</div>}

                    {state.active && (
                        <div style={{ marginTop: 8 }}>
                            <div>{t(!state.hasSelection ? "PICK_NODE" : state.movements.length ? "PICK_PROP" : "NO_MOVEMENTS")}</div>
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

                    {state.writeFailed && <div role="alert" style={{ marginTop: 8 }}>{t("WRITE_FAILED")}</div>}
                    {state.canImport && (
                        <div style={{ marginTop: 8 }}>
                            <div>{t("LEGACY_HINT")}</div>
                            <button style={button} onClick={() => trigger("TLA", "importLegacy")}>{t("IMPORT")}</button>
                        </div>
                    )}

                    <div style={{ maxHeight: 220, overflowY: "auto", marginTop: 10, borderTop: "1px solid #3a414c", paddingTop: 8 }}>
                        {state.assignments.length === 0 && <div>{t("EMPTY")}</div>}
                        {state.assignments.map((assignment, index) => (
                            <div key={index} style={{ display: "flex", alignItems: "center", justifyContent: "space-between" }}>
                                <div>
                                    <div>{assignment.movement ? laneName(assignment) : t("LEGACY_PHASE").replace("{number}", String(assignment.phase))}</div>
                                    <div>{`(${assignment.x.toFixed(1)}, ${assignment.y.toFixed(1)}, ${assignment.z.toFixed(1)})`}</div>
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
                                    <button style={danger} onClick={() => trigger("TLA", "remove", index, state.revision)}>
                                        {t("REMOVE")}
                                    </button>
                                </div>
                            </div>
                        ))}
                    </div>

                    {state.assignments.length > 0 && (
                        <div style={{ marginTop: 8 }}>
                            {confirming && <div role="status">{t("CONFIRM_CLEAR")}</div>}
                            <button style={danger} onClick={() => {
                                if (confirming) trigger("TLA", "clearAll", state.revision);
                                setClearRevision(confirming ? null : state.revision);
                            }}>
                                {t("CLEAR_ALL")}
                            </button>
                        </div>
                    )}
                </div>
            )}
        </div>
    );
};
