# VR Trajectory

- Use Unity MCP first for Unity work. Query the specific scene objects, components, properties, or console entries needed for the task. Use local tools for source edits and focused checks of saved data, GUIDs, and diffs. Read `.unity`, `.prefab`, `.asset`, and `.meta` files directly when that answers the question more efficiently.
- Search with `rg` and `rg --files` using the repository's ignore rules. Start with `Assets/`, `Packages/`, and `ProjectSettings/`. Read the relevant sections and inspect generated or editor-local files only when the task calls for them.
- Reuse existing controllers, bindings, and assets. Keep changes scoped to the request and leave incidental editor settings out of the diff.
- Save tokens on discovery and reporting. Keep the checks that catch regressions. After Unity changes, check compilation and the Console. Verify changed behavior through its normal entry point, including affected references, controls, and progression boundaries where relevant.
- Keep updates and final summaries brief. Report what changed, what passed, and any important verification gaps.
