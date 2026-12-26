using UnityEngine;

namespace jlinkdev.UnityUtilities.Beams.EditableSamples
{
    /// <summary>Short-lived offshoots from a conducting channel. Evaluate before BeamElectricalModifier.</summary>
    [AddComponentMenu("jlinkdev/Beams/Samples/Restriking Arc Forks")]
    public sealed class RestrikingArcForks : BeamPathModifier
    {
        [SerializeField, Min(.1f), Tooltip("Typical replacements per second for one fork.")]
        private float replacementRate = 6.5f;
        [SerializeField, Range(.02f, .40f), Tooltip("Longest fork as a fraction of the electrode gap.")]
        private float maximumReach = .26f;
        [SerializeField, Range(0f, 1f)] private float secondaryForkChance = .42f;

        public override void Modify(in BeamPathContext context, BeamPathBuffer paths)
        {
            if (paths.Count == 0 || paths[0].Length < .001f) return;
            BeamStrand trunk = paths[0];
            float gap = Vector3.Distance(context.Source.Position, context.Target.Position);
            for (int lane = 0; lane < 3; lane++)
            {
                int laneSeed = unchecked(context.Seed + 1031 * lane);
                float rate = replacementRate * Mathf.Lerp(.72f, 1.32f, Hash(laneSeed + 1));
                int seed = Strike(context.Time * rate, laneSeed, out float age);
                // The third lane occasionally goes dark while the other two continue conducting.
                if (lane == 2 && Hash(seed + 2) < .30f) continue;

                float attach = .085f + .70f * (lane + Hash(seed + 3)) / 3f;
                float reach = gap * maximumReach * Mathf.Lerp(.47f, 1f, Hash(seed + 4));
                // A leader extends quickly, then loses its tip as the next discharge takes over.
                float growth = Mathf.Lerp(.18f, 1f, Mathf.SmoothStep(0f, 1f, age / .18f));
                growth *= 1f - .56f * Mathf.SmoothStep(0f, 1f, (age - .78f) / .22f);
                BeamPoint junction = BeamPathUtility.Evaluate(trunk, attach);
                int parentIndex = paths.Count;
                BeamStrand fork = AddFork(paths, 0, attach, junction, reach * growth, seed);

                // Shorter tips may split and extinguish while their parent is still alive.
                int tipSeed = Strike(context.Time * rate * 1.87f, laneSeed + 397, out float tipAge);
                if (age < .14f || Hash(tipSeed + 5) >= secondaryForkChance) continue;
                float split = Mathf.Lerp(.42f, .72f, Hash(tipSeed + 6));
                BeamPoint elbow = BeamPathUtility.Evaluate(fork, split);
                float tipReach = reach * growth * Mathf.Lerp(.22f, .44f, Hash(tipSeed + 7));
                tipReach *= Mathf.Lerp(.32f, 1f, Mathf.SmoothStep(0f, 1f, tipAge / .22f));
                AddFork(paths, parentIndex, split, elbow, tipReach, tipSeed);
            }
        }

        private static BeamStrand AddFork(BeamPathBuffer paths, int parent, float attachment, BeamPoint root, float reach, int seed)
        {
            Vector3 rising = Vector3.ProjectOnPlane(Vector3.up, root.Tangent);
            if (rising.sqrMagnitude < .001f) rising = root.Normal;
            rising.Normalize();
            Vector3 lateral = Vector3.Cross(root.Tangent, rising);
            float azimuth = Mathf.Lerp(-1.13f, 1.13f, Hash(seed + 8));
            if (Hash(seed + 9) < .5f) azimuth += Mathf.PI;
            Vector3 outward = rising * Mathf.Cos(azimuth) + lateral * Mathf.Sin(azimuth);
            float angle = Mathf.Lerp(32f, 74f, Hash(seed + 10)) * Mathf.Deg2Rad;
            Vector3 axis = root.Tangent * Mathf.Cos(angle) + outward * Mathf.Sin(angle);
            Vector3 elbow = (root.Tangent * Mathf.Sin(angle) - outward * Mathf.Cos(angle)) *
                            Mathf.Lerp(-.16f, .16f, Hash(seed + 11));

            var fork = paths.AddStrand(parent, attachment, seed);
            fork.Add(root.Position);
            fork.Add(root.Position + (axis * .42f + elbow) * reach);
            fork.Add(root.Position + axis * reach);
            BeamPathUtility.RecalculateMetrics(fork, rising);
            return fork;
        }

        // Jitter the boundaries of each strike. Sampling beam time directly also supports scrubbing.
        private static int Strike(float clock, int laneSeed, out float age)
        {
            clock += Hash(laneSeed);
            int index = Mathf.FloorToInt(clock);
            int seed = unchecked(laneSeed + 53 * index);
            float start = index + .38f * Hash(seed);
            if (clock < start)
            {
                index--;
                seed = unchecked(seed - 53);
                start = index + .38f * Hash(seed);
            }
            float end = index + 1f + .38f * Hash(unchecked(seed + 53));
            age = Mathf.Clamp01((clock - start) / (end - start));
            return seed;
        }

        private static float Hash(int seed)
        {
            unchecked
            {
                uint h = (uint)seed;
                h = (h ^ (h >> 16)) * 0x7feb352du;
                h = (h ^ (h >> 15)) * 0x846ca68bu;
                return ((h ^ (h >> 16)) & 0xffffffu) / 16777216f;
            }
        }
    }
}
