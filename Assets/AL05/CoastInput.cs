using System.Collections.Generic;
using UnityEngine;

namespace Lunex.AL05
{
    public sealed class CoastInput : MonoBehaviour
    {
        enum Owner { Hud, Joystick, World, Horizontal, Vertical, Pinch, Suppressed }

        sealed class Pointer
        {
            public Owner owner;
            public Vector2 start, position;
            public float began;
            public HudAction action;
            public int revision;
        }

        [SerializeField] CoastCamera cameraRig;
        [SerializeField] CoastHud hud;
        [SerializeField] MonoBehaviour commandReceiver;
        [SerializeField] LayerMask ground = 1, targets = 1 << 8;
        readonly Dictionary<int, Pointer> pointers = new();
        int? joystick, pinchA, pinchB;
        Vector2 joyCenter;
        float pinchDistance;
        ScreenOrientation orientation;
        Vector2Int resolution;
        IPlayerCommands Commands => (IPlayerCommands)commandReceiver;

        public void Bind(CoastCamera rig, CoastHud view, MonoBehaviour receiver)
        {
            cameraRig = rig;
            hud = view;
            commandReceiver = receiver;
        }

        void Update()
        {
            var size = new Vector2Int(Screen.width, Screen.height);
            bool changed = hud.Layout.Refresh();
            if (changed || orientation != Screen.orientation || resolution != size)
            {
                CancelAll();
                hud.ApplyDensity(Screen.dpi);
                orientation = Screen.orientation;
                resolution = size;
            }
            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                    if (Input.GetTouch(i).phase == TouchPhase.Canceled) { CancelAll(); return; }
                for (int i = 0; i < Input.touchCount; i++)
                {
                    Touch touch = Input.GetTouch(i);
                    Feed(touch.fingerId, touch.phase, touch.position, Time.unscaledTime);
                }
                return;
            }
#if UNITY_EDITOR || UNITY_STANDALONE
            Vector2 mouse = Input.mousePosition;
            if (Input.GetMouseButtonDown(0)) Feed(-1, TouchPhase.Began, mouse, Time.unscaledTime);
            else if (Input.GetMouseButtonUp(0)) Feed(-1, TouchPhase.Ended, mouse, Time.unscaledTime);
            else if (Input.GetMouseButton(0)) Feed(-1, TouchPhase.Moved, mouse, Time.unscaledTime);
#endif
        }

        void OnApplicationFocus(bool focused) { if (!focused) CancelAll(); }
        void OnApplicationPause(bool paused) { if (paused) CancelAll(); }
        void OnDisable() { if (hud) CancelAll(); }

        public void CancelAll()
        {
            if (pointers.Count > 0 && Debug.isDebugBuild) Debug.Log($"AL-05 cancel {pointers.Count} capture(s)");
            if (joystick.HasValue && commandReceiver) SendMove(Vector2.zero);
            joystick = pinchA = pinchB = null;
            pointers.Clear();
            if (hud) hud.ShowJoystick(null, Vector2.zero);
        }

        public void Feed(int id, TouchPhase phase, Vector2 position, float now)
        {
            if (phase == TouchPhase.Canceled) { CancelAll(); return; }
            if (phase == TouchPhase.Began) { Begin(id, position, now); return; }
            if (!pointers.TryGetValue(id, out Pointer pointer)) return;
            if (phase == TouchPhase.Ended) { End(id, pointer, position, now); return; }
            if (phase != TouchPhase.Moved && phase != TouchPhase.Stationary) return;
            Vector2 delta = (position - pointer.position) / hud.Layout.Scale;
            pointer.position = position;
            switch (pointer.owner)
            {
                case Owner.Joystick:
                    Vector2 displacement = Vector2.ClampMagnitude((position - pointer.start) / hud.Layout.Scale, 88);
                    hud.ShowJoystick(joyCenter, displacement);
                    SendMove(displacement.sqrMagnitude > 88 * 88 * .12f * .12f ? displacement.normalized : Vector2.zero);
                    break;
                case Owner.Pinch:
                    float spread = Spread();
                    cameraRig.Pinch(spread - pinchDistance);
                    pinchDistance = spread;
                    break;
                case Owner.World:
                    Vector2 travel = (position - pointer.start) / hud.Layout.Scale;
                    if (travel.sqrMagnitude < 256) break;
                    pointer.owner = Mathf.Abs(travel.x) >= Mathf.Abs(travel.y) ? Owner.Horizontal : Owner.Vertical;
                    cameraRig.Swipe(pointer.owner == Owner.Horizontal ? travel.x : travel.y, pointer.owner == Owner.Horizontal);
                    break;
                case Owner.Horizontal: cameraRig.Swipe(delta.x, true); break;
                case Owner.Vertical: cameraRig.Swipe(delta.y, false); break;
            }
        }

        void Begin(int id, Vector2 position, float now)
        {
            if (pointers.ContainsKey(id)) return;
            HudAction action = hud.Hit(position);
            var pointer = new Pointer { position = position, start = position, began = now, action = action, revision = hud.Revision, owner = Owner.World };
            if (action) pointer.owner = Owner.Hud;
            else if (HudLayout.JoyZone(hud.Layout.SafeRect, hud.Layout.Scale).Contains(position))
            {
                pointer.owner = Owner.Suppressed;
                if (!joystick.HasValue)
                {
                    pointer.owner = Owner.Joystick;
                    joystick = id;
                    Rect safe = hud.Layout.SafeRect;
                    float edge = 110 * hud.Layout.Scale;
                    joyCenter = new Vector2(Mathf.Clamp(position.x, safe.xMin + edge, safe.xMax - edge),
                        Mathf.Clamp(position.y, safe.yMin + edge, safe.yMax - edge));
                    hud.ShowJoystick(joyCenter, Vector2.zero);
                }
            }
            else if (!hud.Layout.SafeRect.Contains(position) || pinchA.HasValue) pointer.owner = Owner.Suppressed;
            else
            {
                foreach (var pair in pointers)
                {
                    if (pair.Value.owner != Owner.World && pair.Value.owner != Owner.Horizontal && pair.Value.owner != Owner.Vertical) continue;
                    pair.Value.owner = pointer.owner = Owner.Pinch;
                    pinchA = pair.Key;
                    pinchB = id;
                    break;
                }
            }
            pointers.Add(id, pointer);
            LogCapture(id, pointer.owner, "begin");
            if (pointer.owner == Owner.Pinch) pinchDistance = Spread();
        }

        float Spread() => Vector2.Distance(pointers[pinchA.Value].position, pointers[pinchB.Value].position) / hud.Layout.Scale;

        void End(int id, Pointer pointer, Vector2 position, float now)
        {
            pointers.Remove(id);
            LogCapture(id, pointer.owner, "end");
            if (pointer.owner == Owner.Joystick)
            {
                joystick = null;
                SendMove(Vector2.zero);
                hud.ShowJoystick(null, Vector2.zero);
            }
            else if (pointer.owner == Owner.Pinch)
            {
                int other = pinchA.Value == id ? pinchB.Value : pinchA.Value;
                pointers[other].owner = Owner.Suppressed;
                pinchA = pinchB = null;
            }
            else if (pointer.owner == Owner.Hud && pointer.action && hud.Hit(position) == pointer.action)
                {
                bool rebindable = pointer.action.kind == HudActionKind.Skill || pointer.action.kind == HudActionKind.CatalogEntry || pointer.action.kind == HudActionKind.JumpToSkillPage;
                if (!rebindable || pointer.revision == hud.Revision) hud.Invoke(pointer.action);
            }
            else if (pointer.owner == Owner.World && now - pointer.began <= .30f &&
                ((position - pointer.start) / hud.Layout.Scale).sqrMagnitude < 256)
                WorldTap(position);
        }

        static void LogCapture(int id, Owner owner, string phase)
        {
            if (Debug.isDebugBuild) Debug.Log($"AL-05 pointer {id} {phase} {owner}");
        }

        void SendMove(Vector2 axes)
        {
            Vector3 forward = Quaternion.Euler(0, cameraRig.Yaw, 0) * Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Commands.Submit(new PlayerCommand(CommandKind.MoveVector, right * axes.x + forward * axes.y));
        }

        void WorldTap(Vector2 position)
        {
            Ray ray = cameraRig.View.ScreenPointToRay(position);
            if (Physics.Raycast(ray, out RaycastHit targetHit, 130, targets) &&
                targetHit.collider.GetComponentInParent<WorldTargetView>() is WorldTargetView target && target.Available)
            {
                if (!Physics.Raycast(ray, targetHit.distance, ground) &&
                    Commands.Submit(new PlayerCommand(CommandKind.SelectTarget, id: target.Id))) return;
            }
            if (!joystick.HasValue && Physics.Raycast(ray, out RaycastHit hit, 130, ground))
                Commands.Submit(new PlayerCommand(CommandKind.MoveTo, hit.point));
        }
    }
}
