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

- **Unsafe crossings** are removed: the crossings the game creates at road ends without crosswalk markings (for example after removing a crosswalk with the Crosswalk road upgrade, or at plain mid-block nodes).
- **Sidewalks carried straight across a side road's mouth** are closed in route finding: only the stretch that car lanes run over is closed, so the sidewalks joining it on either side stay connected.

**Painted crosswalks keep working.** Nodes you don't select keep vanilla behaviour, so alleys and side streets stay freely crossable.

## Good to know

- Forbidding crossing at a node removes its unsafe crossings right away. Pedestrians whose route used one find a new route when they get there. Allowing crossing again brings the crossings back right away.
- Pedestrians take the cheapest legal route. If crossing at two crosswalks is shorter than climbing a footbridge, they will cross at the crosswalks.
- If no legal route exists at all, that trip fails, so make sure there is a crosswalk, footbridge or underpass somewhere nearby.
- Forbidden nodes are saved with your city. Removing the mod is safe: the save still loads (the game logs a "Not serializable type" warning) and the restrictions are simply dropped. Crossings the mod removed stay gone until the road at that node is rebuilt.

## Compatibility

- Tested on game versions **1.6.2f1** and **1.6.4f1**.
- Tested together with **Traffic** (krzychu124) and **C2VM Traffic Tool Essentials**. It works whether the game's lane system or Traffic generates the lanes.
- The mod only removes unsafe pedestrian crossings at the nodes you choose and restricts pedestrian route finding there. It does not change road geometry, car lanes or traffic lights.
- In-game text is available in English and Korean.

## How it works

Right after the game (or Traffic) generates a forbidden node's lanes, the mod deletes its unsafe crossings the same way the game deletes lanes it no longer needs. This happens before sub-lane lists, lane overlaps, traffic lights and the pathfinding graph are built, so nothing refers to the removed crossings. Changing a node in the tool has its lanes rebuilt in the same frame. Pedestrians whose route still includes a removed crossing get a new route when they reach it, as with any removed lane.

Sidewalk lanes carried across a side road's mouth cannot be removed, because they join the sidewalks on either side. For those, the mod re-sends the lane to the pathfinding graph right after the game does, with a blockage over the stretch that car lanes overlap.

After a save loads, the mod rebuilds the lanes of every forbidden node once, so crossings kept in older saves are removed too.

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
