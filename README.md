# Traffic Light Assigner

Traffic Light Assigner links a selected vehicle movement at a signalized intersection to a traffic light prop in Cities: Skylines II. The panel supports English, Simplified Chinese and Traditional Chinese.

## Assign a light

1. Open **Traffic Light Assigner**, then select **Start assigning**.
2. Click a signalized intersection. Choose a movement by its incoming direction, turn and outgoing direction. The selected lane is highlighted, with a dot at its exit.
3. Click a traffic light prop with working traffic light animations. The same prop can be assigned again to change its source.

The panel shows the movement and lane number for each assignment. Use **Locate light** to focus the camera on the prop, or **Remove** to restore its normal display. Moving or rotating the same prop keeps its assignment and updates its recorded position. Rebuilding the source road or replacing a prop can require a new assignment.

## Save compatibility

The mod stores assignments in `ModsData/TrafficLightAssigner/playthroughs/<playthrough-id>.json` under the game's user data directory. Different cities with the same name use different files. Saves of the same playthrough share a file, including earlier saves and autosaves. The sidecar is local to the computer.

The mod restores the original traffic light component after rendering and again before the game's serialization phase. It adds no save components or asset dependencies. A prop from another mod still requires its own asset. Save files created with older Traffic Light Assigner versions may already contain changed light-group masks.

If the panel offers a legacy import, verify the city before importing. Version 1 stored assignments by city name. Imported entries continue to follow their old phase number until replaced with a movement assignment. The original sidecar is kept.

## Build

Install the official CS2 modding toolchain, .NET SDK 8 and Node.js 18 or later. Run `dotnet build -c Release` or `build.bat`. The build uses the game's `Mod.props` and `Mod.targets`, restores the locked UI dependencies as needed, and deploys the DLL and `TrafficLightAssigner.mjs` together to the official toolchain's local Mods directory.

The toolchain locates the game through `CSII_MANAGEDPATH`. Use `-p:CS2Path="path to Cities Skylines II"` to point at a different installation. For a standalone UI build, run `npm ci` and `npm run build` in `ui`. It uses the configured game user data folder, or `ui/build` when `CSII_USERDATAPATH` is unset.

## In-game regression checks

- Select different turns from one approach and compare the prop with each lane's signal, including yellow transitions.
- Assign a standalone prop and an intersection-owned light, then remove each assignment and check that vanilla rendering resumes.
- Save with the mod active, load with it disabled, and verify the original signal lights and road traffic.
- Load two unrelated cities with the same name. Check the assignment list, then re-open one city in another save slot.
- Switch the game's language among English, Simplified Chinese and Traditional Chinese.
