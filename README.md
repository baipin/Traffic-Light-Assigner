# Traffic Light Assigner (Cities: Skylines II mod)

Lets a player assign one signal phase of an intersection to a traffic light prop,
so the prop shows that phase's green or red state.

## Status

Version 0.1.0 (beta). The C# mod and the React panel build with the official CS2 modding toolchain, and the mod has been published to Paradox Mods.

Implemented:
- `Mod.cs`: `IMod` entry point, localization registration, and system registration.
- `Tools\TrafficLightAssignTool.cs`: select an intersection, cycle its phases, and assign a phase to a traffic light prop.
- `UI\TrafficLightAssignUISystem.cs` and `ui\src\mods\traffic-light-panel.tsx`: the in-game panel (activate, cycle phase, review, remove, clear all).
- `Systems\PropSignalMirrorSystem.cs`: sets each assigned prop's light state from its intersection's current signal group.
- `Data\AssignmentStore.cs`: sidecar JSON storage in the user data folder, one file per city. Nothing is written into the save.
- `Localization\`: English, Simplified Chinese, and Traditional Chinese string tables.

Not yet verified in game:
- Phase numbering: the phase index is assumed to equal the game's `m_CurrentSignalGroup` value.
- Prop light control (confirmed from the game's IL): `Game.Simulation.TrafficLightSystem.UpdateTrafficLightsJob` calls `UpdateTrafficLightObjects`, which runs `UpdateTrafficLightState` on each prop every frame and writes `TrafficLight.m_State`. So `ApplyState` (which writes `m_State` directly) is overwritten.
  - Bit *n* in a mask stands for signal group *n*. The intersection's current and next groups become masks.
  - The prop's `m_GroupMask0` / `m_GroupMask1` select which groups it reflects. `m_State` packs two `TrafficLightState` nibbles: the low nibble is used when mask 0 matches the current group, and the high nibble when mask 1 matches.
  - Planned fix: set the prop's masks to `1 << phase` and set the nibbles so the active group shows Green and the other shows Red. The exact nibble values for Yellow/Flashing still need decoding (the nibble constants in `UpdateTrafficLightState` are not fully mapped).
- Hit detection for intersections and props in the tool.

## API names

These were checked against the metadata of the game's DLLs:
- `Game.Net.TrafficLights` with fields `m_State` (`Game.Net.TrafficLightState`), `m_CurrentSignalGroup`, `m_NextSignalGroup`, and `m_SignalGroupCount` (all byte).
- `Game.Objects.TrafficLight` with `m_State` (`Game.Objects.TrafficLightState`: Red, Yellow, Green, Flashing, None) and `m_GroupMask0` / `m_GroupMask1`.
- `Game.Prefabs.TrafficLightObject` (prefab component) and `Game.Prefabs.PrefabRef` (placed entity's link to its prefab).
- `Colossal.IDictionarySource` (namespace `Colossal`, in `Colossal.Core.dll`).

## Build

Requires .NET SDK 8 and the game installed at the path in the csproj (override with
`-p:CS2Path="..."`). Run `dotnet build -c Release`. The output `TrafficLightAssigner.dll`
goes in `%LOCALAPPDATA%\Colossal Order\Cities Skylines II\Mods\TrafficLightAssigner\`.
