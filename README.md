# No Jaywalking

A Cities: Skylines II code mod that stops pedestrians from crossing the road where there is no crosswalk, at the intersections and road nodes you choose.

> **Made with AI.** This mod was vibe-coded with [Claude](https://claude.ai) by Anthropic. Claude (Claude Code) analysed the game's code, wrote all the source code and this README. Boing787(kanghyeon01) directed the work and tested it in-game.

## Usage

1. Open the tool with the **No Jaywalking button** at the top left of the screen, or press **Ctrl+J** (rebindable in Options → No Jaywalking).
2. Hover an intersection or a node along a road (a white circle shows the target) and **left-click** to forbid crossing there. A **red circle** marks a forbidden node. Left-click it again to allow crossing.
3. **Right-click** or press the button again to close the tool.

Hovering a road segment picks the nearest end node within 15 m, so plain nodes in the middle of a road are easy to select too.

## What gets blocked

At a forbidden node, pedestrians can no longer cross the road without a crosswalk:

- **Unsafe crossings**: the crossings the game creates at road ends without crosswalk markings (for example after removing a crosswalk with the Crosswalk road upgrade, or at plain mid-block nodes).
- **Sidewalks carried straight across a side road's mouth**: only the stretch that car lanes run over is closed, so the sidewalks joining it on either side stay connected.

**Painted crosswalks keep working.** Nodes you don't select keep vanilla behaviour, so alleys and side streets stay freely crossable.

## Good to know

- Pedestrians who were already walking when you change a node finish their current route. New routes follow the rule right away, and existing ones are replaced within a few minutes.
- Pedestrians take the cheapest legal route. If crossing at two crosswalks is shorter than climbing a footbridge, they will cross at the crosswalks.
- If no legal route exists at all, that trip fails, so make sure there is a crosswalk, footbridge or underpass somewhere nearby.
- Forbidden nodes are saved with your city. Removing the mod is safe: the save still loads (the game logs a "Not serializable type" warning) and the restrictions are simply dropped.

## Compatibility

- Built and tested on game version **1.6.2f1**.
- Tested together with **Traffic** (krzychu124) and **C2VM Traffic Tool Essentials**.
- The mod only changes pedestrian pathfinding. It does not touch lanes, road geometry or traffic lights.
- In-game text is available in English and Korean.

## How it works

At every forbidden node, the mod re-sends that node's pedestrian lanes to the pathfinding graph right after the game does, with a restricted specification. Unsafe crossings get no allowed travel methods. Sidewalk lanes that overlap car lanes get a blockage over the overlapping range. The lane entities themselves are left untouched, so rendering, traffic lights and cars yielding to pedestrians behave as before.

## Building from source

Requirements: the game and the [.NET SDK](https://dotnet.microsoft.com/download) 8 or newer. The official modding toolchain is not needed, because the mod has no Burst code.

```
dotnet build -c Release -p:CS2ManagedPath="<game folder>\Cities2_Data\Managed"
```

Instead of passing the path every time, you can create `NoJaywalking.csproj.user` next to the project file (it is git-ignored):

```xml
<Project>
  <PropertyGroup>
    <CS2ManagedPath>D:\SteamLibrary\steamapps\common\Cities Skylines II\Cities2_Data\Managed</CS2ManagedPath>
  </PropertyGroup>
</Project>
```

Without either, the build looks in the default Steam location. The output (`NoJaywalking.dll`, `NoJaywalking.mjs`, `images/`) is copied to `%USERPROFILE%\AppData\LocalLow\Colossal Order\Cities Skylines II\Mods\NoJaywalking`, where the game loads it as a local mod. Remove that folder before subscribing to the published version, otherwise the mod loads twice.

## License

[MIT](LICENSE) © Boing787(kanghyeon01)
