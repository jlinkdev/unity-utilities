using UnityEngine;

namespace jlinkdev.UnityUtilities.WorldScanning.EditableSamples
{
    public sealed class WorldScanDemoCamera : MonoBehaviour
    {
        [SerializeField] private Transform focus;
        [SerializeField, Min(0f)] private float angularSpeed = 0.25f;
        [SerializeField, Range(0f, 15f)] private float orbitHalfAngle = 2.5f;

        private Vector3 openingOffset;
        private Quaternion openingRotation;
        private float elapsed;

        private void Start()
        {
            if (focus != null)
                openingOffset = transform.position - focus.position;
            openingRotation = transform.rotation;
        }

        private void LateUpdate()
        {
            if (focus == null || angularSpeed <= 0f || orbitHalfAngle <= 0f)
                return;

            elapsed += Time.deltaTime;
            float angle = orbitHalfAngle * Mathf.Sin(elapsed * angularSpeed / orbitHalfAngle);
            Quaternion yaw = Quaternion.AngleAxis(angle, Vector3.up);
            transform.SetPositionAndRotation(focus.position + yaw * openingOffset, yaw * openingRotation);
        }
    }
}
