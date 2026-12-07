# Traffic Light Assigner (Cities: Skylines II mod)

Lets a player assign one signal phase of an intersection to a traffic light prop,
so the prop shows that phase's green or red state.

## Status

This is a foundation, not a finished mod. It has not been compiled, because the
build machine used for this session had no .NET SDK.

Done:
- `TrafficLightAssigner.csproj` referencing the game's managed DLLs from `Cities2_Data\Managed`.
- `Mod.cs`: `IMod` entry point, localization registration, and system registration.
- `Data\AssignmentStore.cs`: sidecar JSON storage in the user data folder, one file per city.
  Nothing is written into the save, so removing the mod does not affect saves.
- `Localization\`: English, Simplified Chinese, and Traditional Chinese string tables.

Not done:
- `PropSignalMirrorSystem.ApplyState` is a stub. It needs the prop-side component that
  drives the light state, which is not yet confirmed.
- The assignment tool and panel (choose intersection, choose phase, click prop, view/clear)
  is not written. It needs a `ObjectToolBaseSystem` subclass and a UI panel.
- Loading hook: `AssignmentStore.LoadCity(...)` must be called when a city loads.

## Unverified API names

The following were confirmed to exist in `Game.dll` by string search, but their
members and namespaces have not been checked with a decompiler:
`Game.Net.TrafficLights`, `Game.Net.LaneSignal`, `Game.Prefabs.TrafficLightObject`,
`Game.Simulation.TrafficLightSystem`, and the `m_CurrentSignalGroup` field name.
The `IDictionarySource` namespace (`Colossal` vs `Colossal.Localization`) is also unconfirmed.

## Build

Requires .NET SDK 8 and the game installed at the path in the csproj (override with
`-p:CS2Path="..."`). Run `dotnet build -c Release`. The output `TrafficLightAssigner.dll`
goes in `%LOCALAPPDATA%\Colossal Order\Cities Skylines II\Mods\TrafficLightAssigner\`.
