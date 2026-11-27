using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Lunex.AL05.Editor
{
    public static class AL05Checks
    {
        const string Output = "Builds/AL-05/";
        static readonly List<string> Rows = new();
        static int failures;

        public static void GenerateAndRun()
        {
            AL05SceneBuilder.Generate();
            Run();
        }

        public static void RunAndBuild()
        {
            Run();
            EditorSceneManager.OpenScene("Assets/AL05/CoastalDiagnostics.unity");
            AL05SceneBuilder.Build();
        }

        public static void Run()
        {
            Rows.Clear();
            failures = 0;
            Rows.Add("id,scenario,result,evidence");
            EditorSceneManager.OpenScene("Assets/AL05/CoastalDiagnostics.unity");
            var hud = Object.FindFirstObjectByType<CoastHud>();
            var rig = hud.cameraRig;
            var player = hud.diagnostic;
            var input = Object.FindFirstObjectByType<CoastInput>();
            var liveTargets = Object.FindObjectsByType<DiagnosticTarget>(FindObjectsSortMode.None);
            QualitySettings.SetQualityLevel(0, true);
            hud.SelectClass(1);
            Physics.SyncTransforms();

            Check("CAM-01", "Coastal start pose", () =>
            {
                rig.ResetProfile();
                Vector3 expectedFocus = player.transform.position + Vector3.up;
                Vector3 delta = rig.transform.position - expectedFocus;
                Require(Near(delta.y, 8 * 12.5f / 11), "rise");
                Require(Near(new Vector2(delta.x, delta.z).magnitude, 12.5f), "horizontal distance");
                Require(Near(rig.transform.eulerAngles.x, 36.0274f), "pitch");
                Require(Near(rig.transform.eulerAngles.y, 50), "yaw");
                Require(Near(rig.View.fieldOfView, 40) && Near(rig.View.nearClipPlane, 1) &&
                    Near(rig.View.farClipPlane, 130) && !rig.View.orthographic && rig.View.rect == new Rect(0, 0, 1, 1), "optics");
                Vector3 feet = rig.View.WorldToViewportPoint(player.transform.position);
                Require(Near(feet.x, .5f) && Mathf.Abs(1 - feet.y - .58f) < .04f, "M00 framing");
                return $"yaw={rig.Yaw:F2}, pitch={rig.transform.eulerAngles.x:F2}, feet from top={1-feet.y:P1}";
            });
            Check("CAM-02", "Hard clamp and reset", () =>
            {
                rig.Pinch(1000); Require(Near(rig.Distance, 5), "minimum zoom");
                rig.Pinch(-1000); Require(Near(rig.Distance, 12.5f), "maximum zoom");
                rig.Swipe(1000, false); Require(Near(rig.HeightCoefficient, 3), "minimum coefficient");
                rig.Swipe(-1000, false); Require(Near(rig.HeightCoefficient, 15), "maximum coefficient");
                rig.Swipe(-244, true); Require(Near(rig.Yaw, 349), "wrap");
                rig.ResetProfile(); return "distance 5..12.5, height coefficient 3..15, yaw wraps";
            });

            Vector2Int[] sizes = { new(2240, 1260), new(2730, 1260), new(2800, 1260), new(2750, 1260) };
            foreach (Vector2Int size in sizes)
            foreach (bool reversed in new[] { false, true })
            {
                int left = reversed ? 18 : 124, right = reversed ? 124 : 18;
                Rect area = new(left, 42, size.x - left - right, size.y - 65);
                Check($"HUD-{size.x}-{(reversed ? 'R' : 'L')}", "Landscape aspect and asymmetric safe area", () =>
                {
                    hud.Layout.Apply(size.x, size.y, area);
                    hud.ApplyDensity(420);
                    hud.catalogPanel.SetActive(false);
                    hud.mapPanel.SetActive(false);
                    Canvas.ForceUpdateCanvases();
                    var combat = hud.combatCluster.GetComponentsInChildren<HudAction>();
                    foreach (var button in combat)
                        Require(Bounds(button, hud.Layout.SafeRoot).width * hud.Layout.Scale >= 125.9f, "combat hitbox below 48dp at 420dpi");
                    var controls = hud.GetComponentsInChildren<HudAction>()
                        .Where(action => action.kind != HudActionKind.Block).Select(action => Bounds(action, hud.Layout.SafeRoot)).ToArray();
                    foreach (Rect rect in controls)
                    {
                        Require(rect.xMin >= -.1f && rect.yMin >= -.1f &&
                            rect.xMax <= hud.Layout.SafeRoot.rect.width + .1f &&
                            rect.yMax <= hud.Layout.SafeRoot.rect.height + .1f, "control outside safe area");
                    }
                    for (int i = 0; i < controls.Length; i++)
                    for (int j = i + 1; j < controls.Length; j++)
                        Require(!controls[i].Overlaps(controls[j]), $"overlap {i}/{j}");
                    Require(Near(hud.Layout.Scale, Mathf.Min(area.width / 2240, area.height / 1260)), "scale");
                    return $"{size}, safe={area}, controls={controls.Length}";
                });
            }

            hud.Layout.Apply(Screen.width, Screen.height, new Rect(0, 0, Screen.width, Screen.height));
            hud.ApplyDensity(0);
            Canvas.ForceUpdateCanvases();
            float factor = hud.Layout.Scale;
            Vector2 stick = new Vector2(215, 210) * factor;
            HudAction skill = Find(hud, HudActionKind.Skill, 0);
            Vector2 cast = RectTransformUtility.WorldToScreenPoint(null, skill.transform.position);
            Vector2 free = new(Screen.width * .50f, Screen.height * .40f);

            Check("IN-01", "Independent joystick and skill pointers", () =>
            {
                Require(hud.Hit(cast) == skill, $"skill hit at {cast}, screen {Screen.width}x{Screen.height}");
                int count = player.CombatCommands;
                float yaw = rig.Yaw, zoom = rig.Distance;
                input.Feed(11, TouchPhase.Began, stick, 0);
                input.Feed(11, TouchPhase.Moved, stick + Vector2.right * (65 * factor), .1f);
                Require(player.MoveDirection.sqrMagnitude > .9f, "active movement");
                Vector3 expected = Quaternion.Euler(0, 50, 0) * Vector3.right;
                Require(Vector3.Dot(expected, player.MoveDirection) > .99f, "camera-relative movement");
                input.Feed(29, TouchPhase.Began, cast, .12f);
                input.Feed(29, TouchPhase.Ended, cast, .15f);
                input.Feed(29, TouchPhase.Ended, cast, .16f);
                Require(player.CombatCommands == count + 1 && player.MoveDirection != Vector3.zero, "single skill while holding move");
                Require(Near(yaw, rig.Yaw) && Near(zoom, rig.Distance), "HUD isolated from camera");
                input.Feed(11, TouchPhase.Ended, stick, .2f);
                Require(player.MoveDirection == Vector3.zero, "joystick released");
                return player.LastCommand;
            });
            Check("IN-02", "Cancellation, stale events, HUD release outside", () =>
            {
                input.CancelAll();
                int count = player.CombatCommands;
                input.Feed(11, TouchPhase.Began, stick, 0);
                input.Feed(11, TouchPhase.Moved, stick + Vector2.up * (65 * factor), .05f);
                input.Feed(29, TouchPhase.Began, cast, .07f);
                input.Feed(11, TouchPhase.Ended, stick, .09f);
                input.Feed(29, TouchPhase.Ended, free, .10f);
                Require(player.MoveDirection == Vector3.zero && player.CombatCommands == count, "release outside");
                input.Feed(11, TouchPhase.Began, stick, 1);
                input.Feed(11, TouchPhase.Moved, stick + Vector2.right * (65 * factor), 1.05f);
                input.Feed(29, TouchPhase.Began, cast, 1.07f);
                input.Feed(29, TouchPhase.Canceled, cast, 1.08f);
                input.Feed(11, TouchPhase.Moved, stick + Vector2.right * (75 * factor), 1.09f);
                input.Feed(29, TouchPhase.Ended, cast, 1.10f);
                Require(player.MoveDirection == Vector3.zero && player.CombatCommands == count, "canceled/stale events");
                return "movement zero, no extra combat command";
            });
            Check("IN-EDGE", "Stationary touch on clamped joystick edge", () =>
            {
                Vector2 edge = new Vector2(44, 44) * factor;
                input.Feed(41, TouchPhase.Began, edge, 0);
                input.Feed(41, TouchPhase.Stationary, edge, .03f);
                Require(player.MoveDirection == Vector3.zero, "touch drifted without motion");
                input.Feed(41, TouchPhase.Moved, edge + Vector2.up * (35 * factor), .09f);
                Require(player.MoveDirection != Vector3.zero, "drag at edge did not move");
                Require(!player.Submit(new PlayerCommand(CommandKind.SetAuto, id: 1)), "auto started during manual motion");
                input.Feed(41, TouchPhase.Ended, edge, .15f);
                Require(player.MoveDirection == Vector3.zero, "edge release");
                return "zero drift; deliberate drag accepted; auto excluded until release";
            });
            Check("IN-03", "Swipe and pinch ownership", () =>
            {
                Require(hud.Hit(free) == null, "free screen position");
                rig.ResetProfile();
                input.Feed(1, TouchPhase.Began, free, 0);
                input.Feed(1, TouchPhase.Moved, free + new Vector2(40, 10) * factor, .1f);
                input.Feed(1, TouchPhase.Moved, free + new Vector2(40, 90) * factor, .12f);
                input.Feed(1, TouchPhase.Ended, free, .15f);
                Require(Near(rig.Yaw, 60) && Near(rig.HeightCoefficient, 8), "dominant axis locked");
                input.Feed(1, TouchPhase.Began, free, 1);
                input.Feed(2, TouchPhase.Began, free + Vector2.right * (70 * factor), 1.01f);
                input.Feed(2, TouchPhase.Moved, free + Vector2.right * (110 * factor), 1.05f);
                Require(Near(rig.Distance, 10.5f), "pinch change");
                input.Feed(3, TouchPhase.Began, free - Vector2.right * (75 * factor), 1.06f);
                input.Feed(3, TouchPhase.Moved, free - Vector2.right * (95 * factor), 1.07f);
                Require(Near(rig.Distance, 10.5f), "third pointer excluded");
                input.Feed(2, TouchPhase.Ended, free, 1.12f);
                string command = player.LastCommand;
                input.Feed(1, TouchPhase.Ended, free, 1.15f);
                input.Feed(3, TouchPhase.Ended, free, 1.17f);
                Require(player.LastCommand == command, "no ghost world tap");
                rig.ResetProfile();
                return "swipe +10 degrees; pinch 12.5 to 10.5";
            });
            Check("NAV-01", "NavMesh route and auto cancellation", () =>
            {
                Call(player, "OnEnable");
                try
                {
                    Require(player.Submit(new PlayerCommand(CommandKind.SetAuto, id: 1)), "auto on");
                    Require(player.Submit(new PlayerCommand(CommandKind.MoveTo, player.transform.position + Vector3.forward * 4)), "valid NavMesh route");
                    Require(!player.AutoEnabled, "manual move canceled auto");
                    Require(!player.Submit(new PlayerCommand(CommandKind.MoveTo, player.transform.position + Vector3.forward * 200)), "reject outside NavMesh");
                    return "accepted valid route; rejected outside point";
                }
                finally { Call(player, "OnDisable"); }
            });
            Check("TARGET-01", "World target tap, cycle and loss", () =>
            {
                Vector2 target = rig.View.WorldToScreenPoint(liveTargets[1].transform.position);
                Require(hud.Hit(target) == null, "target free on screen");
                input.Feed(3, TouchPhase.Began, target, 0);
                input.Feed(3, TouchPhase.Ended, target, .08f);
                Require(player.SelectedTargetId == liveTargets[1].Id, "target tap");
                int first = player.SelectedTargetId;
                Require(player.Submit(new PlayerCommand(CommandKind.CycleTarget)) && player.SelectedTargetId != first, "stable cycle");
                player.Selected.gameObject.SetActive(false);
                Call(player, "Update");
                Require(player.SelectedTargetId == 0, "lost selection");
                foreach (var view in liveTargets) view.gameObject.SetActive(true);
                return "tap selected stable ID; cycle changed ID; inactive target cleared";
            });
            Check("CAT-01", "Four classes and hotbar page fixture", () =>
            {
                SkillEntry[] current = hud.catalog.entries;
                try
                {
                    for (int id = 1; id <= 4; id++)
                    {
                        hud.SelectClass(id);
                        Require(hud.catalog.ForClass(id).Count == 16 && hud.PageCount == 1, "snapshot class " + id);
                        Require(hud.catalog.ForClass(id).All(entry => entry.icon), "original icons class " + id);
                    }
                    hud.catalog.entries = current.Concat(Enumerable.Range(1, 5).Select(i =>
                        new SkillEntry { id = 900000 + i, classId = 1, hotbar = true, name = "Fixture" })).ToArray();
                    hud.SelectClass(1);
                    Require(hud.PageCount == 3, "arbitrary hotbar size");
                    hud.SetPage(2); Require(hud.Page == 2, "direct page");
                    hud.Invoke(Find(hud, HudActionKind.SetFirst)); hud.SetPage(1);
                    hud.Invoke(Find(hud, HudActionKind.QuickPage)); Require(hud.Page == 2, "pinned");
                    hud.Invoke(Find(hud, HudActionKind.QuickPage)); Require(hud.Page == 1, "restore previous");
                    hud.SetCatalogPage(1); Require(hud.catalogLabel.text.Contains("2/"), "catalog paging");
                    hud.SetCatalogPage(4);
                    hud.Invoke(Find(hud, HudActionKind.JumpToSkillPage, 0));
                    Require(hud.Page == 2, "catalog direct jump to hotbar page");
                    return "64 source records; synthetic fixture verifies 3 pages, pin, direct jump and quick switch";
                }
                finally { hud.catalog.entries = current; hud.SelectClass(1); }
            });
            Check("RENDER-01", "URP render scale keeps HUD layout stable", () =>
            {
                var area = new Rect(124, 42, 2608, 1195);
                hud.Layout.Apply(2750, 1260, area);
                Rect before = Bounds(skill, hud.Layout.SafeRoot);
                float beforeScale = hud.Layout.Canvas.scaleFactor;
                Require(hud.ToggleRenderScale(), "active URP asset");
                try
                {
                    Require(hud.Layout.SafeRect == area && Near(hud.Layout.Canvas.scaleFactor, beforeScale) &&
                        before == Bounds(skill, hud.Layout.SafeRoot), "HUD shifted when 3D changed");
                    return "actual URP asset renderScale changed; HUD positions identical";
                }
                finally { Call(hud, "OnDisable"); }
            });

            foreach (Vector2Int size in sizes)
                Check($"PNG-{size.x}", "Control screenshot", () => Capture(hud, size));
            File.WriteAllLines(Output + "automated-tests.csv", Rows, new System.Text.UTF8Encoding(true));
            if (failures > 0) throw new BuildFailedException($"{failures} AL-05 checks failed.");
        }

        static string Capture(CoastHud hud, Vector2Int size)
        {
            Require(SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null, "graphics device unavailable");
            var rig = hud.cameraRig;
            rig.ResetProfile();
            Camera camera = rig.View;
            Canvas canvas = hud.Layout.Canvas;
            var target = new RenderTexture(size.x, size.y, 24, RenderTextureFormat.ARGB32);
            var old = RenderTexture.active;
            var pixels = new Texture2D(size.x, size.y, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 2;
                hud.Layout.Apply(size.x, size.y, new Rect(124, 42, size.x - 142, size.y - 65));
                hud.ApplyDensity(420);
                hud.RefreshVisuals();
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0);
                pixels.Apply();
                string path = Output + $"AL05-{size.x}x{size.y}.png";
                File.WriteAllBytes(path, pixels.EncodeToPNG());
                return path;
            }
            finally
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.worldCamera = null;
                camera.targetTexture = null;
                RenderTexture.active = old;
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(pixels);
            }
        }

        static HudAction Find(CoastHud hud, HudActionKind kind, int index = 0) =>
            hud.GetComponentsInChildren<HudAction>(true).First(action => action.kind == kind && action.index == index);

        static Rect Bounds(HudAction action, RectTransform root)
        {
            var corners = new Vector3[4];
            ((RectTransform)action.transform).GetWorldCorners(corners);
            Vector2 first = root.InverseTransformPoint(corners[0]);
            Vector2 last = root.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(first.x, first.y, last.x, last.y);
        }

        static void Call(object target, string method) =>
            target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);

        static bool Near(float actual, float expected) => Mathf.Abs(actual - expected) < .015f;
        static void Require(bool condition, string detail) { if (!condition) throw new InvalidOperationException(detail); }
        static string Quote(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";
        static void Check(string id, string scenario, Func<string> verify)
        {
            try
            {
                string evidence = verify();
                Rows.Add($"{id},{Quote(scenario)},PASS,{Quote(evidence)}");
                Debug.Log($"AL-05 {id} PASS {evidence}");
            }
            catch (Exception error)
            {
                failures++;
                Rows.Add($"{id},{Quote(scenario)},FAIL,{Quote(error.GetBaseException().Message)}");
                Debug.LogError($"AL-05 {id} FAIL {error}");
            }
        }
    }
}
