# AL-08 · Minimap Calibration — Map 013 / 110200011

## Sources
- Texture: `C:\Source\Darklord-Final\Client\Assets\Atlas\Map\013.png` size **504×504**
- t_map.mapImg = `Map:013`
- t_map.originOffset = `{-24,0}`
- t_map.mapScale = `4475` (Darklord UI scale factor — **not** world meters)
- MapPoint: mapW=210, mapH=230, tileSize=8
- block.bin: `C:\Source\Darklord-Final\Server-Windows\data\scene\110200011_block.bin` bytes=48320 header_hex=6d65736801000000cb849106d200e600
- Player birth: (10,56), dir 4.32 **radians** → Unity Y ≈ 247.518°

## World → minimap UV (proposed)
```
offsetX, offsetY = -24, 0
mapW, mapH = 210, 230
texW, texH = 504, 504

u = (worldX - offsetX) / mapW
v = (worldY - offsetY) / mapH
# If portrait appears vertically flipped in UI, use v = 1 - v
px = u * texW
py = v * texH
```

## mapScale note
`mapScale=4475` is retained for Darklord UI parity checks; Lunex alpha may ignore it and use UV formula above.

## block.bin / walkability
- Header begins with ASCII `mesh` — server navigation mesh/grid blob.
- Use as occupancy overlay after import; primary alpha path = Unity NavMesh on walksurface.
- Units: MapPoint x/y are ground-plane world units matching scene TRS (verify with control points).

## Control points for Unity QA
| id | world (x,y) | expected role | expected minimap UV (u,v) |
|---|---|---|---|
| birth | (10,56) | player spawn | (0.1619,0.2435) |
| npc_tias | (16,44) | NPC Тиас | (0.1905,0.1913) |
| spider_pack | (84.26,74.23) | spider cluster | (0.5155,0.3227) |
| tower_npc | (115.38,184.61) | inland tower NPC | (0.6637,0.8027) |
| map_corner_lo | (0,0) | origin | (0.1143,0.0000) |
| map_corner_hi | (210,230) | far corner | (1.1143,1.0000) |

## Height / colliders
- Sample Y via raycast onto imported ground/walksurface at each control point.
- Colliders from coast import `navigation`/`geometry` categories; no Darklord scripts.
