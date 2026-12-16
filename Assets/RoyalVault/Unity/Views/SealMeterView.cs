using GameKit;
using PrimeTween;
using SlotKit;
using UnityEngine.UI;
using UnityEngine;

namespace RoyalVault.Unity
{
    // The story's golden seal on the vault door, set in the console
    public sealed class SealMeterView : MonoBehaviour
    {
        [SerializeField]
        private RectTransform seal;
        [SerializeField]
        private Image face;
        [SerializeField]
        private Image[] cracks = new Image[0];
        [Tooltip("Dark fracture lines under the glowing cracks, so they read on the bright gold")]
        [SerializeField]
        private Image[] fractures = new Image[0];
        [SerializeField]
        private Image[] pips = new Image[0];
        [SerializeField]
        private Image glow;
        [SerializeField]
        private Image magic;
        [SerializeField]
        private UiParticleEmitter sparks;
        [Tooltip("The free spin round's Sealed Relic, shown in the open seal")]
        [SerializeField]
        private Image relic;
        [SerializeField]
        private Color restColour = new Color(0.55f, 0.5f, 0.45f, 1f);
        [SerializeField]
        private Color magicColour = new Color(0.35f, 0.75f, 1f, 1f);

        private int scatter = -1;
        private GameObject breakVfx;
        private float vfxScale = 90f;
        private int needed = 3;
        private SpinOutcome outcome;
        private bool freeSpin;
        private bool open;
        private int lit;
        private float shake;
        private Sequence animation;

        // A seal landed and cracked the seal further (the stage, 1 = first crack)
        public event System.Action<int> Cracked;
        // Enough seals landed: the seal breaks and the vault opens
        public event System.Action Broke;

        // Seals counted this spin
        public int Count => lit;
        // True while the seal is broken and the vault is open (a free spin round)
        public bool IsOpen => open;

        //--------- Unity Methods ------
        private void Update()
        {
            float now = Time.time;
            BreatheLight(now);
            Shake(now, Time.deltaTime);
        }

        private void OnDestroy()
        {
            animation.Stop();
        }

        //--------- Unity Methods ------
        public void Setup(RectTransform sealRect, Image faceImage, Image[] crackImages, Image[] pipImages, Image glowImage, Image magicImage,
                          UiParticleEmitter sparkEmitter)
        {
            seal = sealRect;
            face = faceImage;
            cracks = crackImages;
            pips = pipImages;
            glow = glowImage;
            magic = magicImage;
            sparks = sparkEmitter;
        }

        public void SetupFractures(Image[] fractureImages)
        {
            fractures = fractureImages;
        }

        public void SetupRelic(Image relicImage)
        {
            relic = relicImage;
        }

        // The round's relic settles into the open seal and stays there until the seal mends
        public void ShowRelic(Sprite sprite)
        {
            if (relic == null || sprite == null)
            {
                return;
            }

            relic.sprite = sprite;
            relic.enabled = true;
            Tween.Scale(relic.transform, 0f, 1f, 0.45f, Ease.OutBack);
        }

        private void ShowCracks(int stage)
        {
            for (int crackIndex = 0; crackIndex < cracks.Length; crackIndex++)
            {
                cracks[crackIndex].enabled = crackIndex < stage;
            }

            for (int fractureIndex = 0; fractureIndex < fractures.Length; fractureIndex++)
            {
                fractures[fractureIndex].enabled = fractureIndex < stage;
            }
        }

        public void Bind(MachineDefinition machine, ThemeDefinition theme, MachineView machineView, SpinFlow flow, GameSession session)
        {
            scatter = machine.FirstIndexOfKind(SymbolKind.Scatter);
            gameObject.SetActive(scatter >= 0);
            if (scatter < 0)
            {
                return;
            }

            // the fewest seals that open the vault (award free spins)
            needed = int.MaxValue;
            foreach (ScatterAward award in machine.ScatterAwards)
            {
                if (award.FreeSpins > 0)
                {
                    needed = Mathf.Min(needed, award.Count);
                }
            }

            if (needed == int.MaxValue)
            {
                needed = 3;
            }

            needed = Mathf.Clamp(needed, 1, pips.Length);
            for (int pipIndex = 0; pipIndex < pips.Length; pipIndex++)
            {
                pips[pipIndex].gameObject.SetActive(pipIndex < needed);
            }

            string id = machine.Symbols[scatter].Id;
            foreach (ThemeDefinition.SymbolArt art in theme.symbols)
            {
                if (art.id == id)
                {
                    face.sprite = art.sprite;
                }
            }

            magicColour = theme.characterMagic;
            breakVfx = theme.sealBreakVfx;
            vfxScale = theme.vfxScale;
            UiVfx.Prewarm(breakVfx, seal.parent);

            flow.SpinStarted += OnSpinStarted;
            machineView.ReelStopped += OnReelStopped;
            if (session.FreeSpins.Remaining > 0)
            {
                ShowOpen(true);
                ShowSavedRelic(machine, theme, session.FreeSpins.Relic);
            }
            else
            {
                Mend(true);
            }
        }

        // A round resumed from a save shows its relic straight away
        private void ShowSavedRelic(MachineDefinition machine, ThemeDefinition theme, int symbol)
        {
            if (symbol >= 0)
            {
                ShowRelic(theme.Symbol(machine.Symbols[symbol].Id)?.sprite);
            }
        }

        private void OnSpinStarted(SpinContext context)
        {
            outcome = context.Outcome;
            freeSpin = context.IsFreeSpin;
            if (!freeSpin && open)
            {
                Mend(false);
            }
            else if (!freeSpin)
            {
                Mend(true);
            }
        }

        private void OnReelStopped(int reel)
        {
            if (outcome == null)
            {
                return;
            }

            int found = 0;
            for (int row = 0; row < outcome.Grid.Rows; row++)
            {
                if (outcome.Grid[reel, row] == scatter)
                {
                    found++;
                }
            }

            for (int index = 0; index < found; index++)
            {
                Crack();
            }
        }

        private void Crack()
        {
            if (open)
            {
                // a seal in the open vault: a flourish of blue sparks
                sparks.StartColor = new Color(0.8f, 0.95f, 1f, 1f);
                sparks.Burst(18, 1.2f);
                shake = 0.6f;
                return;
            }

            lit++;
            int stage = Mathf.Min(lit, cracks.Length);
            ShowCracks(stage);
            if (lit - 1 < pips.Length)
            {
                pips[lit - 1].color = new Color(1f, 0.85f, 0.5f, 1f);
            }

            sparks.StartColor = new Color(1f, 0.9f, 0.6f, 1f);
            sparks.Burst(14 + 10 * lit, 1f + 0.3f * lit);
            shake = 1f;
            animation.Stop();
            animation = lit >= needed ? Shatter() : Pulse(lit);
            if (lit >= needed)
            {
                Broke?.Invoke();
            }
            else
            {
                Cracked?.Invoke(lit);
            }
        }

        private Sequence Pulse(int stage)
        {
            // the seal wakes a little with each crack, but stays below full gold so the light in the cracks shows
            float brightness = Mathf.Lerp(0.55f, 0.85f, stage / (float)needed);
            Color from = face.color;
            Color to = new Color(brightness + 0.25f, brightness + 0.2f, brightness, 1f);
            Color bright = Color.white * 1.3f;
            return Sequence.Create()
                .Chain(Tween.Scale(seal, 1f, 1.18f, 0.12f, Ease.OutCubic))
                .Group(Tween.Color(face, from, bright, 0.12f, Ease.OutCubic))
                .Chain(Tween.Scale(seal, 1.18f, 1f, 0.35f, Ease.OutCubic))
                .Group(Tween.Color(face, bright, to, 0.35f, Ease.OutCubic));
        }

        // The seal bursts: a flash, the face breaks away and the vault's blue light pours out
        private Sequence Shatter()
        {
            sparks.StartColor = new Color(1f, 0.95f, 0.8f, 1f);
            sparks.Burst(60, 2.4f);
            // the seal is small: its store effect plays at about half the clash's size
            UiVfx.Play(breakVfx, seal.parent, seal.anchoredPosition, vfxScale * 0.55f, 3f);
            var light = new Color(1f, 0.9f, 0.6f, 1f);
            var dark = new Color(light.r, light.g, light.b, 0f);
            return Sequence.Create()
                .Chain(Tween.Scale(seal, 1f, 1.35f, 0.15f, Ease.OutCubic))
                .Group(Tween.Color(glow, dark, light, 0.15f, Ease.OutCubic))
                .ChainCallback(this, view => view.ShowOpen(false))
                .Chain(Tween.Scale(seal, 1.35f, 1f, 0.5f, Ease.OutCubic))
                .Group(Tween.Color(glow, light, dark, 0.5f, Ease.OutCubic));
        }

        private void ShowOpen(bool instant)
        {
            open = true;
            face.color = new Color(1f, 1f, 1f, 0.35f);
            ShowCracks(cracks.Length);
            foreach (Image pip in pips)
            {
                pip.color = new Color(magicColour.r, magicColour.g, magicColour.b, 1f);
            }

            if (instant)
            {
                seal.localScale = Vector3.one;
            }
        }

        // Back to a whole, dim seal with no seals counted
        private void Mend(bool instant)
        {
            open = false;
            lit = 0;
            animation.Stop();
            ShowCracks(0);
            foreach (Image pip in pips)
            {
                pip.color = new Color(1f, 1f, 1f, 0.18f);
            }

            seal.localScale = Vector3.one;
            if (relic != null)
            {
                relic.enabled = false;
            }

            if (instant)
            {
                face.color = restColour;
            }
            else
            {
                animation = Sequence.Create(Tween.Color(face, new Color(1f, 1f, 1f, 0.35f), restColour, 0.6f, Ease.InOutSine));
            }
        }

        // A slow breath of light behind the seal and in its cracks; the open vault glows blue
        private void BreatheLight(float now)
        {
            float breath = 0.5f + 0.5f * Mathf.Sin(now * 1.7f);
            Color magicTint = magicColour;
            magic.color = new Color(magicTint.r, magicTint.g, magicTint.b, open ? 0.55f + 0.3f * breath : 0.08f * lit + 0.04f * breath);
            magic.rectTransform.localScale = Vector3.one * (1f + (open ? 0.12f : 0.05f) * breath);
            foreach (Image crack in cracks)
            {
                if (crack.enabled)
                {
                    crack.color = open ? new Color(magicTint.r + 0.3f, magicTint.g + 0.15f, magicTint.b, 0.9f) : new Color(1f, 0.85f, 0.5f, 0.75f + 0.25f * breath);
                }
            }
        }

        // A struck seal trembles, settling over a third of a second
        private void Shake(float now, float deltaTime)
        {
            if (shake > 0f)
            {
                shake = Mathf.MoveTowards(shake, 0f, deltaTime * 3f);
                seal.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(now * 60f) * 4f * shake);
            }
            else
            {
                seal.localRotation = Quaternion.identity;
            }
        }
    }
}
