using System;
using System.Collections.Generic;
using UnityEngine;

namespace JLink.Eyes
{
    public enum EyePupilMode { Manual, Distance, Brightness }

    /// <summary>Aims from the center of the group and applies one angular offset to all resting eye orientations.</summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("JLink/Procedural Eyes/Eye Controller")]
    public sealed class EyeController : MonoBehaviour
    {
        [SerializeField] ProceduralEye[] eyes = Array.Empty<ProceduralEye>();
        [SerializeField] Transform target;

        [Header("Gaze")]
        [Tooltip("Maximum angular speed in degrees per second.")]
        [Min(0f)] public float trackingSpeed = 360f;
        [Tooltip("Time constant in seconds. Zero removes smoothing.")]
        [Min(0f)] public float smoothing = 0.075f;
        [Range(0f, 180f)] public float horizontalLimit = 70f;
        [Range(0f, 90f)] public float verticalLimit = 50f;

        [Header("Pupil response")]
        public EyePupilMode pupilMode = EyePupilMode.Manual;
        [Range(0f, 1f)] public float manualDilation = 0.5f;
        [Tooltip("Light supplied by the caller, from dark (0) to bright (1).")]
        [Range(0f, 1f)] public float brightness = 0.5f;
        [Tooltip("Maps distance in world units from the group's center to normalized dilation.")]
        public AnimationCurve distanceResponse = AnimationCurve.EaseInOut(0f, 0.15f, 5f, 0.85f);
        [Tooltip("Maps supplied brightness to normalized dilation.")]
        public AnimationCurve brightnessResponse = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);
        [Tooltip("Maximum change in normalized dilation per second.")]
        [Min(0f)] public float pupilResponseSpeed = 3f;

        public float Dilation { get; private set; } = 0.5f;
        public int LinkedEyeCount => bindings.Count;

        struct Binding
        {
            public ProceduralEye eye;
            public Quaternion rest;
        }

        readonly List<Binding> bindings = new List<Binding>();
        bool refreshBindings = true;
        bool hasPointTarget;
        Vector3 pointTarget;
        Vector2 gazeAngles;
        Quaternion gazeOffset = Quaternion.identity;

        void OnEnable()
        {
            Dilation = Mathf.Clamp01(manualDilation);
            RefreshBindings();
        }

        void OnValidate() => refreshBindings = true;

        void OnDisable()
        {
            foreach (var binding in bindings)
                if (binding.eye) binding.eye.transform.localRotation = binding.rest;
            bindings.Clear();
            gazeAngles = Vector2.zero;
            gazeOffset = Quaternion.identity;
        }

        /// <summary>Retains the original rest pose of eyes that stay in the group.</summary>
        public void SetEyes(params ProceduralEye[] group)
        {
            eyes = group == null ? Array.Empty<ProceduralEye>() : (ProceduralEye[])group.Clone();
            if (isActiveAndEnabled) RefreshBindings();
        }

        public void SetTarget(Transform lookTarget)
        {
            target = lookTarget;
            hasPointTarget = false;
        }

        public void SetTarget(Vector3 worldPosition)
        {
            target = null;
            pointTarget = worldPosition;
            hasPointTarget = true;
        }

        public void ClearTarget() => SetTarget((Transform)null);

        void RefreshBindings()
        {
            refreshBindings = false;
            for (int i = bindings.Count - 1; i >= 0; i--)
            {
                var binding = bindings[i];
                if (binding.eye && eyes != null && Array.IndexOf(eyes, binding.eye) >= 0) continue;
                if (binding.eye) binding.eye.transform.localRotation = binding.rest;
                bindings.RemoveAt(i);
            }

            if (eyes == null) return;
            foreach (var eye in eyes)
            {
                if (!eye || ContainsEye(eye)) continue;
                bindings.Add(new Binding { eye = eye, rest = eye.transform.localRotation });
            }
        }

        bool ContainsEye(ProceduralEye eye)
        {
            foreach (var binding in bindings)
                if (binding.eye == eye) return true;
            return false;
        }

        void LateUpdate()
        {
            if (refreshBindings) RefreshBindings();
            GetGroupPose(out Vector3 center, out Quaternion restFrame);
            bool hasTarget = target || hasPointTarget;
            Vector3 position = target ? target.position : pointTarget;
            float delta = Time.deltaTime;
            float requestedDilation = manualDilation;
            if (pupilMode == EyePupilMode.Brightness && brightnessResponse != null)
                requestedDilation = brightnessResponse.Evaluate(Mathf.Clamp01(brightness));
            else if (pupilMode == EyePupilMode.Distance && hasTarget && distanceResponse != null)
                requestedDilation = distanceResponse.Evaluate(Vector3.Distance(center, position));
            Dilation = Mathf.MoveTowards(Dilation, Mathf.Clamp01(requestedDilation), Mathf.Max(0f, pupilResponseSpeed) * delta);

            if (hasTarget)
                UpdateGazeAngles(Quaternion.Inverse(restFrame) * (position - center));
            else
                gazeAngles = Vector2.zero;
            var desired = Quaternion.Euler(-gazeAngles.y, gazeAngles.x, 0f);
            float blend = smoothing > 0f ? 1f - Mathf.Exp(-delta / smoothing) : 1f;
            float step = Mathf.Min(Mathf.Max(0f, trackingSpeed) * delta, Quaternion.Angle(gazeOffset, desired) * blend);
            gazeOffset = Quaternion.RotateTowards(gazeOffset, desired, step);
            var worldOffset = restFrame * gazeOffset * Quaternion.Inverse(restFrame);
            foreach (var binding in bindings)
            {
                var pivot = binding.eye.transform;
                pivot.rotation = worldOffset * WorldRest(pivot, binding.rest);
                binding.eye.SetDilation(Dilation);
            }
        }

        void UpdateGazeAngles(Vector3 localDirection)
        {
            float maxYaw = Mathf.Clamp(horizontalLimit, 0f, 180f);
            float maxPitch = Mathf.Clamp(verticalLimit, 0f, 90f);
            if (localDirection.sqrMagnitude > 1e-10f)
            {
                float horizontalDistance = new Vector2(localDirection.x, localDirection.z).magnitude;
                float yaw = horizontalDistance > 1e-6f ? Mathf.Atan2(localDirection.x, localDirection.z) * Mathf.Rad2Deg : gazeAngles.x;
                // A point behind the group's travel range has no reachable side. Keep the last
                // bearing as it passes behind instead of jumping between the two angular stops.
                bool rearBlindSpot = localDirection.z < 0f && (Mathf.Abs(yaw) > maxYaw ||
                    Mathf.Abs(localDirection.x) <= -localDirection.z * 0.0001f);
                if (!rearBlindSpot)
                {
                    gazeAngles.x = yaw;
                    gazeAngles.y = Mathf.Atan2(localDirection.y, horizontalDistance) * Mathf.Rad2Deg;
                }
            }
            gazeAngles.x = Mathf.Clamp(gazeAngles.x, -maxYaw, maxYaw);
            gazeAngles.y = Mathf.Clamp(gazeAngles.y, -maxPitch, maxPitch);
        }

        static Quaternion WorldRest(Transform pivot, Quaternion localRest) =>
            pivot.parent ? pivot.parent.rotation * localRest : localRest;

        void GetGroupPose(out Vector3 center, out Quaternion restFrame)
        {
            center = Vector3.zero;
            Vector3 forward = Vector3.zero;
            Vector3 up = Vector3.zero;
            for (int i = bindings.Count - 1; i >= 0; i--)
            {
                var binding = bindings[i];
                if (!binding.eye)
                {
                    bindings.RemoveAt(i);
                    continue;
                }
                var pivot = binding.eye.transform;
                var rest = WorldRest(pivot, binding.rest);
                center += pivot.position;
                forward += rest * Vector3.forward;
                up += rest * Vector3.up;
            }
            center = bindings.Count == 0 ? transform.position : center / bindings.Count;
            // A balanced ring of outward-facing eyes can have no average forward direction.
            if (forward.sqrMagnitude < 1e-8f)
                restFrame = transform.rotation;
            else
            {
                if (Vector3.Cross(forward, up).sqrMagnitude < 1e-8f) up = transform.up;
                restFrame = Quaternion.LookRotation(forward, up);
            }
        }
    }
}
