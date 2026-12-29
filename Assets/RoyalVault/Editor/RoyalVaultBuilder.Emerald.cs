using GameKit;
using RoyalVault.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalVault.EditorTools
{
    // The Emerald Sanctum look from the Figma file: its art, its colours, and the parts drawn differently from the Art Deco look
    public static partial class RoyalVaultBuilder
    {
        private static readonly Color EmeraldGold = new Color32(217, 164, 65, 255);
        private static readonly Color EmeraldInk = new Color32(3, 18, 14, 255);
        // Where the reels are centred, right of the guardian
        private const float ReelsX = 225f;

        #region textures
        // Plain shapes the Emerald look needs; the painted art comes from the Figma file
        private static void WriteEmeraldTextures()
        {
            Color stroke = new Color32(201, 162, 78, 255);
            Write("emerald_cell", 64, 64, EmeraldCellPixel);
            Write("emerald_bar", 4, 256, (x, y) => Color.Lerp(new Color32(4, 16, 12, 255), new Color32(12, 40, 30, 255), y / 255f));
            Write("emerald_pill", 256, 128, (x, y) => RoundedRect(x, y, 256, 128, 63.5f, new Color32(13, 44, 33, 255), stroke, 3f));
            Write("emerald_ring", 128, 128, (x, y) => RoundedRect(x, y, 128, 128, 63.5f, new Color32(12, 40, 30, 255), stroke, 3f));
            // a light fill the game tints per jackpot tier, and its gold edge on its own so the tint leaves it bright
            Write("emerald_plaque", 128, 128, (x, y) => RoundedRect(x, y, 128, 128, 18f, Color.Lerp(new Color(0.72f, 0.72f, 0.72f, 1f), Color.white, y / 127f),
                                                                 Color.clear, 0f));
            Write("emerald_plaque_edge", 128, 128, (x, y) => RoundedRect(x, y, 128, 128, 18f, Color.clear, new Color32(214, 170, 92, 255), 3f));
            Write("emerald_disc", 256, 256, EmeraldDiscPixel);
            Write("spin_wings", 512, 192, SpinWingsPixel);
            Write("spin_shadow", 256, 256, SpinShadowPixel);
            Write("spin_light", 256, 256, SpinLightPixel);
            Write("window_shadow", 64, 64, WindowShadowPixel);
            Write("emerald_panel", 256, 256, EmeraldPanelPixel);
            Write("emerald_card", 128, 128, (x, y) => RoundedRect(x, y, 128, 128, 18f, new Color32(9, 32, 24, 240), new Color32(150, 118, 58, 255), 2f));
            Write("icon_auto", 64, 64, AutoIconPixel);
            Write("emerald_fill", 64, 16, (x, y) => Color.Lerp(new Color32(19, 158, 118, 255), new Color32(53, 216, 232, 255), x / 63f));
        }

        // A circular arrow for the auto play pill
        private static Color AutoIconPixel(int x, int y)
        {
            Vector2 p = new Vector2(x - 31.5f, y - 31.5f);
            float angle = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg;
            float band = Mathf.Clamp01(4.5f - Mathf.Abs(p.magnitude - 22f));
            float arc = angle > 20f && angle < 70f ? 0f : band;
            Vector2 tip = p - new Vector2(21f, 15f);
            float head = Mathf.Clamp01(1f + Mathf.Min(tip.y + 9f, Mathf.Min(10f - tip.x - tip.y * 0.8f, 10f + tip.x - tip.y * 0.8f)));
            float alpha = Mathf.Max(arc, head);
            return new Color(1f, 1f, 1f, alpha);
        }

        // Dark at the edge, fading out over 24 pixels: 9-sliced inside the reel window
        private static Color WindowShadowPixel(int x, int y)
        {
            float edge = Mathf.Min(Mathf.Min(x, 63 - x), Mathf.Min(y, 63 - y));
            float t = 1f - Mathf.Clamp01(edge / 24f);
            return new Color(0f, 0f, 0f, 0.6f * t * t);
        }

        // Popups and the pay table: deep emerald fading darker, a gold edge and a fainter gold line inside it
        private static Color EmeraldPanelPixel(int x, int y)
        {
            Color fill = Color.Lerp(new Color32(5, 22, 16, 250), new Color32(14, 44, 33, 250), y / 255f);
            Color outer = RoundedRect(x, y, 256, 256, 30f, fill, new Color32(214, 170, 92, 255), 3f);
            if (outer.a <= 0f)
            {
                return outer;
            }

            Color inner = RoundedRect(x - 12, y - 12, 232, 232, 20f, Color.clear, new Color32(214, 170, 92, 255), 1.5f);
            return inner.a > 0f ? Color.Lerp(outer, new Color(inner.r, inner.g, inner.b, outer.a), inner.a * 0.4f) : outer;
        }

        // A dark emerald cell with a faint lighter edge, like the reel bands in the mockup
        private static Color EmeraldCellPixel(int x, int y)
        {
            Color top = new Color32(14, 46, 35, 255);
            Color bottom = new Color32(7, 28, 21, 255);
            Color colour = Color.Lerp(bottom, top, y / 63f);
            bool edge = x == 0 || y == 0 || x == 63 || y == 63;
            return edge ? Color.Lerp(colour, new Color32(40, 92, 70, 255), 0.5f) : colour;
        }

        // The spin button's face: emerald deepening to its rim, a gold edge and a soft highlight at the top
        private static Color EmeraldDiscPixel(int x, int y)
        {
            float u = (x + 0.5f) / 128f - 1f;
            float v = (y + 0.5f) / 128f - 1f;
            float d = Mathf.Sqrt(u * u + v * v);
            if (d > 1f)
            {
                return Color.clear;
            }

            Color face = Color.Lerp(new Color32(24, 150, 108, 255), new Color32(5, 52, 37, 255), d * d);
            float highlight = Mathf.Clamp01(1f - Mathf.Sqrt(u * u + (v - 0.55f) * (v - 0.55f)) / 0.55f) * 0.25f;
            face = Color.Lerp(face, Color.white, highlight);
            if (d > 0.92f)
            {
                face = Color.Lerp(new Color32(240, 205, 120, 255), new Color32(150, 104, 40, 255), (d - 0.92f) / 0.08f);
            }

            float edge = Mathf.Clamp01((1f - d) * 128f);
            face.a = edge;
            return face;
        }

        // The soft shadow the spin wheel casts, which stays put while the wheel turns
        private static Color SpinShadowPixel(int x, int y)
        {
            float u = (x + 0.5f) / 128f - 1f;
            float v = (y + 0.5f) / 128f - 1f;
            float d = Mathf.Sqrt(u * u + v * v);
            return new Color(0f, 0f, 0f, 0.6f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.68f, 1f, d))));
        }

        // Fixed light over the spin wheel's body: bright from above, shaded below
        private static Color SpinLightPixel(int x, int y)
        {
            float u = (x + 0.5f) / 128f - 1f;
            float v = (y + 0.5f) / 128f - 1f;
            float d = Mathf.Sqrt(u * u + v * v);
            float body = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.72f, 0.77f, d));
            float strength = v > 0f ? 0.2f : 0.38f;
            Color tone = v > 0f ? new Color(1f, 0.93f, 0.74f) : Color.black;
            tone.a = body * strength * Mathf.Abs(v) / 0.77f;
            return tone;
        }

        // Two rounded gold wings with an emerald inlay, one either side of the rotor
        private static Color SpinWingsPixel(int x, int y)
        {
            const int wingWidth = 190;
            const int wingHeight = 92;
            int localX = x < 256 ? x - 6 : 506 - x;
            int localY = y - (192 - wingHeight) / 2;
            if (localX < 0 || localX >= wingWidth || localY < 0 || localY >= wingHeight)
            {
                return Color.clear;
            }

            Color gold = Color.Lerp(new Color32(150, 104, 40, 255), new Color32(244, 210, 128, 255), localY / (float)wingHeight);
            Color inlay = Color.Lerp(new Color32(6, 48, 34, 255), new Color32(16, 92, 66, 255), localY / (float)wingHeight);
            Color outer = RoundedRect(localX, localY, wingWidth, wingHeight, 26f, gold, gold, 0f);
            Color inner = RoundedRect(localX - 14, localY - 14, wingWidth - 28, wingHeight - 28, 14f, inlay, inlay, 0f);
            return inner.a > 0f ? Color.Lerp(outer, inner, inner.a) : outer;
        }
        #endregion

        // The Figma file's art and the design system's colours
        private static void SetEmeraldArt(ThemeDefinition theme)
        {
            theme.background = Sprite("Emerald/Environment/bg", ".jpg");
            theme.reelFrame = null;
            // set here as well as on import: art copied in before the importer compiles is imported without it
            EnsureSpriteBorder(ArtPath + "Emerald/Environment/reel_housing.png", new Vector4(231, 127, 231, 135));
            theme.reelHousing = Sprite("Emerald/Environment/reel_housing");
            theme.housingBorderScale = 0.62f;
            theme.housingOverlap = 6f;
            EnsureSpriteBorder(Generated + "window_shadow.png", new Vector4(24, 24, 24, 24));
            theme.windowShadow = Sprite("Generated/window_shadow");
            EnsureSpriteBorder(Generated + "emerald_panel.png", new Vector4(48, 48, 48, 48));
            EnsureSpriteBorder(Generated + "emerald_card.png", new Vector4(24, 24, 24, 24));
            EnsureSpriteBorder(Generated + "emerald_pill.png", new Vector4(62, 62, 62, 62));
            EnsureSpriteBorder(Generated + "emerald_plaque.png", new Vector4(24, 24, 24, 24));
            EnsureSpriteBorder(Generated + "emerald_plaque_edge.png", new Vector4(24, 24, 24, 24));
            theme.popupPanel = Sprite("Generated/emerald_panel");
            theme.card = Sprite("Generated/emerald_card");
            theme.levelBar = Sprite("Generated/emerald_pill");
            theme.levelFill = Sprite("Generated/emerald_fill");
            // no banner art: a plain big win is spelled out over the vault ring
            theme.bigWinBanner = null;
            theme.vaultDoor = Sprite("Emerald/Environment/vault_door");
            theme.guidePortrait = PrivateSprite("Characters/Emerald/anubis_portrait.png");
            theme.guardianPose = PrivateSprite("Characters/Emerald/Poses/guardian_win.png");
            theme.reelCell = Sprite("Generated/emerald_cell");
            theme.niche = null;
            theme.consoleBar = Sprite("Generated/emerald_bar");
            theme.pillButton = Sprite("Generated/emerald_pill");
            theme.roundButton = Sprite("Generated/emerald_ring");
            theme.spinButton = Sprite("Generated/emerald_disc");
            theme.spinRotor = Sprite("Emerald/Environment/ring");
            theme.spinWings = Sprite("Generated/spin_wings");
            theme.jackpotPlaque = Sprite("Generated/emerald_plaque");
            theme.jackpotIcons = new[] { Sprite("Emerald/UI/gem_grand"), Sprite("Emerald/UI/gem_major"), Sprite("Emerald/UI/gem_minor") };
            theme.jackpotTints = new Color[] { new Color32(10, 18, 15, 255), new Color32(12, 58, 42, 255), new Color32(13, 33, 76, 255) };
            theme.gold = EmeraldGold;
            theme.paleGold = new Color32(255, 225, 160, 255);
            theme.ivory = new Color32(243, 233, 210, 255);
            theme.dimGold = new Color32(189, 209, 192, 255);
            theme.ink = EmeraldInk;
            theme.surface = new Color32(11, 38, 28, 255);
            theme.accent = new Color32(53, 216, 232, 255);
            // Figma's placement: wide reels to the right of the guardian, the jackpots over them
            theme.reelArea = new Rect(ReelsX - 575, -296, 1150, 482);
            theme.cellAspect = 1.435f;
            theme.cellGap = 4f;
        }

        // One guardian, from the Figma poses; without them (a public checkout) no guardian is drawn
        private static void SetEmeraldGuardian(ThemeDefinition theme)
        {
            const string poses = "Characters/Emerald/Poses/guardian_";
            Sprite stance = PrivateSprite(poses + "full.png");
            theme.guardianPoses = stance == null
                ? new Sprite[0]
                : new[] { stance, PrivateSprite(poses + "idle.png"), PrivateSprite(poses + "win.png"), PrivateSprite(poses + "jackpot.png") };
            theme.guardianBust = PrivateSprite("Characters/Emerald/anubis_upper.png");
            theme.character = stance;
            theme.characterAnimation = null;
            theme.characterEffectAnchor = new Vector2(0.618f, 0.784f);
            theme.heroLeft = null;
            theme.heroRight = null;
        }

        // Cuts of the idle pose, back to front: name, its box in the 1024 art, its joint, its parent bone and its width
        // The far arm is turned from the camera in the art, so it is widened to match the near one
        private static readonly (string name, GuardianBone bone, int x, int y, int w, int h, int jointX, int jointY, int parent, float widen)[] RigParts =
        {
            ("upper_l", GuardianBone.UpperLeft, 345, 284, 99, 190, 392, 332, (int)GuardianBone.Torso, 1f),
            ("upper_r", GuardianBone.UpperRight, 573, 296, 70, 185, 604, 334, (int)GuardianBone.Torso, 1.4f),
            ("torso", GuardianBone.Torso, 346, 243, 290, 264, 520, 488, (int)GuardianBone.Hips, 1f),
            ("hips", GuardianBone.Hips, 347, 441, 340, 562, 520, 500, -1, 1f),
            ("flap", GuardianBone.Flap, 475, 523, 120, 261, 535, 530, (int)GuardianBone.Hips, 1f),
            ("forearm_l", GuardianBone.ForeLeft, 341, 427, 93, 206, 378, 438, (int)GuardianBone.UpperLeft, 1f),
            ("forearm_r", GuardianBone.ForeRight, 590, 427, 83, 196, 616, 448, (int)GuardianBone.UpperRight, 1.15f),
            ("head", GuardianBone.Head, 428, 37, 156, 268, 508, 268, (int)GuardianBone.Torso, 1f),
        };

        // Builds the boned guardian over its figure; a checkout without the private parts keeps the still
        private static void GuardianRig(Image figure, ThemeDefinition theme, CharacterView view)
        {
            const string folder = "Characters/Emerald/Rig/";
            const float artSize = 1024f;
            Vector2 size = figure.rectTransform.sizeDelta;
            float unit = size.x / artSize;
            var sprites = new Sprite[RigParts.Length];
            for (int i = 0; i < RigParts.Length; i++)
            {
                sprites[i] = PrivateSprite(folder + RigParts[i].name + ".png");
                if (sprites[i] == null)
                {
                    return;
                }
            }

            RectTransform root = UiFactory.Stretch("Rig", figure.rectTransform);
            var joints = new GuardianRigView.Joint[(int)GuardianBone.Eye + 1];
            for (int i = 0; i < RigParts.Length; i++)
            {
                var cut = RigParts[i];
                Image part = UiFactory.Image(cut.name, root, sprites[i], Vector2.zero, new Vector2(cut.w * cut.widen, cut.h) * unit);
                part.raycastTarget = false;
                part.rectTransform.anchorMin = part.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                part.rectTransform.pivot = new Vector2((cut.jointX - cut.x) / (float)cut.w, 1f - (cut.jointY - cut.y) / (float)cut.h);
                joints[(int)cut.bone] = new GuardianRigView.Joint { part = part, parent = cut.parent, rest = RigPoint(cut.jointX, cut.jointY, unit) };
            }

            Image eye = UiFactory.Image("Eye Glow", root, theme.glow, Vector2.zero, Vector2.one * 34f);
            eye.material = theme.additive;
            eye.raycastTarget = false;
            eye.color = new Color(theme.accent.r, theme.accent.g, theme.accent.b, 0.4f);
            eye.rectTransform.anchorMin = eye.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            joints[(int)GuardianBone.Eye] = new GuardianRigView.Joint { part = eye, parent = (int)GuardianBone.Head, rest = RigPoint(495, 172, unit) };

            var rig = root.gameObject.AddComponent<GuardianRigView>();
            rig.Setup(joints, RigPoint(648, 592, unit), size);
            ArmArt(rig, folder, unit, joints);
            view.SetupRig(rig);
        }

        // Each pose's own forearm, so a raised hand is the hand the art drew raised
        private static void ArmArt(GuardianRigView rig, string folder, float unit, GuardianRigView.Joint[] joints)
        {
            GuardianRigView.ArmArt hangLeft = HangingArm(joints[(int)GuardianBone.ForeLeft], new Vector2(400, 600), new Vector2(378, 438), unit);
            GuardianRigView.ArmArt hangRight = HangingArm(joints[(int)GuardianBone.ForeRight], new Vector2(648, 592), new Vector2(616, 448), unit);
            GuardianRigView.ArmArt stanceRight = PoseArm(folder + "arm_stance_r.png", new RectInt(588, 140, 112, 280), new Vector2(620, 402), new Vector2(642, 240), 120f, unit);
            GuardianRigView.ArmArt winLeft = PoseArm(folder + "arm_win_l.png", new RectInt(298, 165, 114, 203), new Vector2(335, 335), new Vector2(375, 195), -168f, unit);
            GuardianRigView.ArmArt winRight = PoseArm(folder + "arm_win_r.png", new RectInt(605, 285, 205, 163), new Vector2(632, 425), new Vector2(760, 345), 92f, unit);
            GuardianRigView.ArmArt jackpotLeft = PoseArm(folder + "arm_jackpot_l.png", new RectInt(88, 100, 217, 218), new Vector2(290, 290), new Vector2(165, 140), -140f, unit);
            GuardianRigView.ArmArt jackpotRight = PoseArm(folder + "arm_jackpot_r.png", new RectInt(705, 135, 210, 180), new Vector2(715, 290), new Vector2(855, 165), 140f, unit);
            if (stanceRight.sprite == null || winLeft.sprite == null || winRight.sprite == null || jackpotLeft.sprite == null || jackpotRight.sprite == null)
            {
                return;
            }

            Image leftFade = ArmFade("Fore Left Fade", joints[(int)GuardianBone.ForeLeft].part);
            Image rightFade = ArmFade("Fore Right Fade", joints[(int)GuardianBone.ForeRight].part);
            rig.SetupArms(new[] { hangLeft, hangLeft, winLeft, jackpotLeft }, new[] { stanceRight, hangRight, winRight, jackpotRight }, leftFade, rightFade);
        }

        // Drawn just above its forearm, hidden until the forearm changes art
        private static Image ArmFade(string name, Image forearm)
        {
            Transform root = forearm.transform.parent;
            Image fade = UiFactory.Image(name, root, null, Vector2.zero, Vector2.one);
            fade.raycastTarget = false;
            fade.rectTransform.anchorMin = fade.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            fade.transform.SetSiblingIndex(forearm.transform.GetSiblingIndex() + 1);
            fade.enabled = false;
            return fade;
        }

        private static GuardianRigView.ArmArt HangingArm(GuardianRigView.Joint joint, Vector2 palm, Vector2 elbow, float unit)
        {
            RectTransform rect = joint.part.rectTransform;
            return new GuardianRigView.ArmArt
            {
                sprite = joint.part.sprite,
                size = rect.sizeDelta,
                pivot = rect.pivot,
                hand = new Vector2(palm.x - elbow.x, elbow.y - palm.y) * unit,
                authored = 0f,
            };
        }

        private static GuardianRigView.ArmArt PoseArm(string path, RectInt box, Vector2 elbow, Vector2 palm, float authored, float unit)
        {
            return new GuardianRigView.ArmArt
            {
                sprite = PrivateSprite(path),
                size = new Vector2(box.width, box.height) * unit,
                pivot = new Vector2((elbow.x - box.x) / box.width, 1f - (elbow.y - box.y) / box.height),
                hand = new Vector2(palm.x - elbow.x, elbow.y - palm.y) * unit,
                authored = authored,
            };
        }

        private static Vector2 RigPoint(int x, int y, float unit)
        {
            return new Vector2((x - 512f) * unit, (1024f - y) * unit);
        }

        // The strip on the housing's sill: lines, what won, what it pays
        private static WinStripView WinStrip(Transform parent, ThemeDefinition theme)
        {
            const float width = 1040f;
            bool noir = theme.look == ThemeLook.Noir;
            Vector2 position = noir ? new Vector2(0, -356) : new Vector2(ReelsX, -338);
            RectTransform strip = UiFactory.Rect("Win Strip", parent, position, new Vector2(width, 40));
            UiFactory.NestedCanvas(strip.gameObject, false);
            Image bed = UiFactory.Image("Bed", strip, theme.jackpotPlaque, Vector2.zero, new Vector2(width, 40));
            bed.type = Image.Type.Sliced;
            bed.color = noir ? new Color(0.02f, 0.03f, 0.08f, 0.94f) : new Color(0.02f, 0.09f, 0.07f, 0.92f);
            Image edge = UiFactory.Image("Edge", strip, Sprite(noir ? NoirUi + "plaque_edge" : "Generated/emerald_plaque_edge"), Vector2.zero, new Vector2(width, 40));
            edge.type = Image.Type.Sliced;
            edge.color = new Color(1f, 1f, 1f, 0.5f);
            TextMeshProUGUI lines = UiFactory.Text("Lines", strip, theme.labelFont, "20 LINES", 16, theme.dimGold, new Vector2(-400, 0), new Vector2(200, 30),
                                                   TextAlignmentOptions.Left, 16);
            TextMeshProUGUI message = UiFactory.Text("Message", strip, theme.labelFont, "", 18, theme.ivory, Vector2.zero, new Vector2(560, 30),
                                                     TextAlignmentOptions.Center, 10);
            TextMeshProUGUI pays = UiFactory.Text("Pays", strip, theme.headingFont, "", 22, theme.paleGold, new Vector2(400, 0), new Vector2(200, 34),
                                                  TextAlignmentOptions.Right, 4);
            var view = strip.gameObject.AddComponent<WinStripView>();
            view.Setup(lines, message, pays);
            return view;
        }

        // The crest, its energy links and the banner when a free spins round begins
        private static BonusActivationView BonusActivation(Transform parent, ThemeDefinition theme, DialogManager dialogs)
        {
            bool noir = theme.look == ThemeLook.Noir;
            Color energy = noir ? theme.accent : (Color)new Color32(70, 240, 170, 255);
            RectTransform overlay = UiFactory.Stretch("Bonus Activation", parent);
            var group = overlay.gameObject.AddComponent<CanvasGroup>();
            UiFactory.NestedCanvas(overlay.gameObject, true, group);
            Image dim = Stretch("Dim", overlay, theme.white);
            dim.color = noir ? new Color(0.01f, 0.01f, 0.04f, 0.6f) : new Color(0.01f, 0.05f, 0.04f, 0.5f);
            dim.raycastTarget = true;
            var links = new Image[15];
            for (int i = 0; i < links.Length; i++)
            {
                links[i] = UiFactory.Image("Link " + (i + 1), overlay, theme.glow, Vector2.zero, new Vector2(100, 26));
                links[i].rectTransform.pivot = new Vector2(0f, 0.5f);
                links[i].material = theme.additive;
                links[i].color = energy;
            }

            Vector2 centre = theme.reelArea.center;
            RectTransform crest = UiFactory.Rect("Crest", overlay, centre, new Vector2(300, 300));
            Image light = UiFactory.Image("Light", crest, theme.glow, Vector2.zero, new Vector2(560, 560));
            light.material = theme.additive;
            light.color = new Color(energy.r, energy.g, energy.b, 0.6f);
            Image ring = UiFactory.Image("Ring", crest, theme.spinRotor, Vector2.zero, new Vector2(300, 300));
            ring.preserveAspect = true;
            Image gem = UiFactory.Image("Gem", crest, IconFor(theme, 1), Vector2.zero, new Vector2(130, 130));
            gem.preserveAspect = true;
            RectTransform bannerRect = UiFactory.Rect("Banner", overlay, centre + new Vector2(0, -190), new Vector2(900, 90));
            var banner = bannerRect.gameObject.AddComponent<CanvasGroup>();
            TextMeshProUGUI text = UiFactory.Text("Label", bannerRect, theme.displayFont, "BONUS ACTIVATED", 62, theme.paleGold, Vector2.zero, new Vector2(900, 90));
            text.outlineWidth = 0.12f;
            text.outlineColor = noir ? new Color32(42, 6, 17, 255) : new Color32(3, 30, 22, 255);
            var view = overlay.gameObject.AddComponent<BonusActivationView>();
            view.Setup(crest, ring.rectTransform, banner, links);
            view.SetupDialog(OverlayDialog("Bonus Activated", FadeIn("Bonus In", 0.2f), FadeOut("Bonus Out", 0.3f)), overlay, dialogs, group);
            return view;
        }

        // Licensed art kept out of the public repository, or null in a checkout without it
        private static Sprite PrivateSprite(string relative)
        {
            return UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(Root + "Art.Private/" + relative);
        }

        // 9-slice borders (left, bottom, right, top, in the art's pixels), reimporting only when they differ
        private static void EnsureSpriteBorder(string path, Vector4 border)
        {
            if (UnityEditor.AssetImporter.GetAtPath(path) is UnityEditor.TextureImporter importer && importer.spriteBorder != border)
            {
                importer.spriteBorder = border;
                importer.SaveAndReimport();
            }
        }

        // The Art Deco look's colours and reel window, so rebuilding it after the Emerald look restores them
        private static void SetArtDecoLayout(ThemeDefinition theme)
        {
            theme.reelHousing = null;
            theme.windowShadow = null;
            theme.vaultDoor = null;
            theme.guidePortrait = null;
            theme.guardianPose = null;
            theme.gold = new Color32(232, 199, 122, 255);
            theme.paleGold = new Color32(255, 231, 166, 255);
            theme.ivory = new Color32(243, 233, 210, 255);
            theme.dimGold = new Color32(179, 154, 102, 255);
            theme.ink = new Color32(10, 9, 13, 255);
            theme.reelArea = new Rect(-555, -251, 1110, 541);
            theme.cellAspect = 1.23f;
            theme.cellGap = 4f;
        }

        // The title set in Cinzel with a gold gradient, and the sanctum's name beneath it
        private static void EmeraldLogo(Transform parent, ThemeDefinition theme)
        {
            TextMeshProUGUI title = UiFactory.Text("Logo", parent, theme.headingFont, "ROYAL VAULT", 50, Color.white, new Vector2(ReelsX, 503), new Vector2(700, 64),
                                                   TextAlignmentOptions.Center, 6);
            title.enableVertexGradient = true;
            title.colorGradient = new VertexGradient(theme.paleGold, theme.paleGold, theme.gold, theme.gold);
            UiFactory.Text("Subtitle", parent, theme.labelFont, "THE<space=1.2em>EMERALD<space=1.2em>SANCTUM", 13, theme.dimGold, new Vector2(ReelsX, 468), new Vector2(500, 20),
                           TextAlignmentOptions.Center, 24);
        }

        private static Sprite IconFor(ThemeDefinition theme, int tier)
        {
            return tier < theme.jackpotIcons.Length ? theme.jackpotIcons[tier] : null;
        }

        // A glow, a still shadow, the evenly lit rotor that turns, still light over it and the look's face
        private static SpinButtonView RotorSpinButton(Transform parent, ThemeDefinition theme, Vector2 position)
        {
            bool noir = theme.look == ThemeLook.Noir;
            string art = noir ? NoirUi : "Generated/";
            // sizes are drawn for the 212 pixel wheel and follow the look's own
            float scale = SpinSize(theme.look) / 212f;
            Image glow = UiFactory.Image("Spin Glow", parent, theme.glow, position, Vector2.one * 330f * scale);
            glow.material = theme.additive;
            glow.color = new Color(theme.accent.r, theme.accent.g, theme.accent.b, 0.35f);
            Image shadow = UiFactory.Image("Spin Shadow", parent, Sprite(art + "spin_shadow"), position + new Vector2(0, -9) * scale, Vector2.one * 226f * scale);
            shadow.raycastTarget = false;
            Image rotor = UiFactory.Image("Spin Rotor", parent, Sprite(art + "spin_rotor"), position, Vector2.one * 212f * scale);
            rotor.preserveAspect = true;
            rotor.raycastTarget = false;
            Image light = UiFactory.Image("Spin Light", parent, Sprite(art + "spin_light"), position, Vector2.one * 212f * scale);
            light.raycastTarget = false;

            Image face = UiFactory.Image("Spin", parent, theme.spinButton, position, Vector2.one * 150f * scale);
            face.material = theme.symbolMaterial;
            Button button = UiFactory.Button(face);
            button.transition = Selectable.Transition.None;
            TextMeshProUGUI label = UiFactory.Text("Label", face.transform, theme.headingFont, "SPIN", 30f * scale, Color.white, new Vector2(0, -2), new Vector2(130, 48));
            label.enableVertexGradient = true;
            // the Noir face is polished rose gold, so its word is engraved in dark wine
            Color upper = noir ? new Color32(92, 20, 38, 255) : theme.paleGold;
            Color lower = noir ? new Color32(42, 6, 17, 255) : theme.gold;
            label.colorGradient = new VertexGradient(upper, upper, lower, lower);
            label.characterSpacing = 6f;

            var view = face.gameObject.AddComponent<SpinButtonView>();
            view.Setup(button, glow, rotor, face, label);
            view.SetRayAlpha(1f, 1f);
            return view;
        }
    }
}
