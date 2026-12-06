using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CompressionFactory
{
    // Stanowisko 2: sortownia. Taśma jedzie bez przerwy, gracz zrzuca klocek ze strefy chwytaka do właściwego pojemnika.
    public class SortStage
    {
        const float BeltY = 1.5f, ZoneX = 0f, ZoneHalf = 0.85f, StartGap = 1.45f, BinY = -2.1f, MiniScale = 0.34f, WrapX = 11.1f;
        static readonly Vector2 BinSize = new Vector2(1.7f, 1.4f);

        class Bin
        {
            public char Symbol;
            public GameObject Go;
            public Transform Contents;
        }

        LevelContext ctx;
        Transform root, zoneHighlight;
        Belt belt;
        Lamp lamp;
        readonly List<BlockView> onBelt = new List<BlockView>();
        readonly List<Bin> bins = new List<Bin>();
        readonly SortedDictionary<char, int> counts = new SortedDictionary<char, int>();
        int flying;
        float speed;

        public IEnumerator Play(LevelContext context)
        {
            ctx = context;
            string seq = ctx.Level.Sequence;
            root = ctx.NewStageRoot("Stage_Sort");
            belt = Belt.Create(root, -10.6f, 10.6f, BeltY);
            speed = 1.0f + 0.1f * ctx.Index;
            belt.Speed = speed;

            for (int i = 0; i < seq.Length; i++)
            {
                var b = BlockView.Create(root, seq[i], Vector3.zero);
                b.transform.position = new Vector3(-3f - i * StartGap, belt.TopY + b.HalfHeight, 0);
                Object.Destroy(b.GetComponent<Collider2D>());
                onBelt.Add(b);
            }

            BuildGrabber();

            var symbols = Huffman.Count(seq).Keys.OrderBy(_ => Random.value).ToList();
            int k = symbols.Count;
            float step = Mathf.Min(2.6f, 15f / k);
            for (int i = 0; i < k; i++)
            {
                char sym = symbols[i];
                counts[sym] = 0;
                var pos = new Vector3((i - (k - 1) * 0.5f) * step, BinY, 0);
                var go = Pieces.Bin(root, pos, BinSize, sym, out var contents);
                var bin = new Bin { Symbol = sym, Go = go, Contents = contents };
                go.AddComponent<Clickable>().Clicked = () => Drop(bin);
                WorldLabel.Attach(go, (i + 1).ToString(), new Vector3(0, -BinSize.y * 0.5f - 0.35f, 0), "wl-key");
                bins.Add(bin);
            }

            yield return ctx.SlideIn(root);
            ctx.Ui.SetObjective("Sortuj klocki");
            belt.Running = true;

            while (onBelt.Count > 0 || flying > 0)
            {
                MoveBlocks();
                UpdateZone();
                if (ctx.Accepting)
                {
                    var kb = Keyboard.current;
                    for (int i = 0; i < bins.Count && kb != null; i++)
                        if (kb[Key.Digit1 + i].wasPressedThisFrame || kb[Key.Numpad1 + i].wasPressedThisFrame) Drop(bins[i]);
                }
                yield return null;
            }

            belt.Running = false;
            zoneHighlight.gameObject.SetActive(false);
            ctx.Ui.SetObjective("");

            foreach (var bin in bins)
            {
                var label = WorldLabel.Attach(bin.Go, $"x{counts[bin.Symbol]}", new Vector3(0, BinSize.y * 0.5f + 0.4f, 0), "wl-count wl-pop");
                label.Element.schedule.Execute(() => label.SetClass("wl-pop", false)).StartingIn(40);
                yield return Tween.Wait(0.18f);
            }
            yield return Tween.Wait(1.2f);

            ctx.Counts = counts;
            yield return ctx.EndStage(root);
        }

        void BuildGrabber()
        {
            float top = belt.TopY;
            foreach (float side in new[] { -1f, 1f })
                Art.Rect(root, "ZonePost", new Vector2(0.14f, 1.3f), Palette.MetalLight, 30, new Vector3(ZoneX + side * ZoneHalf, top + 0.65f, 0), false);
            Art.Sprite(root, "ZoneBar", Kit.Part("hazard_thin", 0, 0, 140, 20), new Vector2(ZoneHalf * 2f + 0.14f, 0.18f), 31,
                new Vector3(ZoneX, top + 1.35f, 0));
            lamp = Pieces.MakeLamp(root, new Vector3(ZoneX, top + 1.62f, 0), 0.5f, 32);
            zoneHighlight = Art.Rect(root, "ZoneHighlight", new Vector2(1.3f, 1.3f), new Color(1f, 0.85f, 0.2f, 0.28f), 15).transform;
            zoneHighlight.gameObject.SetActive(false);
        }

        void MoveBlocks()
        {
            bool near = onBelt.Any(b => b.transform.position.x > -6f && b.transform.position.x < ZoneX + ZoneHalf);
            float v = speed * (near ? 1f : 3f);
            belt.Speed = v;
            float dx = v * Time.deltaTime;
            foreach (var b in onBelt)
            {
                var p = b.transform.position;
                p.x += dx;
                b.transform.position = p;
            }
            foreach (var b in onBelt)
            {
                if (b.transform.position.x <= WrapX) continue;
                float minX = onBelt.Min(o => o.transform.position.x);
                var p = b.transform.position;
                p.x = Mathf.Min(-WrapX, minX - StartGap);
                b.transform.position = p;
            }
        }

        BlockView Target()
        {
            BlockView best = null;
            foreach (var b in onBelt)
            {
                float x = b.transform.position.x;
                if (Mathf.Abs(x - ZoneX) <= ZoneHalf && (!best || x > best.transform.position.x)) best = b;
            }
            return best;
        }

        void UpdateZone()
        {
            var t = Target();
            zoneHighlight.gameObject.SetActive(t);
            if (t) zoneHighlight.position = t.transform.position;
        }

        void Drop(Bin bin)
        {
            if (!ctx.Accepting) return;
            var b = Target();
            if (!b) return;
            if (b.Symbol != bin.Symbol)
            {
                ctx.Run(FlashLamp(LampState.Error));
                ctx.Mistake("Zły pojemnik", bin.Go.transform);
                return;
            }
            ctx.Run(Fly(b, bin));
        }

        IEnumerator FlashLamp(LampState state)
        {
            lamp.Set(state);
            yield return Tween.Wait(0.35f);
            if (lamp) lamp.Set(LampState.Idle);
        }

        static Vector3 Slot(int n) => new Vector3(-0.6f + (n % 5) * 0.3f, -0.05f + ((n / 5) % 3) * 0.25f, 0);

        IEnumerator Fly(BlockView b, Bin bin)
        {
            onBelt.Remove(b);
            flying++;
            ctx.Run(FlashLamp(LampState.Ok));
            if (b.Label) Object.Destroy(b.Label);
            b.transform.SetParent(bin.Contents, true);
            int n = counts[bin.Symbol]++;
            var target = bin.Go.transform.TransformPoint(Slot(n));
            yield return Tween.All(ctx.Host,
                Tween.Arc(b.transform, target, 1.0f, 0.38f),
                Tween.Scale(b.transform, Vector3.one * MiniScale, 0.38f));
            flying--;
        }
    }
}
