# AL-03 · Coast Render Spec (URP restoration)

Static extraction from `cs_yw_haitan01.unity` + `cs_haitan_water.mat`. Unity not run.

## Fog
- Enabled: 1
- Mode: 1 (1 = Linear (Unity FogMode))
- Color: `{r: 0.31061321, g: 0.2983348, b: 0.6544118, a: 1}`
- Linear start/end: 15 → 141.7
- Density (unused if linear): 0.01

## Ambient / color grade
- sky: `{r: 0.2785467, g: 0.44594932, b: 0.6764706, a: 1}`
- equator: `{r: 0.37251297, g: 0.47634226, b: 0.7794118, a: 1}`
- ground: `{r: 0.13170415, g: 0.19888732, b: 0.30882353, a: 1}`
- intensity: `1`
- mode: `1`
- subtractive_shadow: `{r: 0.56228375, g: 0.6190011, b: 0.7647059, a: 1}`

## Sun / shadows
- m_Type: `1`
- m_Intensity: `1.8`
- m_Color: `{r: 1, g: 0.911883, b: 0.6986376, a: 1}`
- m_BounceIntensity: `1`
- m_ColorTemperature: `6570`
- shadow_type: `1`
- Shadow type 1 = Soft/Hard shadows in Unity legacy enum — verify under URP Light.

## Skybox / reflection (ORIGINAL ABSENT)
- Missing skybox GUID `da976b1a4f7ebb949b0f71341e4f1821` — **new URP skybox**, not original.
- Missing custom reflection GUID `0fcdbb9fc363c444691c5a8e4c9b05bf` — bake URP probes.
- Reflection settings: {'default_mode': '1', 'resolution': '256', 'bounces': '1', 'intensity': '1'}
- Reconstruction options: see `AL-03-COAST-RECOVERY.json`.

## Water
- Material: `C:\Source\Darklord-Final\Client\Assets\AssetsRaw\Scene\material\cs_haitan_water.mat`
- Shader original present: `C:\Source\Darklord-Final\Client\Assets\Resources\Shaders\LD_water.shader` GUID `dcedba1ed17598d4687eb1eed29047a5` (LD_water)
- Missing textures: `_MainTex`=`92a6d0b4…`, `_Normal`=`185c1951…`
- Adaptation candidates: `AssetsRaw/Scene/Water/water_N.tga`, `texture/water/cs_senlin_water*.tga` (**adaptation**, not original)
- Key params:
  - `m_Shader: {fileID: 4800000, guid: dcedba1ed17598d4687eb1eed29047a5, type: 3}`
  - `m_CustomRenderQueue: 6001`
  - `- _MainTex:`
  - `- _Normal:`
  - `- _ReflectionTex:`
  - `- _liuguang:`
  - `- _liuguang01:`
  - `- _wenli:`
  - `- _Alpha: 1`
  - `- _Cutoff: 0.5`
  - `- _DarkenDegree: 1`
  - `- _FogShininess: 3.51`
  - `- _FogStrength: 1`
  - `- _InvFadeParemeter: 7.63`
  - `- _MainAlpha: 0.528`
  - `- _ReflectionAlpha: 0.676`
  - `- _ReflectionBias: 1.33`
  - `- _Shininess: 23`
  - `- _u: -0.07`
  - `- _u_copy: -0.04`
  - `- _v: 0`
  - `- _v_copy: 0`
  - `- _Color: {r: 1, g: 1, b: 1, a: 1}`
  - `- _DirectionUv: {r: 2, g: 2, b: 0, a: -2}`
  - `- _FogColor: {r: 0.10845588, g: 0.39642477, b: 0.86764705, a: 1}`
  - `- _MainColor: {r: 0.008326122, g: 0.00938431, b: 0.16176468, a: 1}`
  - `- _SunPos: {r: 0, g: 72.3, b: 205.3, a: -12.37}`
  - `- _TexAtlasTiling: {r: 20, g: 100, b: 15, a: 14}`
  - `- _liuguang_color: {r: 0.13813798, g: 0.22282171, b: 0.25735295, a: 1}`
  - `- _wenli_color: {r: 0.13246109, g: 0.2005056, b: 0.25735295, a: 1}`
- Proposed URP shader sources (uncompiled): `Tools/AL-08-Prep/Shaders/` — require compile + visual QA by Unity owner.

## Terrain / T4M
- Import terrain/ground meshes + splat textures from closure categories `terrain`/`geometry`.
- **Do not port** T4M scripts; rebuild as URP Terrain or mesh + layer blend shader.
- Layer blend: port control maps if present on T4M materials; otherwise paint URP Terrain layers to match albedo.

## Acceptance
- Fog color/distance within ~10% of extracted linear 15–141.7
- Water alpha ~0.53, reflection alpha ~0.68 under URP transparent
- Ambient blue-violet grade preserved
- Sky/reflection documented as non-original replacements
