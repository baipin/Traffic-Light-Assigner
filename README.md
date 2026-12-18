# Traffic Light Assigner

Traffic Light Assigner links a selected vehicle movement at a signalized intersection to a traffic light prop in Cities: Skylines II. The panel supports English, Simplified Chinese and Traditional Chinese.

## Assign a light

1. Open **Traffic Light Assigner**, then select **Start assigning**.
2. Click a signalized intersection. Click a highlighted vehicle lane or signalized crosswalk, or choose it from the dropdown. Crosswalk previews are purple. The selected lane or crosswalk is shown in blue.
3. Click a traffic light prop with working traffic light animations. The same prop can be assigned again to change its source.

The panel lists the lights assigned to the selected intersection. Use **Locate light** to focus the camera on the prop, or **Remove** to restore its normal display. New assignments use the game's saved entity references. Moving or rotating the same prop, and geometry updates that keep the same intersection and lane, preserve its assignment. Replacing a prop or rebuilding a road can create new entities and require reassignment.

## Save compatibility

Each manual save and autosave keeps its own snapshot of the assignments. To clear them, open **Options → Traffic Light Assigner → Clear saved assignments**, then save the city again. Earlier saves keep their own data.

The mod restores the original traffic light component after rendering and again before the game's serialization phase. Assignments use a separate game system serialization block. The game skips the block when the mod is absent. The mod adds no ECS components or asset dependencies to the city. A prop from another mod still requires its own asset. Save files created with older Traffic Light Assigner versions may already contain changed light-group masks.

If an older save offers a legacy import, verify that the sidecar matches that save, then import and save again. Older versions shared sidecars by playthrough ID or city name. Legacy position-based assignments are converted to entity references when their original entities can be uniquely identified. Imported phase assignments continue to follow their old phase number. The original sidecar is kept.

## Build

Install the official CS2 modding toolchain, .NET SDK 8 and Node.js 18 or later. Run `dotnet build -c Release` or `build.bat`. The build uses the game's `Mod.props` and `Mod.targets`, restores the locked UI dependencies as needed, and deploys the DLL and `TrafficLightAssigner.mjs` together to the official toolchain's local Mods directory.

The toolchain locates the game through `CSII_MANAGEDPATH`. Use `-p:CS2Path="path to Cities Skylines II"` to point at a different installation. For a standalone UI build, run `npm ci` and `npm run build` in `ui`. It uses the configured game user data folder, or `ui/build` when `CSII_USERDATAPATH` is unset.

## In-game regression checks

- Select different turns from one approach and compare the prop with each lane's signal, including yellow transitions.
- Assign a standalone prop and an intersection-owned light, then remove each assignment and check that vanilla rendering resumes.
- Save with the mod active, load with it disabled, and verify the original signal lights and road traffic.
- Save two versions of one city with different assignments, including an autosave, and load both to check their separate snapshots.
- Clear assignments from Options, save, and reload. Check that the assignment list is empty.
- Switch the game's language among English, Simplified Chinese and Traditional Chinese.
