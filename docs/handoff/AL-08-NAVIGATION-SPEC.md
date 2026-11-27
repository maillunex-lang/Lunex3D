# AL-08 · Navigation & Minimap Spec — Salty Harbor

## Map metrics
- map_id: `110200011`
- scene: `Scene/allMap/cs_yw_haitan01/cs_yw_haitan01`
- MapPoint `mapW=210`, `mapH=230`, `tileSize=8`
- block grid: `C:\Source\Darklord-Final\Server-Windows\data\scene\110200011_block.bin` size=48320 (server walkability)
- client t_map.path: ``
- client t_map.res: ``
- minimap image key: `110200011_block.bin` → `C:\Source\Darklord-Final\Client\Assets\Atlas\Map\013.png` exists=True
- originOffset: `1`
- mapScale: `Map:013`
- Minmap flag: `Scene/allMap/cs_yw_haitan01/cs_yw_haitan01`
- tile (MapConfig): 10 (server MapConfig.lua)

## Player spawn / facing
- birth_point `{10,56}` from PlayerinfoConfig
- birth_dir `4.32` — **radians, not degrees**
- If radians→Unity Y°: `4.32 * 180/π = 247.518°`
- Do **not** treat 4.32 as degrees (would be nearly identity facing and contradict MapPoint dir distribution ~0..2π).
- Confirm against Darklord client actor yaw setter before locking; document any engine-specific wrap.

## Colliders / walkability
- Scene walksurface meshes in coast closure (`navigation` category) = authoring reference.
- Server `110200011_block.bin` = authoritative grid for original server movement.
- Lunex alpha: bake Unity NavMesh from walksurface + blocker colliders; optionally ingest block.bin as occupancy overlay.
- Map bounds ≈ 210×230 world units (MapPoint); verify against scene root scale.

## Transitions / doors
- t_Minimap markers reference map 110200011 (e.g. id 6124 gate icon at {189,214}).
- Alpha may disable world portals; keep marker coords for later.

## Minimap ↔ world binding
Proposed mapping (verify in Play Mode):
```
offset = originOffset  # {-24,0} from t_map
scale  = mapScale      # 4475 — Darklord UI scale factor; NOT world meters
# Typical Darklord pattern (confirm in MapModel/UI):
uv.x = (world.x - offset.x) / mapW
uv.y = (world.y - offset.y) / mapH
minimap_pixel = uv * textureSize(013.png)
```
- Texture: `Client/Assets/Atlas/Map/013.png`
- Calibrate by placing debug markers at birth (10,56) and a known pier prop; adjust offset/axes if Y-flip required.
- Height: use scene mesh raycast / terrain sample for Y; MapPoint x/y are ground-plane.

## Import notes
- Include walksurface + collider meshes in coast import order step navigation.
- Do not require original NavMesh asset if absent; rebake under URP.
