using UnityEngine;

namespace RoyalVault.EditorTools
{
    // Art for the Treasury, drawn as textures: a black-lacquer canopic urn banded in gold, and the guardian's eye
    public static partial class RoyalVaultBuilder
    {
        private const int UrnWidth = 256;
        private const int UrnHeight = 320;
        private const int EyeWidth = 256;
        private const int EyeHeight = 160;
        private const int Samples = 3;

        private static readonly Color UrnLacquer = new Color32(26, 22, 30, 255);
        private static readonly Color UrnGold = new Color32(214, 170, 92, 255);

        private static void WriteTreasuryTextures()
        {
            Write("urn", UrnWidth, UrnHeight, UrnPixel);
            Write("eye", EyeWidth, EyeHeight, EyePixel);
        }

        // Supersampled so the outline stays smooth
        private static Color UrnPixel(int column, int row)
        {
            Color sum = Color.clear;
            for (int sy = 0; sy < Samples; sy++)
            {
                for (int sx = 0; sx < Samples; sx++)
                {
                    float across = (column + (sx + 0.5f) / Samples) / UrnWidth * 2f - 1f;
                    float height = (row + (sy + 0.5f) / Samples) / UrnHeight;
                    sum += UrnSample(across, height);
                }
            }

            Color colour = sum / (Samples * Samples);
            if (colour.a > 0f)
            {
                colour.r /= colour.a;
                colour.g /= colour.a;
                colour.b /= colour.a;
            }

            return colour;
        }

        // u runs -1 to 1 across, v 0 to 1 up; the colour comes back with its alpha multiplied in
        private static Color UrnSample(float horizontal, float height)
        {
            float radius = UrnRadius(height);
            float lid = LidCoverage(horizontal, height);
            bool body = radius > 0f && Mathf.Abs(horizontal) <= radius;
            if (!body && lid <= 0f)
            {
                return Color.clear;
            }

            float across = body ? horizontal / radius : horizontal / 0.56f;
            Color colour = body ? BodyColour(across, height, radius - Mathf.Abs(horizontal)) : LidColour(across, height);
            return colour;
        }

        // The jar's half-width at height v: a foot, a full shoulder and a narrow neck
        private static float UrnRadius(float height)
        {
            if (height < 0.03f || height > 0.75f)
            {
                return 0f;
            }

            if (height < 0.1f)
            {
                return 0.44f;
            }

            if (height < 0.71f)
            {
                float time = (height - 0.1f) / 0.61f;
                return 0.42f + 0.4f * Mathf.Sin(Mathf.PI * Mathf.Pow(time, 0.85f));
            }

            return 0.46f;
        }

        // A domed lid with a knob on top
        private static float LidCoverage(float horizontal, float height)
        {
            float dx = horizontal / 0.56f;
            float dy = (height - 0.75f) / 0.17f;
            bool dome = height >= 0.75f && dx * dx + dy * dy <= 1f;
            float kx = horizontal / 0.09f;
            float ky = (height - 0.94f) / 0.045f;
            bool knob = kx * kx + ky * ky <= 1f;
            return dome || knob ? 1f : 0f;
        }

        private static Color BodyColour(float across, float height, float edge)
        {
            bool foot = height < 0.1f;
            bool band = Within(height, 0.17f, 0.195f) || Within(height, 0.6f, 0.625f) || Within(height, 0.7f, 0.75f);
            bool rim = edge < 0.022f;
            bool dots = Within(height, 0.385f, 0.425f) && Mathf.Repeat(across * 4.5f + 0.25f, 1f) < 0.32f;
            Color baseColour = foot || band || rim || dots ? UrnGold : UrnLacquer;
            return Shade(baseColour, across);
        }

        private static Color LidColour(float across, float height)
        {
            bool rim = height < 0.765f;
            bool knob = height > 0.9f;
            return Shade(rim || knob ? UrnGold : UrnLacquer, across);
        }

        // Round shading with a soft highlight to the upper left
        private static Color Shade(Color colour, float across)
        {
            float clampedAcross = Mathf.Clamp(across, -1f, 1f);
            float roundness = Mathf.Sqrt(1f - clampedAcross * clampedAcross);
            float light = 0.45f + 0.55f * roundness;
            float highlight = Mathf.Exp(-Mathf.Pow((clampedAcross + 0.45f) / 0.16f, 2f)) * 0.55f;
            Color shaded = colour * light + Color.white * highlight * (colour == UrnGold ? 0.6f : 0.25f);
            shaded.a = 1f;
            return shaded;
        }

        private static bool Within(float height, float from, float to)
        {
            return height >= from && height <= to;
        }

        // White, so the game can tint it: an almond eye with its iris, a brow and the falcon's tear line below
        private static Color EyePixel(int column, int row)
        {
            int hits = 0;
            for (int sy = 0; sy < 4; sy++)
            {
                for (int sx = 0; sx < 4; sx++)
                {
                    float eyeX = (column + (sx + 0.5f) / 4f) / EyeWidth * 2f - 1f;
                    float eyeY = ((row + (sy + 0.5f) / 4f) / EyeHeight * 2f - 1f) * EyeHeight / EyeWidth;
                    if (EyeShape(eyeX, eyeY))
                    {
                        hits++;
                    }
                }
            }

            return new Color(1f, 1f, 1f, hits / 16f);
        }

        private static bool EyeShape(float eyeX, float eyeY)
        {
            float lid = 0.26f * (1f - eyeX * eyeX / 0.62f);
            bool insideLids = Mathf.Abs(eyeX) < 0.78f && Mathf.Abs(eyeY) <= lid;
            bool outline = insideLids && Mathf.Abs(eyeY) >= lid - 0.045f;
            float iris = (eyeX * eyeX + (eyeY + 0.01f) * (eyeY + 0.01f));
            bool pupil = iris <= 0.16f * 0.16f;
            bool brow = eyeX > -0.7f && eyeX < 0.85f && Mathf.Abs(eyeY - (0.38f - 0.12f * eyeX * eyeX)) < 0.035f;
            bool tail = eyeX > 0.55f && eyeX < 0.95f && Mathf.Abs(eyeY - (-0.02f - 0.05f * (eyeX - 0.55f))) < 0.03f;
            bool tear = Mathf.Abs(eyeX + 0.05f) < 0.035f && eyeY < -0.18f && eyeY > -0.42f;
            return outline || pupil || brow || tail || tear;
        }
    }
}
