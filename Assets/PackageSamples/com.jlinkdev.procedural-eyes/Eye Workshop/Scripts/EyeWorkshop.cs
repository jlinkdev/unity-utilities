using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace JLink.Eyes.Workshop
{
    [DisallowMultipleComponent]
    public sealed partial class EyeWorkshop : MonoBehaviour
    {
        [SerializeField] Camera view;
        [SerializeField] Light studioLight;
        [SerializeField] EyeController controller;
        [SerializeField] Transform bead;
        [SerializeField] UIDocument document;
        [SerializeField] StyleSheet layout, studioStyle, identityStyle;
        [SerializeField] VisualTreeAsset identity, sliderTemplate, shelfTemplate;
        [SerializeField] Texture2D[] presetPreviews;

        [Serializable]
        sealed class Session
        {
            public EyeSettings design = EyeSettings.Preset(EyeSpecies.Human);
            public int count = 2;
            public float spacing = 1.15f;
            public bool track = true, roam = true;
            public float targetDepth = 1.95f;
            public Vector2 targetXY = new Vector2(-1.04f, .61f);
            public float turnSpeed = 120, smoothing = .08f, horizontal = 65, vertical = 45;
            public EyePupilMode pupilMode = EyePupilMode.Manual;
            public float dilation = .48f, brightness = .65f, responseSpeed = 1.6f;
        }

        readonly List<ProceduralEye> eyes = new List<ProceduralEye>();
        readonly List<string> undo = new List<string>(), redo = new List<string>();
        readonly List<EyeSettings> copies = new List<EyeSettings>();
        readonly Vector3[] trail = new Vector3[12];
        Session state = new Session();
        MaterialPropertyBlock beadProperties;
        Renderer beadRenderer;
        float yaw, pitch, zoom = 1, fittedSize = .96f, roamTime, trailTime;
        int trailCount;
        bool guides = true, dimLight, focus;
        float studioIntensity;
        string gesture;
        bool gestureChanged;
        enum Drag { None, Bead, Orbit }
        Drag dragging;
        int dragPointer = -1;
        Vector2 lastPointer;
        Vector3 dragOffset, dragPlanePoint;

        void Start()
        {
            eyes.AddRange(controller.GetComponentsInChildren<ProceduralEye>(true));
            studioIntensity = studioLight.intensity;
            beadRenderer = bead.GetComponent<Renderer>();
            beadProperties = new MaterialPropertyBlock();
            BuildInterface();
            ApplyAll();
            RefreshPanel();
        }

        void Update()
        {
            if (state.track && state.roam)
            {
                roamTime += Time.deltaTime;
                bead.localPosition = TargetPosition(roamTime);
            }
            if (state.track && guides)
            {
                if (!state.roam) trailTime += Time.deltaTime;
                if (!state.roam && trailTime >= .045f)
                {
                    trailTime = 0;
                    trailCount = Mathf.Min(trailCount + 1, trail.Length);
                    for (int i = trailCount - 1; i > 0; i--) trail[i] = trail[i-1];
                    trail[0] = bead.position;
                }
                overlay?.MarkDirtyRepaint();
            }
        }

        void ApplyAll()
        {
            ApplyDesign();
            ApplyGaze();
        }

        void ApplyDesign()
        {
            int needed = Mathf.Clamp(state.count, 1, 8);
            bool membershipChanged = activeCount != needed;
            while (eyes.Count < needed)
            {
                var go = new GameObject("Eye " + (eyes.Count + 1));
                go.transform.SetParent(controller.transform, false);
                eyes.Add(go.AddComponent<ProceduralEye>());
            }
            int columns = needed > 4 ? (needed + 1) / 2 : needed;
            for (int i = 0; i < eyes.Count; i++)
            {
                var eye = eyes[i];
                eye.gameObject.SetActive(i < needed);
                if (i >= needed) continue;
                int row = i / columns, col = i % columns;
                int inRow = Mathf.Min(columns, needed - row * columns);
                float offset = (col - (inRow - 1) * .5f) * state.spacing;
                eye.transform.localPosition = new Vector3(-offset, needed <= 4 ? 0 : (.5f - row) * state.spacing, 0);
                eye.Apply(state.design, i);
            }
            if (membershipChanged)
            {
                activeCount = needed;
                controller.SetEyes(eyes.GetRange(0, needed).ToArray());
            }
            RefreshCamera();
        }

        int activeCount;
        void ApplyGaze()
        {
            controller.trackingSpeed = state.turnSpeed;
            controller.smoothing = state.smoothing;
            controller.horizontalLimit = state.horizontal;
            controller.verticalLimit = state.vertical;
            controller.pupilMode = state.pupilMode;
            controller.manualDilation = state.dilation;
            controller.brightness = state.brightness;
            controller.pupilResponseSpeed = state.responseSpeed;
            bead.gameObject.SetActive(state.track);
            bead.localPosition = TargetPosition(roamTime);
            if (state.track) controller.SetTarget(bead);
            else controller.ClearTarget();
            beadRenderer.GetPropertyBlock(beadProperties);
            beadProperties.SetFloat("_Brightness", state.brightness);
            beadRenderer.SetPropertyBlock(beadProperties);
            overlay.MarkDirtyRepaint();
        }

        Vector3 TargetPosition(float time)
        {
            Vector2 xy = state.targetXY;
            if (state.roam)
            {
                xy.x = xy.x * Mathf.Cos(time * .57f) + .29f * Mathf.Sin(time * .79f);
                xy.y = xy.y * Mathf.Cos(time * .78f) + .3f * Mathf.Sin(time * .49f);
            }
            return new Vector3(xy.x, xy.y, state.targetDepth);
        }

        void RefreshCamera(bool measureFit = true)
        {
            if (viewport == null || root.layout.width < 1 || root.layout.height < 1) return;
            Rect bounds = viewport.worldBound;
            if (!(bounds.width > 1 && bounds.height > 1)) return;
            Rect full = root.worldBound;
            view.rect = new Rect((bounds.xMin - full.xMin) / full.width,
                (full.yMax - bounds.yMax) / full.height, bounds.width / full.width, bounds.height / full.height);
            var orbit = Quaternion.Euler(pitch, yaw, 0);
            view.transform.position = orbit * new Vector3(0, 0, 8);
            view.transform.rotation = Quaternion.LookRotation(-view.transform.position, orbit * Vector3.up);
            if (measureFit)
            {
                // Fit the group from the current angle, including a row projected vertically by an orbit.
                float radius = state.design.size * .5f * Mathf.Max(state.design.width,
                    state.design.height, state.design.depth * (1 + .16f * state.design.corneaBulge));
                float halfWidth = radius, halfHeight = radius;
                for (int i = 0; i < activeCount; i++)
                {
                    Vector3 center = view.transform.InverseTransformPoint(eyes[i].transform.position);
                    halfWidth = Mathf.Max(halfWidth, Mathf.Abs(center.x) + radius);
                    halfHeight = Mathf.Max(halfHeight, Mathf.Abs(center.y) + radius);
                }
                float aspect = bounds.width / bounds.height;
                fittedSize = Mathf.Max(.96f, halfHeight * 1.38f, (halfWidth + .38f) / aspect);
            }
            view.orthographicSize = zoom * fittedSize;
            view.transform.position += view.transform.up * (.16f * view.orthographicSize);
            overlay?.MarkDirtyRepaint();
        }

        void SetRoam(bool value)
        {
            if (state.roam == value) return;
            state.targetXY = new Vector2(bead.localPosition.x, bead.localPosition.y);
            state.roam = value;
            roamTime = 0;
            trailCount = 0;
            trailTime = 0;
        }

        void BindViewport()
        {
            root.RegisterCallback<GeometryChangedEvent>(e =>
                root.EnableInClassList("stacked-view", e.newRect.width < 500 && e.newRect.height > e.newRect.width));
            viewport.RegisterCallback<GeometryChangedEvent>(e => {
                root.EnableInClassList("compact-stage", e.newRect.width < 420);
                root.EnableInClassList("narrow-view", e.newRect.width < 275);
                RefreshCamera();
            });
            viewport.RegisterCallback<WheelEvent>(e => {
                zoom = Mathf.Clamp(zoom * Mathf.Exp(e.delta.y * .04f), .3f, 3.5f);
                RefreshCamera(false);
                e.StopPropagation();
            });
            viewport.RegisterCallback<PointerDownEvent>(e => {
                if (e.target != viewport && e.target != overlay || dragPointer != -1) return;
                Vector2 point = viewport.WorldToLocal(e.position);
                bool grab = state.track && (Vector2.Distance(point, Project(bead.position)) < 23 || e.shiftKey);
                if (e.button != 0 && e.button != 1) return;
                dragging = grab && e.button == 0 ? Drag.Bead : Drag.Orbit;
                if (dragging == Drag.Bead)
                {
                    BeginGesture();
                    dragPlanePoint = bead.position;
                    SetRoam(false);
                    dragOffset = e.shiftKey ? Vector3.zero : bead.position - PointOnPlane(point);
                    MoveBead(point);
                    syncRoam?.Invoke();
                }
                lastPointer = point;
                dragPointer = e.pointerId;
                viewport.CapturePointer(e.pointerId);
                e.StopPropagation();
            });
            viewport.RegisterCallback<PointerMoveEvent>(e => {
                if (e.pointerId != dragPointer) return;
                Vector2 point = viewport.WorldToLocal(e.position);
                if (dragging == Drag.Bead) MoveBead(point);
                if (dragging == Drag.Orbit)
                {
                    Vector2 delta = point - lastPointer;
                    yaw += delta.x * .28f;
                    pitch = Mathf.Clamp(pitch + delta.y * .28f, -75, 75);
                    RefreshCamera(false);
                }
                lastPointer = point;
            });
            viewport.RegisterCallback<PointerUpEvent>(e => {
                if (dragPointer != e.pointerId) return;
                viewport.ReleasePointer(e.pointerId);
                EndDrag();
            });
            viewport.RegisterCallback<PointerCaptureOutEvent>(e => { if (e.pointerId == dragPointer) EndDrag(); });
        }

        void EndDrag()
        {
            if (dragging == Drag.Bead) EndGesture();
            dragging = Drag.None;
            dragPointer = -1;
        }

        Vector3 PointOnPlane(Vector2 point)
        {
            point.x = Mathf.Clamp(point.x, 6, viewport.layout.width - 6);
            point.y = Mathf.Clamp(point.y, 6, viewport.layout.height - 6);
            var ray = view.ViewportPointToRay(new Vector3(point.x / viewport.layout.width, 1 - point.y / viewport.layout.height, 0));
            var plane = new Plane(view.transform.forward, dragPlanePoint);
            return plane.Raycast(ray, out float distance) ? ray.GetPoint(distance) : bead.position;
        }

        void MoveBead(Vector2 point)
        {
            Vector3 world = PointOnPlane(point) + dragOffset;
            Vector3 local = bead.parent.InverseTransformPoint(world);
            state.targetXY = new Vector2(local.x, local.y);
            state.targetDepth = Mathf.Clamp(local.z, .25f, 5);
            bead.localPosition = new Vector3(local.x, local.y, state.targetDepth);
            gestureChanged = true;
            syncDepth?.Invoke();
        }

        Vector2 Project(Vector3 point)
        {
            Vector3 screen = view.WorldToViewportPoint(point);
            return new Vector2(screen.x * viewport.layout.width, (1 - screen.y) * viewport.layout.height);
        }

        void DrawGuide(MeshGenerationContext context)
        {
            if (!guides || !state.track || view.WorldToViewportPoint(bead.position).z <= 0) return;
            var painter = context.painter2D;
            Vector2 beadScreen = Project(bead.position);
            int count = state.roam ? Mathf.Min(trail.Length, Mathf.FloorToInt(roamTime / .045f)) : trailCount;
            for (int i = count - 1; i >= 0; i--)
            {
                // The roaming path is continuous even when frames arrive several trail intervals apart.
                Vector3 sample = state.roam ? bead.parent.TransformPoint(TargetPosition(roamTime - (i + 1) * .045f)) : trail[i];
                Vector2 screen = Project(sample);
                if ((screen - beadScreen).sqrMagnitude < 10f * 10f) continue;
                float strength = 1f - i / (float)trail.Length;
                painter.fillColor = new Color(1, .64f, .22f, strength * .75f);
                painter.BeginPath();
                painter.Arc(screen, .6f + strength * .85f, 0, 360);
                painter.Fill();
            }
        }

        void BeginGesture()
        {
            if (gesture != null) return;
            gesture = JsonUtility.ToJson(state);
            gestureChanged = false;
        }

        void EndGesture()
        {
            if (gesture != null && gestureChanged && gesture != JsonUtility.ToJson(state))
                PushUndo(gesture);
            gesture = null;
            gestureChanged = false;
        }

        void Edit(Action change, Action apply)
        {
            bool standalone = gesture == null;
            if (standalone) BeginGesture();
            change();
            gestureChanged = true;
            apply?.Invoke();
            if (standalone) EndGesture();
        }

        void PushUndo(string before)
        {
            if (undo.Count >= 80) undo.RemoveAt(0);
            undo.Add(before);
            redo.Clear();
            UpdateHistoryButtons();
        }

        void Restore(List<string> source, List<string> destination)
        {
            EndGesture();
            if (source.Count == 0) return;
            destination.Add(JsonUtility.ToJson(state));
            int last = source.Count - 1;
            Session restored = JsonUtility.FromJson<Session>(source[last]);
            source.RemoveAt(last);
            if (state.roam != restored.roam || state.targetXY != restored.targetXY)
                roamTime = 0;
            if (state.track != restored.track || state.roam != restored.roam ||
                state.targetXY != restored.targetXY || state.targetDepth != restored.targetDepth)
                trailCount = 0;
            state = restored;
            ApplyAll();
            RefreshPanel();
        }
    }
}
