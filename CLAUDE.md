@AGENTS.md

## Target the right project

CartAway is often open at the same time and shares both MCP servers with this project.

**Unity (`unityMCP`)**
- Before the first Unity call in a session, and again after a reconnect, call `set_active_instance` with `VR Trajectory@ca73c73f4e197787`. Then read `mcpforunity://project/info` and confirm `projectRoot` is `D:/Gamedev/Projects/VR Trajectory`.
- Never rely on auto-selection: when only CartAway is open, the server silently picks CartAway.
- If this instance is not listed in `mcpforunity://instances`, stop and ask the user to open the project in Unity. Do not use another instance.
- The hash comes from the project's `Assets` path, so it changes only if the project moves.

**Blender (`blender-lab`)**
- The open Blender may hold CartAway work, including unsaved scenes. Call `get_blendfile_summary_path_info` before any live edit. Unless the file belongs to this project, do not edit, save, reload, or replace it.
- For work on a `.blend` on disk, run a separate background Blender from the shell. It leaves the open one alone:
  `"/d/Programs/Blender/blender.exe" --background "<file.blend>" --python "<script.py>" < /dev/null`
- Do not use the `*_for_cli` tools. On this machine they hang because the server passes its own stdin to Blender.

## Blender to Unity

| Source folder (`D:/Gamedev/Assety/`) | Unity folder (`Assets/Game/`) | Build script |
| --- | --- | --- |
| `Cinnabar` (`Lynx`, `Vesper`) | `Cinnabar` | `forge.py` |
| `VisibleShot` | `VisibleShotArt` | `kit.py` |
| `Targets` (`Blank`, `Fedora`, `Cat`, `Robot`, `Drone`, `Raven`) | `Targets` | `targets.py` |
| `Menu` (`Menu` = office props, `Glove` = both hands) | `Menu` | `menu.py` |
| `Contracts` (props, room parts and hand tools of the 110 levels, about 300 meshes in one FBX) | `ContractArt` | `contracts.py`, which runs `rooms.py`, `furniture.py` and `machines.py` |

`D:/Gamedev/Assety/CartAway` belongs to the other project.

1. Edit the `.blend` in the source folder. The build scripts regenerate the `.blend` and `.fbx`, so check whether a change belongs in the script.
2. Export the FBX next to the `.blend`, using the export code already in that folder's build script. The scripts differ in axis handling and animation settings. `kit.py` also flips vertex X/Y and clears materials after saving the `.blend` and before exporting: repeat that for `VisibleShot`, and never save the `.blend` afterwards. `targets.py` keeps smooth normals: its material needs `_Facets` and `_InkDepth` on. It also exports a rig with one NLA track per clip (Idle, a move clip, Hit). Each target prefab holds that FBX as a child named `Model`; the tag and hit box stay on the prefab root. `menu.py` writes the props with Unity's axes baked in; the gloves are not baked, so in `XRRig.prefab` they sit under `Glove Left`/`Glove Right` as `Mesh`, turned (270, 180, 0), with the blend shapes Grip and Trigger.
3. Copy the FBX over the existing one in the Unity folder. Keep its name and `.meta` so the GUID, import settings, and prefab references survive.
4. Refresh through Unity MCP, check the Console, and check the affected prefabs or scene.

## The 110 levels

- Prefabs: `Assets/Game/Resources/Contracts/<chapter>/NNN - Title.prefab`. The menu loads them by name, one at a time, so they must stay under `Resources`.
- `Assets/Game/ContractArt/Contract Book.asset` lists title, brief, figure and path of each one. The desk and the archive drawer in the menu are filled from it, so a new, renamed or moved level needs its entry changed too.
- Limits for Quest 2, per view: fewer than 120 draw calls and 300k triangles, shadows included. Android uses the quality level "Quest".
- Red is only for targets and the bullet. Protected things have no red and a "Keep Safe" sign. Every level is a closed room, and a blocked straight shot shows the "BLOCKED" sign.
