/*!
 * Cities: Skylines II UI Module
 *
 * Id: NoJaywalking
 * Author: Boing787(kanghyeon01)
 * Version: 1.1.0
 * Dependencies:
 */
// Hand-written (no bundler): uses only the globals the game exposes to UI mods.
const React = window.React;
const api = window["cs2/api"];
const ui = window["cs2/ui"];
const bindings = window["cs2/bindings"];
const modding = window["cs2/modding"];
const l10n = window["cs2/l10n"];

const GROUP = "NoJaywalking";
const TOOL_ID = "NoJaywalking.Tool";
const ICON = "coui://ui-mods/images/NoJaywalking.svg";

function getGameModule(path, name) {
    try {
        return modding.getModule(path, name);
    } catch (e) {
        return undefined;
    }
}

const DescriptionTooltip = getGameModule("game-ui/common/tooltip/description-tooltip/description-tooltip.tsx", "DescriptionTooltip");
const activeTool$ = bindings && bindings.tool ? bindings.tool.activeTool$ : undefined;

function NoJaywalkingButton() {
    const activeTool = activeTool$ ? api.useValue(activeTool$) : undefined;
    const { translate } = l10n.useLocalization();
    const button = React.createElement(ui.Button, {
        src: ICON,
        variant: "floating",
        selected: !!activeTool && activeTool.id === TOOL_ID,
        onSelect: () => api.trigger(GROUP, "ToggleTool"),
    });
    if (!DescriptionTooltip) {
        return button;
    }
    return React.createElement(DescriptionTooltip, {
        title: translate("NoJaywalking.Tooltip.Title", "No Jaywalking"),
        description: translate("NoJaywalking.Tooltip.Description", "Click a node to forbid or allow crossing there."),
        direction: "right",
    }, button);
}

export default function register(moduleRegistry) {
    moduleRegistry.append("GameTopLeft", NoJaywalkingButton);
}

export const hasCSS = false;
