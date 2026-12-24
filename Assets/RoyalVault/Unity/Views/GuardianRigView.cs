using System;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalVault.Unity
{
    // The bones of a rigged guardian, parents before children
    public enum GuardianBone
    {
        Hips,
        Torso,
        Head,
        UpperLeft,
        ForeLeft,
        UpperRight,
        ForeRight,
        Flap,
        Eye,
    }

    // A cut-out guardian on a bone chain: parts are drawn in their own order while the bones decide where they go
    public sealed class GuardianRigView : MonoBehaviour
    {
        [Serializable]
        public struct Joint
        {
            public Image part;
            public int parent;
            [Tooltip("Where this joint rests, in the figure's space")]
            public Vector2 rest;
        }

        // One pose's own forearm and hand, drawn at the angle the bone reaches in that pose
        [Serializable]
        public struct ArmArt
        {
            public Sprite sprite;
            public Vector2 size;
            public Vector2 pivot;
            [Tooltip("The palm, measured from the elbow")]
            public Vector2 hand;
            [Tooltip("The bone's angle at which this art needs no turning")]
            public float authored;
        }

        private const int BoneCount = 9;
        private const float SettleSeconds = 0.2f;
        private const float ArmFadeSeconds = 0.16f;

        // Degrees per bone in GuardianPose order: stance, calm, win, jackpot
        private static readonly float[,] PoseAngles =
        {
            { 0f, 0f, 1f, -5f, -7f, 8f, 112f, 0f, 0f },
            { 0f, 0f, -1f, -2f, -3f, 3f, 6f, 0f, 0f },
            { 0f, 2f, 3f, -80f, -90f, 11f, 79f, 0f, 0f },
            { 0f, 0f, 5f, -95f, -70f, 100f, 30f, 0f, 0f },
        };

        [SerializeField]
        private Joint[] joints = new Joint[0];
        [SerializeField]
        private Vector2 handPoint;
        [SerializeField]
        private Vector2 figureSize;
        [Tooltip("Each pose's forearm, in GuardianPose order")]
        [SerializeField]
        private ArmArt[] leftArms = new ArmArt[0];
        [SerializeField]
        private ArmArt[] rightArms = new ArmArt[0];
        [Tooltip("Shows the last forearm fading out over the new one: left, then right")]
        [SerializeField]
        private Image[] armFades = new Image[0];

        private readonly float[] angles = new float[BoneCount];
        private readonly float[] speeds = new float[BoneCount];
        private readonly float[] worldAngles = new float[BoneCount];
        private readonly Vector2[] worldPoints = new Vector2[BoneCount];
        private int pose;
        private int shownLeft = -1;
        private int shownRight = -1;
        private readonly float[] fadeAuthored = new float[2];
        private readonly float[] fadeAlpha = new float[2];
        private Color tint = Color.white;

        // Where the magic burns now, as a share of the figure
        public Vector2 HandShare { get; private set; }

        public void Setup(Joint[] rigJoints, Vector2 restHand, Vector2 size)
        {
            joints = rigJoints;
            handPoint = restHand;
            figureSize = size;
        }

        public void SetupArms(ArmArt[] left, ArmArt[] right, Image leftFade, Image rightFade)
        {
            leftArms = left;
            rightArms = right;
            armFades = new[] { leftFade, rightFade };
        }

        public void ShowPose(GuardianPose next)
        {
            pose = (int)next;
        }

        // Jumps straight to a pose with no idle motion
        public void Snap(GuardianPose next)
        {
            pose = (int)next;
            for (int bone = 0; bone < BoneCount; bone++)
            {
                angles[bone] = PoseAngles[pose, bone];
                speeds[bone] = 0f;
            }

            ShowArm(leftArms, GuardianBone.ForeLeft, ref shownLeft, pose);
            ShowArm(rightArms, GuardianBone.ForeRight, ref shownRight, pose);
            fadeAlpha[0] = 0f;
            fadeAlpha[1] = 0f;
            Solve(0f, 0f, false);
        }

        public void SetTint(Color colour)
        {
            tint = colour;
            for (int i = 0; i < joints.Length; i++)
            {
                if (i != (int)GuardianBone.Eye)
                {
                    joints[i].part.color = colour;
                }
            }
        }

        // energy is 0 at rest and 1 at the height of a reaction
        public void Tick(float time, float deltaTime, float energy)
        {
            for (int bone = 0; bone < BoneCount; bone++)
            {
                // limbs arrive a moment after the body, so the motion carries through
                float settle = SettleSeconds * (1f + Depth(bone) * 0.28f);
                angles[bone] = Mathf.SmoothDampAngle(angles[bone], PoseAngles[pose, bone], ref speeds[bone], settle, Mathf.Infinity, deltaTime);
            }

            SwapArm(leftArms, GuardianBone.ForeLeft, ref shownLeft);
            SwapArm(rightArms, GuardianBone.ForeRight, ref shownRight);
            fadeAlpha[0] = Mathf.MoveTowards(fadeAlpha[0], 0f, deltaTime / ArmFadeSeconds);
            fadeAlpha[1] = Mathf.MoveTowards(fadeAlpha[1], 0f, deltaTime / ArmFadeSeconds);
            Solve(time, energy, true);
            Glow(time, energy);
        }

        // World angle of a bone, in degrees
        public float AngleOf(GuardianBone bone) => worldAngles[(int)bone];

        // World position of a bone's joint in the figure's space
        public Vector2 PointOf(GuardianBone bone) => worldPoints[(int)bone];

        private int Depth(int bone)
        {
            int depth = 0;
            for (int at = joints[bone].parent; at >= 0; at = joints[at].parent)
            {
                depth++;
            }

            return depth;
        }

        private void Solve(float time, float energy, bool idle)
        {
            float breath = idle ? Mathf.Sin(time * 1.5f) : 0f;
            for (int bone = 0; bone < joints.Length; bone++)
            {
                Place(bone, idle ? angles[bone] + Idle((GuardianBone)bone, time, breath, energy) : angles[bone]);
            }

            PlaceFade(0, GuardianBone.ForeLeft);
            PlaceFade(1, GuardianBone.ForeRight);
            joints[(int)GuardianBone.Torso].part.rectTransform.localScale = new Vector3(1f + breath * 0.006f, 1f + breath * 0.011f, 1f);
            Vector2 hand = HandPoint();
            HandShare = new Vector2(hand.x / figureSize.x + 0.5f, hand.y / figureSize.y);
        }

        // Small motion layered on the pose: breath in the shoulders, a slow look, the cloth swaying
        private static float Idle(GuardianBone bone, float time, float breath, float energy)
        {
            float life = 1f + energy * 0.8f;
            switch (bone)
            {
                case GuardianBone.Torso:
                    return Mathf.Sin(time * 0.55f) * 0.45f * life;
                case GuardianBone.Head:
                    return (Mathf.PerlinNoise(time * 0.2f, 3.1f) - 0.5f) * 5f - breath * 0.25f;
                case GuardianBone.UpperLeft:
                    return -breath * 0.8f * life;
                case GuardianBone.UpperRight:
                    return breath * 0.8f * life;
                case GuardianBone.ForeLeft:
                    return Mathf.Sin(time * 1.5f - 0.7f) * -0.9f * life;
                case GuardianBone.ForeRight:
                    return Mathf.Sin(time * 1.5f - 0.7f) * 0.9f * life;
                case GuardianBone.Flap:
                    return (Mathf.Sin(time * 0.9f) + Mathf.Sin(time * 1.7f + 1.2f) * 0.35f) * 0.7f * life;
                default:
                    return 0f;
            }
        }

        private void Place(int bone, float local)
        {
            Joint joint = joints[bone];
            if (joint.parent < 0)
            {
                worldAngles[bone] = local;
                worldPoints[bone] = joint.rest;
            }
            else
            {
                worldAngles[bone] = worldAngles[joint.parent] + local;
                worldPoints[bone] = Through(joint.parent, joint.rest);
            }

            RectTransform rect = joint.part.rectTransform;
            rect.anchoredPosition = worldPoints[bone];
            rect.localRotation = Quaternion.Euler(0f, 0f, worldAngles[bone] - Authored((GuardianBone)bone));
        }

        private float Authored(GuardianBone bone)
        {
            if (bone == GuardianBone.ForeLeft && shownLeft >= 0)
            {
                return leftArms[shownLeft].authored;
            }

            return bone == GuardianBone.ForeRight && shownRight >= 0 ? rightArms[shownRight].authored : 0f;
        }

        // Changes to the new pose's forearm once the bone is nearer that pose than the last one
        private void SwapArm(ArmArt[] arms, GuardianBone bone, ref int shown)
        {
            if (shown < 0 || shown == pose || pose >= arms.Length)
            {
                return;
            }

            float angle = worldAngles[(int)bone];
            if (Mathf.Abs(Mathf.DeltaAngle(angle, PoseAngle((int)bone, pose))) <= Mathf.Abs(Mathf.DeltaAngle(angle, PoseAngle((int)bone, shown))))
            {
                KeepFading(arms[shown], arms[pose], bone);
                ShowArm(arms, bone, ref shown, pose);
            }
        }

        // The world angle a bone reaches in a pose
        private float PoseAngle(int bone, int index)
        {
            float total = 0f;
            for (int at = bone; at >= 0; at = joints[at].parent)
            {
                total += PoseAngles[index, at];
            }

            return total;
        }

        // The forearm being replaced stays on top and fades, so the change never pops
        private void KeepFading(ArmArt old, ArmArt next, GuardianBone bone)
        {
            int side = bone == GuardianBone.ForeLeft ? 0 : 1;
            if (side >= armFades.Length || armFades[side] == null || old.sprite == next.sprite)
            {
                return;
            }

            Image fade = armFades[side];
            fade.sprite = old.sprite;
            fade.rectTransform.sizeDelta = old.size;
            fade.rectTransform.pivot = old.pivot;
            fadeAuthored[side] = old.authored;
            fadeAlpha[side] = 1f;
        }

        private void PlaceFade(int side, GuardianBone bone)
        {
            if (side >= armFades.Length || armFades[side] == null)
            {
                return;
            }

            Image fade = armFades[side];
            bool showing = fadeAlpha[side] > 0f;
            if (fade.enabled != showing)
            {
                fade.enabled = showing;
            }

            if (!showing)
            {
                return;
            }

            RectTransform rect = fade.rectTransform;
            rect.anchoredPosition = worldPoints[(int)bone];
            rect.localRotation = Quaternion.Euler(0f, 0f, worldAngles[(int)bone] - fadeAuthored[side]);
            fade.color = new Color(tint.r, tint.g, tint.b, fadeAlpha[side]);
        }

        private void ShowArm(ArmArt[] arms, GuardianBone bone, ref int shown, int index)
        {
            if (index >= arms.Length || arms[index].sprite == null)
            {
                return;
            }

            shown = index;
            RectTransform rect = joints[(int)bone].part.rectTransform;
            joints[(int)bone].part.sprite = arms[index].sprite;
            rect.sizeDelta = arms[index].size;
            rect.pivot = arms[index].pivot;
        }

        private Vector2 HandPoint()
        {
            int bone = (int)GuardianBone.ForeRight;
            if (shownRight < 0)
            {
                return Through(bone, handPoint);
            }

            ArmArt arm = rightArms[shownRight];
            float radians = (worldAngles[bone] - arm.authored) * Mathf.Deg2Rad;
            float sin = Mathf.Sin(radians);
            float cos = Mathf.Cos(radians);
            return worldPoints[bone] + new Vector2(arm.hand.x * cos - arm.hand.y * sin, arm.hand.x * sin + arm.hand.y * cos);
        }

        // A rest-pose point carried along by a bone
        private Vector2 Through(int bone, Vector2 restPoint)
        {
            Vector2 offset = restPoint - joints[bone].rest;
            float radians = worldAngles[bone] * Mathf.Deg2Rad;
            float sin = Mathf.Sin(radians);
            float cos = Mathf.Cos(radians);
            return worldPoints[bone] + new Vector2(offset.x * cos - offset.y * sin, offset.x * sin + offset.y * cos);
        }

        private void Glow(float time, float energy)
        {
            Image eye = joints[(int)GuardianBone.Eye].part;
            Color colour = eye.color;
            colour.a = 0.3f + 0.2f * Mathf.PerlinNoise(time * 1.6f, 8.4f) + energy * 0.45f;
            eye.color = colour;
        }
    }
}
