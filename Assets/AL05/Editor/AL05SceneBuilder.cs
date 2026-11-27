using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Lunex.AL05.Editor
{
    public static class AL05SceneBuilder
    {
        const string Root = "Assets/AL05/";
        const string ScenePath = Root + "CoastalDiagnostics.unity";
        const string Output = "Builds/AL-05/";
        static Font font;

        [Serializable] sealed class ImportData { public ImportSkill[] entries; }
        [Serializable] sealed class ImportSkill
        {
            public int id, classId;
            public string name, condition, family, iconKey;
            public bool passive, hotbar;
        }

        static Sprite Sprite(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) return null;
            return AssetDatabase.LoadAssetAtPath<Sprite>(Root + "Art/" + key.Replace(':', '_') + ".png");
        }

        static SkillCatalog ImportCatalog()
        {
            var source = JsonUtility.FromJson<ImportData>(File.ReadAllText(Output + "skills-input.json"));
            string path = Root + "CoastalSkillCatalog.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<SkillCatalog>(path);
            if (!catalog)
            {
                catalog = ScriptableObject.CreateInstance<SkillCatalog>();
                AssetDatabase.CreateAsset(catalog, path);
            }
            catalog.entries = source.entries.Select(row => new SkillEntry
            {
                id = row.id, classId = row.classId, name = row.name, condition = row.condition,
                family = row.family, passive = row.passive, hotbar = row.hotbar, icon = Sprite(row.iconKey)
            }).ToArray();
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        [MenuItem("Lunex/AL-05/Create diagnostic scene")]
        public static void Generate()
        {
            foreach (string png in Directory.GetFiles(Root + "Art", "*.png"))
            {
                string path = png.Replace('\\', '/');
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                if (importer.textureType == TextureImporterType.Sprite) continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }

            var catalog = ImportCatalog();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Vector3 spawn = new(10, 0, 56);
            var ground = Primitive("Diagnostic coast / navigation", PrimitiveType.Cube, spawn - Vector3.up * .5f,
                new Vector3(56, 1, 56), Material("Ground", new Color(.42f, .58f, .51f)));
            var markerMaterial = Material("Grid", new Color(.32f, .45f, .43f));
            for (int i = -24; i <= 24; i += 6)
            {
                GameObject line = Primitive("Ground guide X", PrimitiveType.Cube, spawn + new Vector3(i, .012f, 0),
                    new Vector3(.045f, .024f, 55), markerMaterial);
                UnityEngine.Object.DestroyImmediate(line.GetComponent<Collider>());
                line = Primitive("Ground guide Z", PrimitiveType.Cube, spawn + new Vector3(0, .012f, i),
                    new Vector3(55, .024f, .045f), markerMaterial);
                UnityEngine.Object.DestroyImmediate(line.GetComponent<Collider>());
            }
            var light = new GameObject("Sun").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(50, -25, 0);
            light.intensity = 1.25f;
            var hero = new GameObject("Diagnostic hero");
            hero.transform.position = spawn;
            var shell = Primitive("Hero proxy", PrimitiveType.Capsule, spawn + Vector3.up, Vector3.one,
                Material("Hero", new Color(.18f, .62f, .92f)));
            shell.transform.SetParent(hero.transform, true);
            shell.layer = 2;
            var player = hero.AddComponent<DiagnosticPlayer>();
            var camera = new GameObject("Coastal camera", typeof(Camera), typeof(CoastCamera));
            camera.tag = "MainCamera";
            var rig = camera.GetComponent<CoastCamera>();
            rig.View.clearFlags = CameraClearFlags.SolidColor;
            rig.View.backgroundColor = new Color(.20f, .34f, .41f);
            rig.Bind(hero.transform);

            var targetMaterial = Material("Target", new Color(.84f, .35f, .20f));
            var targets = new DiagnosticTarget[3];
            for (int i = 0; i < targets.Length; i++)
            {
                Vector3 offset = Quaternion.Euler(0, 50, 0) * new Vector3((i - 1) * 3, .6f, 5 + i);
                GameObject proxy = Primitive($"Diagnostic target {i + 1}", PrimitiveType.Sphere, spawn + offset,
                    Vector3.one * 1.2f, targetMaterial);
                proxy.layer = 8;
                targets[i] = proxy.AddComponent<DiagnosticTarget>();
                targets[i].Bind(i + 1, $"Мишень {i + 1}");
            }
            player.Bind(rig, targets, ground.transform.position + Vector3.up * .5f);

            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvasNode = new GameObject("HUD Overlay", typeof(RectTransform), typeof(Canvas), typeof(HudLayout), typeof(CoastHud));
            Canvas canvas = canvasNode.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var hud = canvasNode.GetComponent<CoastHud>();
            hud.Layout = canvasNode.GetComponent<HudLayout>();
            hud.cameraRig = rig;
            hud.receiver = hud.diagnostic = player;
            hud.catalog = catalog;
            RectTransform safe = RectNode("Safe Area", canvas.transform, Vector2.zero, Vector2.zero, Vector2.zero);
            hud.Layout.Bind(canvas, safe);
            hud.Layout.Apply(2750, 1260, new Rect(0, 0, 2750, 1260));
            BuildHud(hud, safe);
            hud.controls = hud.GetComponentsInChildren<HudAction>(true);
            hud.ApplyDensity(0);
            hud.SelectClass(1);
            hud.RefreshVisuals();
            new GameObject("Mobile input").AddComponent<CoastInput>().Bind(rig, hud, player);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new BuildFailedException("Could not save AL-05 scene.");
            AssetDatabase.SaveAssets();
        }

        static void BuildHud(CoastHud hud, RectTransform safe)
        {
            Vector2 left = Vector2.zero, right = Vector2.right, topLeft = Vector2.up, topRight = Vector2.one, top = new(.5f, 1);
            var hp = Button("Player / HP", safe, topLeft, new Vector2(220, -88), new Vector2(360, 96), HudActionKind.Block, "back_name");
            Icon("Original HP rail", hp, new Vector2(30, -25), new Vector2(256, 22), "bar_hp_slot");
            hud.hpFill = Icon("HP fill", hp, new Vector2(30, -25), new Vector2(245, 14), "bar_hp");
            hud.hpFill.type = Image.Type.Filled;
            hud.hpFill.fillMethod = Image.FillMethod.Horizontal;
            hud.playerLabel = Label("Character", hp, new Vector2(26, 10), new Vector2(280, 48), 31);
            Icon("Portrait frame", hp, new Vector2(-140, 0), new Vector2(72, 72), "back_role");

            var minimap = Button("Minimap", safe, topRight, new Vector2(-144, -144), Vector2.one * 208, HudActionKind.Map, "back_ico");
            var stencil = Icon("Round map stencil", minimap, Vector2.zero, Vector2.one * 176, "joystick_back");
            stencil.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var mapImage = Icon("Coast 013", stencil.rectTransform, Vector2.zero, Vector2.one * 180, "Map:013");
            mapImage.preserveAspect = false;
            Label("Map label", minimap, new Vector2(0, -114), new Vector2(230, 36), 27).text = "Солёная гавань";
            var expandedMap = Button("Expanded map", safe, topRight, new Vector2(-420, -455), new Vector2(430, 450), HudActionKind.Map, "back_name");
            Icon("Coastal map", expandedMap, Vector2.zero, Vector2.one * 405, "Map:013");
            hud.mapPanel = expandedMap.gameObject;
            hud.mapPanel.SetActive(false);

            hud.joystick = Art("Floating joystick", safe, left, new Vector2(210, 210), Vector2.one * 220, "joystick_back").rectTransform;
            hud.thumb = Icon("Thumb", hud.joystick, Vector2.zero, Vector2.one * 104, "joystick_thumb").rectTransform;

            var combat = hud.combatCluster = RectNode("Combat cluster", safe, right, Vector2.zero, Vector2.zero);
            var attack = Button("Basic attack", combat, new Vector2(.5f,.5f), new Vector2(-128, 128), Vector2.one * 144, HudActionKind.Attack, "back_ico");
            hud.attackIcon = Icon("Class attack icon", attack, Vector2.zero, Vector2.one * 114, "");
            hud.attacks = Enumerable.Range(1, 4).Select(id => hud.catalog.entries.First(entry => entry.classId == id && !entry.hotbar).icon).ToArray();

            Vector2[] positions = {new(-280, 100), new(-404, 110), new(-260, 232), new(-384, 238)};
            hud.slotIcons = new Image[positions.Length];
            hud.slotCaptions = new Text[positions.Length];
            for (int i = 0; i < positions.Length; i++)
            {
                var slot = Button("Skill " + (i + 1), combat, new Vector2(.5f,.5f), positions[i], Vector2.one * 100, HudActionKind.Skill, "back_skill", i);
                hud.slotIcons[i] = Icon("Ability icon", slot, Vector2.zero, Vector2.one * 84, "");
                hud.slotCaptions[i] = Label("Cooldown / missing art", slot, Vector2.zero, Vector2.one * 100, 30);
            }
            hud.disabledSkill = Sprite("UIMain:back_skilllock");
            var target = Button("Cycle target", combat, new Vector2(.5f,.5f), new Vector2(-380, 360), Vector2.one * 96, HudActionKind.Target, "back_ico");
            Icon("Reticle", target, Vector2.zero, Vector2.one * 74, "main_zhunxing");
            var auto = Button("Auto toggle", combat, new Vector2(.5f,.5f), new Vector2(-250, 360), Vector2.one * 96, HudActionKind.Auto, "back_ico");
            hud.autoIcon = Icon("Auto state icon", auto, Vector2.zero, Vector2.one * 72, "ico_auto_attack");
            hud.autoOff = Sprite("UIMain:ico_auto_attack");
            hud.autoOn = Sprite("UIMain:ico_auto_attack2");
            hud.autoLabel = Label("Auto state label", auto, new Vector2(0, -57), new Vector2(128, 34), 27);
            var book = Button("Open skill catalog", combat, new Vector2(.5f,.5f), new Vector2(-518, 144), Vector2.one * 96, HudActionKind.Catalog, "back_ico");
            Label("Catalog text", book, Vector2.zero, Vector2.one * 96, 24).text = "Навыки";
            hud.pageLabel = TextButton("Quick page", combat, new Vector2(.5f,.5f), new Vector2(-518, 259), Vector2.one * 96, HudActionKind.QuickPage, "1/1");

            hud.targetLabel = LabelAt("Target info", safe, top, new Vector2(0, -68), new Vector2(500, 60), 34);
            hud.targetMarker = Art("Target marker", safe, left, Vector2.zero, Vector2.one * 64, "main_zhunxing").rectTransform;
            hud.targetMarker.GetComponent<Image>().color = new Color(1, .45f, .32f);
            hud.targetMarker.gameObject.SetActive(false);

            var panel = Button("Skill catalog", safe, right, new Vector2(-328, 690), new Vector2(604, 492), HudActionKind.Block, "back_name");
            panel.GetComponent<Image>().color = new Color(.53f,.64f,.74f,.97f);
            hud.catalogPanel = panel.gameObject;
            hud.catalogLabel = Label("Catalog title", panel, new Vector2(0, 207), new Vector2(550, 45), 34);
            hud.catalogRows = new Text[5];
            hud.catalogJumps = new Text[5];
            Vector2 centerOfPanel = new(.5f,.5f);
            for (int i = 0; i < hud.catalogRows.Length; i++)
            {
                var row = Button("Catalog record " + (i + 1), panel, new Vector2(.5f,.5f), new Vector2(-60, 154 - i * 61),
                    new Vector2(444, 57), HudActionKind.CatalogEntry, "back_name", i);
                hud.catalogRows[i] = Label("Skill ID and condition", row, Vector2.zero, new Vector2(428, 55), 24);
                hud.catalogRows[i].resizeTextForBestFit = true;
                hud.catalogRows[i].resizeTextMinSize = 16;
                hud.catalogRows[i].resizeTextMaxSize = 24;
                hud.catalogJumps[i] = TextButton("Jump to slot page " + (i + 1), panel, centerOfPanel,
                    new Vector2(228, 154 - i * 61), new Vector2(108, 57), HudActionKind.JumpToSkillPage, "", i);
            }
            Vector2 center = centerOfPanel;
            TextButton("Previous catalog section", panel, center, new Vector2(-218,-197), new Vector2(100, 85), HudActionKind.CatalogPrev, "Список −");
            TextButton("Next catalog section", panel, center, new Vector2(-108,-197), new Vector2(100, 85), HudActionKind.CatalogNext, "Список +");
            TextButton("Previous hotbar page", panel, center, new Vector2(5,-197), new Vector2(100, 85), HudActionKind.PrevPage, "Слоты −");
            TextButton("Next hotbar page", panel, center, new Vector2(115,-197), new Vector2(100, 85), HudActionKind.NextPage, "Слоты +");
            TextButton("Pin first hotbar page", panel, center, new Vector2(229,-197), new Vector2(108, 85), HudActionKind.SetFirst, "Закрепить");
            hud.catalogPanel.SetActive(false);

            for (int i = 0; i < 4; i++)
                TextButton("Diagnostic class " + (i+1), safe, topLeft, new Vector2(101+i*126,-201),
                    new Vector2(118,90), HudActionKind.Class, SkillCatalog.ClassNames[i], i+1);
            TextButton("Diagnostic render scale", safe, topLeft, new Vector2(151,-307), new Vector2(220,93), HudActionKind.RenderScale, "3D 100/65%");
            TextButton("Diagnostic reset camera", safe, topLeft, new Vector2(386,-307), new Vector2(220,93), HudActionKind.ResetCamera, "Сброс камеры");
            hud.diagnosticsLabel = LabelAt("Diagnostics", safe, topLeft, new Vector2(400,-405), new Vector2(710,75), 28);
            hud.diagnosticsLabel.alignment = TextAnchor.MiddleLeft;
        }

        static GameObject Primitive(string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
        {
            var obj = GameObject.CreatePrimitive(type);
            obj.name = name;
            obj.transform.position = position;
            obj.transform.localScale = scale;
            obj.GetComponent<Renderer>().sharedMaterial = material;
            return obj;
        }

        static Material Material(string name, Color color)
        {
            string path = Root + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static RectTransform RectNode(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            return rect;
        }

        static Image Art(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string sprite)
        {
            var image = RectNode(name, parent, anchor, pos, size).gameObject.AddComponent<Image>();
            image.sprite = Sprite(sprite.Contains(":") ? sprite : "UIMain:" + sprite);
            image.color = image.sprite || string.IsNullOrEmpty(sprite) ? Color.white : Color.clear;
            image.raycastTarget = false;
            image.preserveAspect = true;
            return image;
        }

        static Image Icon(string name, Transform parent, Vector2 pos, Vector2 size, string sprite) =>
            Art(name, parent, new Vector2(.5f,.5f), pos, size, sprite);

        static RectTransform Button(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size,
            HudActionKind kind, string sprite, int index = 0)
        {
            var image = Art(name, parent, anchor, pos, size, sprite);
            image.raycastTarget = true;
            image.preserveAspect = false;
            var action = image.gameObject.AddComponent<HudAction>();
            action.kind = kind;
            action.index = index;
            return image.rectTransform;
        }

        static Text LabelAt(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, int textSize)
        {
            var label = RectNode(name, parent, anchor, pos, size).gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = textSize;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            var outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0, 0, 0, .8f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            return label;
        }

        static Text Label(string name, Transform parent, Vector2 pos, Vector2 size, int textSize) =>
            LabelAt(name, parent, new Vector2(.5f,.5f), pos, size, textSize);

        static Text TextButton(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size,
            HudActionKind kind, string title, int index = 0)
        {
            var control = Button(name, parent, anchor, pos, size, kind, "back_btn", index);
            var label = Label(name + " label", control, Vector2.zero, size, size.x <= 110 ? 20 : 26);
            label.text = title;
            return label;
        }

        public static void Build()
        {
            var android = NamedBuildTarget.Android;
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android ||
                PlayerSettings.GetScriptingBackend(android) != ScriptingImplementation.IL2CPP ||
                PlayerSettings.Android.targetArchitectures != AndroidArchitecture.ARM64)
                throw new BuildFailedException("Android ARM64/IL2CPP is required.");
            if (!File.Exists(ScenePath)) throw new BuildFailedException("Generate the AL-05 scene first.");
            string priorId = PlayerSettings.GetApplicationIdentifier(android);
            bool priorBundle = EditorUserBuildSettings.buildAppBundle;
            try
            {
                PlayerSettings.SetApplicationIdentifier(android, "com.lunex.ashes.al05");
                EditorUserBuildSettings.buildAppBundle = false;
                Debug.Log($"AL-05 Android {PlayerSettings.Android.targetArchitectures} {PlayerSettings.GetScriptingBackend(android)}");
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    target = BuildTarget.Android,
                    scenes = new[] { ScenePath },
                    locationPathName = Path.GetFullPath(Output + "Lunex-AL-05.apk"),
                    options = BuildOptions.Development
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException($"AL-05 {report.summary.result}. Errors: {report.summary.totalErrors}.");
            }
            finally
            {
                PlayerSettings.SetApplicationIdentifier(android, priorId);
                EditorUserBuildSettings.buildAppBundle = priorBundle;
                AssetDatabase.SaveAssets();
            }
        }
    }
}
