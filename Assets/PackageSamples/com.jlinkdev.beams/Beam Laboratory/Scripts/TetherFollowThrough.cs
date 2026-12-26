using UnityEngine;

namespace jlinkdev.UnityUtilities.Beams.EditableSamples
{
    /// <summary>Bows a single, resampled strand behind its moving endpoints.</summary>
    [AddComponentMenu("jlinkdev/Beams/Samples/Tether Follow Through")]
    public sealed class TetherFollowThrough : BeamPathModifier
    {
        [SerializeField, Min(.01f), Tooltip("Seconds for the residual bend to halve once an anchor stops.")]
        private float halfLife = .34f;
        [SerializeField, Min(0f), Tooltip("Amount of transverse endpoint motion carried into the strand.")]
        private float bendStrength = 1.8f;

        private bool hasHistory;
        private float lastTime;
        private Vector3 previousSource, previousTarget;
        private Vector3 sourceLag, targetLag;

        private void OnDisable() => hasHistory = false;

        public override void Modify(in BeamPathContext context, BeamPathBuffer paths)
        {
            Vector3 source = context.Source.Position;
            Vector3 target = context.Target.Position;
            if (!Application.IsPlaying(gameObject) || paths.Count != 1 || paths[0].Count < 3)
            {
                hasHistory = false;
                return;
            }

            if (!hasHistory || context.Time < lastTime)
            {
                previousSource = source;
                previousTarget = target;
                sourceLag = targetLag = Vector3.zero;
                lastTime = context.Time;
                hasHistory = true;
                return;
            }

            // Exponential damping integrated over the line segment travelled since the last evaluation.
            // Evaluating again at the same beam time changes no history if both anchors are stationary.
            float step = .69314718f * (context.Time - lastTime) / Mathf.Max(.01f, halfLife);
            float retention = Mathf.Exp(-step);
            float motionWeight = step > .001f ? (1f - retention) / step : 1f - .5f * step;
            sourceLag = sourceLag * retention + (previousSource - source) * motionWeight;
            targetLag = targetLag * retention + (previousTarget - target) * motionWeight;
            previousSource = source;
            previousTarget = target;
            lastTime = context.Time;

            Vector3 chord = target - source;
            float limit = chord.magnitude * .12f;
            Vector3 sourceBend = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(sourceLag, chord) * bendStrength, limit);
            Vector3 targetBend = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(targetLag, chord) * bendStrength, limit);
            if (sourceBend.sqrMagnitude + targetBend.sqrMagnitude < .00000001f) return;

            BeamStrand strand = paths[0];
            for (int i = 1; i < strand.Count - 1; i++)
            {
                BeamPoint point = strand[i];
                float u = point.NormalizedDistance;
                float envelope = 4f * u * (1f - u);
                point.Position += Vector3.LerpUnclamped(sourceBend, targetBend, u) * (envelope * envelope);
                strand[i] = point;
            }
            BeamPathUtility.RecalculateMetrics(strand, context.Source.Forward);
        }
    }
}
