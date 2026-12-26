using UnityEngine;

namespace jlinkdev.UnityUtilities.Beams.EditableSamples
{
    [DisallowMultipleComponent]
    public sealed class BeamLaboratoryMotion : MonoBehaviour
    {
        [SerializeField] private Transform emitterBody;
        [SerializeField] private Transform absorberBody;
        [SerializeField] private Transform contactPoint;

        [SerializeField, Tooltip("Forward, upward and depth reach of the emitter in chamber axes, in metres.")]
        private Vector3 emitterTravel = new Vector3(2.2f, 1.45f, .72f);
        [SerializeField, Min(0f), Tooltip("Vertical suspension travel in metres.")]
        private float absorberLift = .032f;
        [SerializeField, Tooltip("Use zero for a fresh route on each play, or set a seed to repeat a study.")]
        private int motionSeed;

        private Vector3 emitterRest;
        private Vector3 absorberRest;
        private Vector3 sightlineAtRest;
        private Vector3 hoverOffset;
        private Vector3 hoverVelocity;
        private Vector3 destination;
        private float arrivalRadius;
        private float dwellRemaining;
        private float steeringRate;
        private float bank;
        private float elapsed;
        private int destinationsSinceApproach;
        private System.Random random;

        public void SetFixtures(Transform sphere, Transform plate, Transform contact)
        {
            emitterBody = sphere;
            absorberBody = plate;
            contactPoint = contact;
        }

        private void Start()
        {
            if (!emitterBody || !absorberBody || !contactPoint)
            {
                enabled = false;
                return;
            }
            emitterRest = emitterBody.localPosition;
            absorberRest = absorberBody.localPosition;
            sightlineAtRest = (absorberRest - emitterRest).normalized;
            random = motionSeed == 0 ? new System.Random() : new System.Random(motionSeed);
            destinationsSinceApproach = 2;
            ChooseDestination();
        }

        private void Update()
        {
            float duration = Time.deltaTime;
            float now = elapsed + duration;
            float lift = .8f * Mathf.Sin(now * .93f) + .2f * Mathf.Sin(now * 1.37f);
            absorberBody.localPosition = absorberRest + Vector3.up * (absorberLift * lift);

            // Integrate acceleration in small steps even when rendering at a low frame rate.
            int steps = Mathf.Max(1, Mathf.CeilToInt(duration * 90f));
            float dt = duration / steps;
            for (int i = 0; i < steps; i++)
            {
                elapsed += dt;
                StepHover(dt);
            }
            emitterBody.localPosition = emitterRest + hoverOffset;
            // Banking around the optical axis keeps the recessed lens on the contact point.
            Vector3 up = emitterBody.parent ? emitterBody.parent.up : Vector3.up;
            emitterBody.rotation = Quaternion.LookRotation(contactPoint.position - emitterBody.position, up) *
                Quaternion.AngleAxis(bank, Vector3.forward);
        }

        private void ChooseDestination()
        {
            // Approaches expose the inclination of the optics. Between them the emitter can
            // traverse in depth, hold its station or choose another nearby vantage point.
            bool approach = destinationsSinceApproach >= 2 ||
                (hoverOffset.x < emitterTravel.x * .45f && random.NextDouble() < .42);
            destinationsSinceApproach = approach ? 0 : destinationsSinceApproach + 1;
            float minimumTravel = random.NextDouble() < .24 ? .26f : .73f;
            for (int i = 0; i < 12; i++)
            {
                float forward = approach ? Range(.63f, 1f) : Range(-.13f, .54f);
                float height = approach ? Range(.45f, 1f) : Range(-.18f, .74f);
                // On the close pass stay on the far side of the optical line so the lens remains visible.
                float depth = approach ? Range(.05f, .93f) : Range(-.80f, .64f);
                destination = Vector3.Scale(emitterTravel, new Vector3(forward, height, depth));
                var lateral = new Vector2(destination.x - hoverOffset.x, destination.y - hoverOffset.y);
                if (lateral.sqrMagnitude >= minimumTravel * minimumTravel) break;
            }
            // Occasionally steer away before settling, carrying the current velocity into the next turn.
            bool passThrough = random.NextDouble() < .25;
            arrivalRadius = passThrough ? .29f : .11f;
            dwellRemaining = passThrough ? Range(.05f, .19f) : Range(.36f, 1.04f);
            steeringRate = Range(3.95f, 4.90f);
        }

        private void StepHover(float dt)
        {
            // Low-frequency disturbances keep the thrusters correcting even during a hold.
            float t = elapsed * .64f;
            var drift = new Vector3(Mathf.PerlinNoise(13f, t) - .5f,
                Mathf.PerlinNoise(t, 41f) - .5f, Mathf.PerlinNoise(79f, t) - .5f) * .060f;
            Vector3 error = destination + drift - hoverOffset;
            Vector3 acceleration = error * (steeringRate * steeringRate) - hoverVelocity * (1.78f * steeringRate);
            acceleration = Vector3.ClampMagnitude(acceleration, 6.3f);
            hoverVelocity = Vector3.ClampMagnitude(hoverVelocity + acceleration * dt, 1.85f);
            hoverOffset += hoverVelocity * dt;

            Vector3 lateralAxis = Vector3.Cross(Vector3.up, sightlineAtRest);
            float desiredBank = Mathf.Clamp(-Vector3.Dot(acceleration, lateralAxis) * 5f, -8f, 8f);
            bank = Mathf.Lerp(bank, desiredBank, 1f - Mathf.Exp(-7f * dt));
            if (error.sqrMagnitude < arrivalRadius * arrivalRadius)
            {
                dwellRemaining -= dt;
                if (dwellRemaining <= 0f) ChooseDestination();
            }
        }

        private float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
    }
}
