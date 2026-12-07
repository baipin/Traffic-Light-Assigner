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

Prop light control (decoded from the game's IL with an interpreter run on `UpdateTrafficLightState`):
- The game recomputes each prop's `TrafficLight.m_State` every frame, so the mod never writes `m_State`.
- Signal groups are 1-based (`m_CurrentSignalGroup` 0 means none). Mask bit n stands for group n+1, so a phase index p maps to bit p.
- `m_GroupMask0` controls the low nibble and `m_GroupMask1` the high nibble. The mod sets both to `1 << phaseIndex`.
- Nibbles are `TrafficLightState` lamp bits (Red=1, Yellow=2, Green=4, Flashing=8). For an active group in Ongoing/Extending/Extended the result is Green. In Beginning, the next group shows Red+Yellow (3). Other cases show Red, or Flashing red (9) when the flag bit is set.

Sub-object limitation (resolved in code): the game only updates props that are sub-objects of an intersection. The mod therefore computes each assigned prop's state itself, using a table generated from the game's own `UpdateTrafficLightState` bytecode (`LightTable` in `PropSignalMirrorSystem.cs`). This works for any placed prop and does not modify the save's ECS data. The mod still sets the prop's masks, which is harmless.

Still not verified in game:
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
