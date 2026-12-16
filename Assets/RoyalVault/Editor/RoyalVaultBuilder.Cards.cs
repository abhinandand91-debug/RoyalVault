using UnityEngine;

namespace RoyalVault.EditorTools
{
    // Playing cards for Ruby's Last Hand: an ivory face, a lacquered back and the four suits, drawn as textures so no font
    // needs suit glyphs
    public static partial class RoyalVaultBuilder
    {
        private const int CardWidth = 192;
        private const int CardHeight = 268;
        private const int SuitSize = 128;

        private static void WriteCardTextures()
        {
            Color ivory = new Color32(246, 239, 222, 255);
            Color gold = new Color32(184, 135, 59, 255);
            Write("card_face", CardWidth, CardHeight, (column, row) => RoundedRect(column, row, CardWidth, CardHeight, 18f, ivory, gold, 4f));
            Write("card_back", CardWidth, CardHeight, CardBackPixel);
            Write("suit_hearts", SuitSize, SuitSize, (column, row) => Suit(column, row, Heart));
            Write("suit_diamonds", SuitSize, SuitSize, (column, row) => Suit(column, row, Diamond));
            Write("suit_clubs", SuitSize, SuitSize, (column, row) => Suit(column, row, Club));
            Write("suit_spades", SuitSize, SuitSize, (column, row) => Suit(column, row, Spade));
        }

        // Deep red lacquer with a gold border and a fine diamond lattice
        private static Color CardBackPixel(int column, int row)
        {
            Color gold = new Color32(214, 170, 92, 255);
            Color edge = RoundedRect(column, row, CardWidth, CardHeight, 18f, new Color32(112, 16, 26, 255), gold, 4f);
            if (edge.a <= 0f)
            {
                return edge;
            }

            float inset = Mathf.Min(Mathf.Min(column, CardWidth - 1 - column), Mathf.Min(row, CardHeight - 1 - row));
            bool border = inset > 13f && inset < 16f;
            float stripeU = (column + row) % 22f;
            float stripeV = (column - row + 1000f) % 22f;
            bool lattice = inset > 20f && (stripeU < 1.4f || stripeV < 1.4f);
            if (border || lattice)
            {
                Color line = Color.Lerp(edge, gold, border ? 0.9f : 0.35f);
                line.a = edge.a;
                return line;
            }

            return edge;
        }

        // White shape with 4 x 4 supersampled edges; the game tints it red or black
        private static Color Suit(int column, int row, System.Func<float, float, bool> inside)
        {
            int hits = 0;
            for (int sy = 0; sy < 4; sy++)
            {
                for (int sx = 0; sx < 4; sx++)
                {
                    float shapeX = (column + (sx + 0.5f) / 4f) / SuitSize * 2f - 1f;
                    float shapeY = (row + (sy + 0.5f) / 4f) / SuitSize * 2f - 1f;
                    if (inside(shapeX, shapeY))
                    {
                        hits++;
                    }
                }
            }

            return new Color(1f, 1f, 1f, hits / 16f);
        }

        private static bool Diamond(float shapeX, float shapeY)
        {
            return Mathf.Abs(shapeX) / 0.62f + Mathf.Abs(shapeY) / 0.92f <= 1f;
        }

        // The classic heart curve, lobes up and the point down
        private static bool Heart(float shapeX, float shapeY)
        {
            float xPosition = shapeX * 1.22f;
            float yPosition = shapeY * 1.22f + 0.22f;
            float heartCurve = xPosition * xPosition + yPosition * yPosition - 1f;
            return heartCurve * heartCurve * heartCurve - xPosition * xPosition * yPosition * yPosition * yPosition <= 0f;
        }

        // An upside-down heart over a flared stem
        private static bool Spade(float shapeX, float shapeY)
        {
            return Heart(shapeX * 1.05f, -(shapeY - 0.18f) * 1.05f) || Stem(shapeX, shapeY);
        }

        private static bool Club(float shapeX, float shapeY)
        {
            return Circle(shapeX, shapeY, 0f, 0.4f, 0.34f) || Circle(shapeX, shapeY, -0.38f, -0.08f, 0.34f) || Circle(shapeX, shapeY, 0.38f, -0.08f, 0.34f)
                   || Circle(shapeX, shapeY, 0f, 0.05f, 0.2f) || Stem(shapeX, shapeY);
        }

        private static bool Circle(float shapeX, float shapeY, float cx, float cy, float radius)
        {
            float dx = shapeX - cx;
            float dy = shapeY - cy;
            return dx * dx + dy * dy <= radius * radius;
        }

        // Narrow at the top, wide at the foot
        private static bool Stem(float shapeX, float shapeY)
        {
            if (shapeY > -0.1f || shapeY < -0.9f)
            {
                return false;
            }

            float time = (-0.1f - shapeY) / 0.8f;
            return Mathf.Abs(shapeX) <= Mathf.Lerp(0.06f, 0.3f, time * time);
        }
    }
}
