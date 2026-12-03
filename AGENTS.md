# ProjectAction — Unity workflow

For tasks involving the Unity project or its running Editor, use Codex with the official Unity CLI (`unity`) exclusively. Do not use Unity MCP or alternate editor automation bridges. Check `unity status` before live actions, target this project, and verify `unity command console status` after changes. Preserve existing assets and user work. If the CLI cannot perform an action, report the blocker rather than silently switching to another integration.
