using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace JLink.Eyes.Tests
{
    public class EyeControllerTests
    {
        GameObject rig;
        EyeController controller;

        [SetUp]
        public void SetUp()
        {
            rig = new GameObject("Linked eye rig");
            controller = rig.AddComponent<EyeController>();
            controller.smoothing = 0f;
            controller.trackingSpeed = 1000000f;
            controller.pupilResponseSpeed = 1000000f;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.Destroy(rig);
            yield return null;
        }

        ProceduralEye EyeAt(Vector3 position, Quaternion rotation)
        {
            var eye = new GameObject("Eye");
            eye.transform.SetParent(rig.transform, false);
            eye.transform.localPosition = position;
            eye.transform.localRotation = rotation;
            return eye.AddComponent<ProceduralEye>();
        }

        [UnityTest]
        public IEnumerator ActiveEyesShareTheSameHumanBakeAndRecoverFromTextureLoss()
        {
            var cat = EyeAt(Vector3.left, Quaternion.identity);
            cat.Apply(EyeSettings.Preset(EyeSpecies.Cat), 0);
            var other = EyeAt(Vector3.right, Quaternion.identity);
            other.Apply(EyeSettings.Preset(EyeSpecies.Dragonfly), 1);
            var props = new MaterialPropertyBlock();
            var otherRenderer = other.GetComponent<MeshRenderer>();
            otherRenderer.GetPropertyBlock(props);
            Assert.AreEqual(0f, props.GetFloat("_HumanPatternCached"));
            var material = cat.GetComponent<MeshRenderer>().sharedMaterial;
            Assert.AreSame(material, otherRenderer.sharedMaterial);

            var human = EyeSettings.Preset(EyeSpecies.Human);
            human.seed = -437;
            cat.Apply(human, 92);
            other.Apply(human, 92);
            controller.SetEyes(cat, other);
            controller.SetTarget(new Vector3(1.2f, 0.3f, 2f));
            otherRenderer.GetPropertyBlock(props);
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null ||
                !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGB32))
            {
                Assert.AreEqual(0f, props.GetFloat("_HumanPatternCached"));
                Assert.AreNotEqual(Vector4.zero, props.GetVector("_HumanPatternSeed"));
                Assert.AreNotEqual(Vector4.zero, props.GetVector("_HumanPatternMorphology"));
                yield break;
            }
            Assert.AreEqual(1f, props.GetFloat("_HumanPatternCached"));
            var first = props.GetTexture("_HumanPatternMap") as RenderTexture;
            Assert.IsTrue(first && first.IsCreated() && first.useMipMap);
            Assert.AreEqual(TextureWrapMode.Repeat, first.wrapModeU);
            Assert.AreEqual(TextureWrapMode.Clamp, first.wrapModeV);
            Assert.AreEqual(FilterMode.Trilinear, first.filterMode);
            Assert.AreSame(material, otherRenderer.sharedMaterial);
            var catRenderer = cat.GetComponent<MeshRenderer>();
            catRenderer.GetPropertyBlock(props);
            Assert.AreSame(first, props.GetTexture("_HumanPatternMap"));

            var landmarks = props.GetVector("_HumanPatternSeed");
            var morphology = props.GetVector("_HumanPatternMorphology");
            human.ApplyHumanColorway(HumanIrisColorway.DeepBrown);
            other.Refresh();
            controller.manualDilation = 0.86f;
            yield return null;
            yield return null;
            otherRenderer.GetPropertyBlock(props);
            Assert.AreSame(first, props.GetTexture("_HumanPatternMap"));
            Assert.AreEqual(landmarks, props.GetVector("_HumanPatternSeed"));
            Assert.AreEqual(morphology, props.GetVector("_HumanPatternMorphology"));
            Assert.AreEqual(0.86f, props.GetFloat("_Dilation"), 0.001f);

            first.Release();
            yield return null;
            yield return null;
            otherRenderer.GetPropertyBlock(props);
            var rebuilt = props.GetTexture("_HumanPatternMap") as RenderTexture;
            Assert.IsTrue(rebuilt && rebuilt.IsCreated());
            Assert.AreEqual(morphology, props.GetVector("_HumanPatternMorphology"));
            Assert.AreNotSame(first, rebuilt);
            catRenderer.GetPropertyBlock(props);
            Assert.AreSame(rebuilt, props.GetTexture("_HumanPatternMap"));
            cat.Apply(EyeSettings.Preset(EyeSpecies.Cat), 1);
            catRenderer.GetPropertyBlock(props);
            Assert.AreEqual(0f, props.GetFloat("_HumanPatternCached"));
            Assert.AreNotSame(rebuilt, props.GetTexture("_HumanPatternMap"));
            Assert.IsTrue(rebuilt.IsCreated());
            other.enabled = false;
            yield return null;
            yield return null;
            Assert.IsFalse(rebuilt, "Disabling the last eye with this identity should release its generated texture.");
        }

        [UnityTest]
        public IEnumerator MatchedEyesStayParallelAsTargetApproachesAndPassesTheGroup()
        {
            var left = EyeAt(Vector3.left * 0.6f, Quaternion.identity);
            var right = EyeAt(Vector3.right * 0.2f, Quaternion.identity);
            controller.SetEyes(left, right, left, null);
            Assert.AreEqual(2, controller.LinkedEyeCount);
            Vector3 center = (left.transform.position + right.transform.position) * 0.5f;
            Vector3 direction = new Vector3(0.4f, 0.13f, 1f).normalized;
            foreach (float distance in new[] { 3f, 0.1f, 0.005f, 0f, -0.01f, -2f })
            {
                controller.SetTarget(center + direction * distance);
                yield return null;
                yield return null;
                AssertDirection(left.transform.forward, direction);
                AssertDirection(right.transform.forward, direction);
            }
            // Crossing the rear centerline must not snap from one horizontal limit to the other.
            controller.SetTarget(center + new Vector3(0.01f, 0f, -2f));
            yield return null;
            yield return null;
            AssertDirection(left.transform.forward, direction);
            controller.SetTarget(center + Vector3.back * 2f);
            yield return null;
            yield return null;
            AssertDirection(right.transform.forward, direction);
            controller.SetTarget(center + Vector3.forward);
            yield return null;
            yield return null;
            AssertDirection(left.transform.forward, Vector3.forward);
            AssertDirection(right.transform.forward, Vector3.forward);
        }

        [UnityTest]
        public IEnumerator UnevenSplayedGroupRetainsRestOffsetsAsItsMountsMove()
        {
            var leftRest = Quaternion.Euler(3f, -14f, 3f);
            var rightRest = Quaternion.Euler(-4f, 9f, -6f);
            var left = EyeAt(Vector3.left * 0.65f, leftRest);
            var right = EyeAt(Vector3.right * 0.25f, rightRest);
            var third = EyeAt(new Vector3(0.7f, 0.18f, 0.06f), Quaternion.identity);
            var mount = new GameObject("Separate moving mount").transform;
            mount.SetParent(rig.transform, false);
            third.transform.SetParent(mount, false);
            controller.SetEyes(left, right, third);
            controller.SetTarget(new Vector3(0.1f, 0.2f, 2f));
            yield return null;
            yield return null;
            controller.SetEyes(right, third, left);
            rig.transform.SetPositionAndRotation(new Vector3(3f, 2f, -4f), Quaternion.Euler(-15f, 57f, 12f));
            mount.localRotation = Quaternion.Euler(15f, -7f, 12f);
            var target = new GameObject("Moving target");
            target.transform.SetParent(rig.transform, false);
            target.transform.localPosition = new Vector3(0.12f, 0.37f, 1.4f);
            controller.SetTarget(target.transform);
            yield return null;
            yield return null;
            Vector3 center = (left.transform.position + right.transform.position + third.transform.position) / 3f;
            AssertDirection(left.transform.forward + right.transform.forward + third.transform.forward, target.transform.position - center);
            Quaternion turn = left.transform.rotation * Quaternion.Inverse(rig.transform.rotation * leftRest);
            Assert.That(Quaternion.Angle(turn * rig.transform.rotation * rightRest, right.transform.rotation), Is.LessThan(0.06f));
            Assert.That(Quaternion.Angle(turn * mount.rotation, third.transform.rotation), Is.LessThan(0.06f));

            controller.SetEyes(left);
            Assert.That(Quaternion.Angle(rightRest, right.transform.localRotation), Is.LessThan(0.05f));
            Assert.That(Quaternion.Angle(Quaternion.identity, third.transform.localRotation), Is.LessThan(0.05f));
            Object.Destroy(target);
            yield return null;
            yield return null;
            Assert.That(Quaternion.Angle(leftRest, left.transform.localRotation), Is.LessThan(0.05f));
        }

        [UnityTest]
        public IEnumerator EyeJoiningMidTurnImmediatelySharesTheSameSmoothedOffset()
        {
            var left = EyeAt(Vector3.left * 0.3f, Quaternion.identity);
            var right = EyeAt(Vector3.right * 0.3f, Quaternion.identity);
            controller.SetEyes(left);
            controller.SetTarget(new Vector3(2f, 0.2f, 2f));
            yield return null;
            yield return null;
            Assert.Greater(Vector3.Angle(left.transform.forward, Vector3.forward), 20f);
            controller.smoothing = 0.5f;
            controller.trackingSpeed = 20f;
            controller.SetEyes(left, right);
            controller.SetTarget(new Vector3(-2f, 0.2f, 2f));
            yield return null;
            yield return null;
            AssertDirection(left.transform.forward, right.transform.forward);
            Assert.Greater(left.transform.forward.x, 0.15f);
            controller.enabled = false;
            AssertDirection(left.transform.forward, Vector3.forward);
            AssertDirection(right.transform.forward, Vector3.forward);
        }

        [UnityTest]
        public IEnumerator LimitsApplyInRestSpaceAndClearReturnsToRest()
        {
            Quaternion rest = Quaternion.Euler(12f, 35f, -7f);
            var eye = EyeAt(Vector3.zero, rest);
            controller.SetEyes(eye);
            controller.horizontalLimit = 17f;
            controller.verticalLimit = 8f;
            controller.SetTarget(rest * Quaternion.Euler(-42f, 68f, 0f) * Vector3.forward);
            yield return null;
            yield return null;
            var expected = rest * Quaternion.Euler(-8f, 17f, 0f);
            Assert.That(Quaternion.Angle(eye.transform.localRotation, expected), Is.LessThan(0.05f));
            controller.ClearTarget();
            yield return null;
            yield return null;
            Assert.That(Quaternion.Angle(eye.transform.localRotation, rest), Is.LessThan(0.05f));
        }

        [UnityTest]
        public IEnumerator DifferentPupilInputsDriveTheWholeGroupIndependentlyOfGaze()
        {
            var a = EyeAt(new Vector3(10f, 0f, 0f), Quaternion.identity);
            var b = EyeAt(new Vector3(11f, 0f, 0f), Quaternion.identity);
            controller.SetEyes(a, b);
            controller.SetTarget(new Vector3(10.5f, 0f, 2f));
            controller.manualDilation = 0.81f;
            yield return null;
            yield return null;
            AssertDilation(a, b, 0.81f);

            controller.distanceResponse = AnimationCurve.Linear(0f, 0f, 5f, 1f);
            controller.pupilMode = EyePupilMode.Distance;
            yield return null;
            yield return null;
            AssertDilation(a, b, 0.4f);
            Quaternion previousGaze = a.transform.localRotation;

            controller.brightnessResponse = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            controller.pupilMode = EyePupilMode.Brightness;
            controller.brightness = 0.9f;
            yield return null;
            yield return null;
            AssertDilation(a, b, 0.1f);
            Assert.That(Quaternion.Angle(previousGaze, a.transform.localRotation), Is.LessThan(0.05f));
        }

        static void AssertDirection(Vector3 actual, Vector3 expected)
        {
            Assert.That(Vector3.Angle(actual, expected), Is.LessThan(0.07f));
        }

        static void AssertDilation(ProceduralEye first, ProceduralEye second, float expected)
        {
            Assert.That(first.Dilation, Is.EqualTo(expected).Within(0.0001f));
            Assert.That(second.Dilation, Is.EqualTo(expected).Within(0.0001f));
        }
    }
}
