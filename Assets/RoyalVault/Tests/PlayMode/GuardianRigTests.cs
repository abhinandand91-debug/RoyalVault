using NUnit.Framework;
using RoyalVault.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalVault.Tests
{
    // The guardian's bones: feet stay planted, children follow their parents and the hand effect follows the arm
    public sealed class GuardianRigTests
    {
        private static readonly int[] Parents = { -1, 0, 1, 1, 3, 1, 5, 0, 2 };

        private GameObject root;
        private GuardianRigView rig;
        private GuardianRigView.Joint[] joints;

        [SetUp]
        public void Create()
        {
            root = new GameObject("Rig", typeof(RectTransform));
            joints = new GuardianRigView.Joint[Parents.Length];
            for (int i = 0; i < joints.Length; i++)
            {
                var part = new GameObject("Part " + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                part.transform.SetParent(root.transform, false);
                joints[i] = new GuardianRigView.Joint { part = part.GetComponent<Image>(), parent = Parents[i], rest = new Vector2(i * 10f, i * 20f) };
            }

            rig = root.AddComponent<GuardianRigView>();
            rig.Setup(joints, new Vector2(100f, 40f), new Vector2(800f, 800f));
        }

        [TearDown]
        public void Destroy()
        {
            Object.DestroyImmediate(root);
        }

        [Test]
        public void TheHipsStayPlantedInEveryPose()
        {
            foreach (GuardianPose pose in new[] { GuardianPose.Stance, GuardianPose.Calm, GuardianPose.Win, GuardianPose.Jackpot })
            {
                rig.Snap(pose);
                Assert.AreEqual(joints[0].rest, rig.PointOf(GuardianBone.Hips));
                Assert.AreEqual(0f, rig.AngleOf(GuardianBone.Hips), 0.001f);
            }
        }

        [Test]
        public void AForearmAddsItsAngleToItsUpperArm()
        {
            rig.Snap(GuardianPose.Jackpot);
            Assert.AreEqual(130f, rig.AngleOf(GuardianBone.ForeRight), 0.001f);
            Assert.AreEqual(-165f, rig.AngleOf(GuardianBone.ForeLeft), 0.001f);
        }

        [Test]
        public void TheHandEffectFollowsTheRaisedArm()
        {
            rig.Snap(GuardianPose.Calm);
            Vector2 resting = rig.HandShare;
            rig.Snap(GuardianPose.Stance);
            Assert.Greater(Vector2.Distance(resting, rig.HandShare), 0.01f);
        }

        [Test]
        public void EachPoseShowsItsOwnForearmUnturned()
        {
            Sprite[] sprites = { Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 2, 2), Vector2.zero), Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 3, 3), Vector2.zero) };
            var hanging = new GuardianRigView.ArmArt { sprite = sprites[0], size = Vector2.one, pivot = Vector2.one * 0.5f, authored = 0f };
            var raised = new GuardianRigView.ArmArt { sprite = sprites[1], size = Vector2.one * 2f, pivot = Vector2.one * 0.5f, authored = 120f };
            rig.SetupArms(new[] { hanging, hanging, hanging, hanging }, new[] { raised, hanging, hanging, hanging }, null, null);

            rig.Snap(GuardianPose.Stance);
            Image forearm = joints[(int)GuardianBone.ForeRight].part;
            Assert.AreSame(sprites[1], forearm.sprite);
            Assert.AreEqual(0f, Mathf.DeltaAngle(forearm.rectTransform.localEulerAngles.z, 0f), 0.01f);

            rig.Snap(GuardianPose.Calm);
            Assert.AreSame(sprites[0], forearm.sprite);
            Object.DestroyImmediate(sprites[0]);
            Object.DestroyImmediate(sprites[1]);
        }

        [Test]
        public void AForearmChangesArtBetweenTwoRaisedPoses()
        {
            Sprite[] sprites = { Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 2, 2), Vector2.zero), Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 3, 3), Vector2.zero) };
            var fist = new GuardianRigView.ArmArt { sprite = sprites[0], size = Vector2.one, pivot = Vector2.one * 0.5f, authored = -168f };
            var orb = new GuardianRigView.ArmArt { sprite = sprites[1], size = Vector2.one, pivot = Vector2.one * 0.5f, authored = -140f };
            Image fade = new GameObject("Fade", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            fade.transform.SetParent(root.transform, false);
            rig.SetupArms(new[] { fist, fist, fist, orb }, new[] { fist, fist, fist, fist }, fade, null);

            rig.Snap(GuardianPose.Win);
            rig.ShowPose(GuardianPose.Jackpot);
            bool faded = false;
            for (int frame = 0; frame < 200; frame++)
            {
                rig.Tick(0f, 0.02f, 0f);
                faded |= fade.enabled && fade.sprite == sprites[0];
            }

            Assert.AreSame(sprites[1], joints[(int)GuardianBone.ForeLeft].part.sprite);
            Assert.IsTrue(faded, "the old forearm faded out over the new one");
            Assert.IsFalse(fade.enabled, "the fade is hidden once finished");
            Object.DestroyImmediate(sprites[0]);
            Object.DestroyImmediate(sprites[1]);
        }

        [Test]
        public void TheBonesSettleOnTheNewPose()
        {
            rig.Snap(GuardianPose.Calm);
            rig.ShowPose(GuardianPose.Jackpot);
            for (int frame = 0; frame < 400; frame++)
            {
                rig.Tick(0f, 0.02f, 0f);
            }

            Assert.AreEqual(100f, rig.AngleOf(GuardianBone.UpperRight), 1.5f);
        }
    }
}
