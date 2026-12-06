using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CompressionFactory
{
    // Stanowisko 1: pakowanie serii (RLE). Gracz podaje długość serii na początku taśmy, cała seria trafia do jednej skrzynki.
    public class RleStage
    {
        const float InY = 0.9f, OutY = -1.6f, FrontX = 0.2f, Gap = 1.05f, CrateX = 3.4f, MiniScale = 0.4f, PostX = 1.3f;
        static readonly Vector2 CrateSize = new Vector2(2.0f, 1.6f);
        static readonly Vector3 LcdPos = new Vector3(6.2f, 2.0f, 0);

        LevelContext ctx;
        Transform root;
        Belt inBelt, outBelt;
        Lamp lamp;
        WorldLabel lcd;
        readonly List<BlockView> queue = new List<BlockView>();
        readonly List<Run> runs = new List<Run>();
        GameObject crate, lid;
        Transform crateContents;
        int typed = -1;

        public IEnumerator Play(LevelContext context)
        {
            ctx = context;
            root = ctx.NewStageRoot("Stage_RLE");
            inBelt = Belt.Create(root, -10.5f, 1.0f, InY);
            outBelt = Belt.Create(root, 1.6f, 10.5f, OutY);

            string seq = ctx.Level.Sequence;
            for (int i = 0; i < seq.Length; i++)
            {
                var b = BlockView.Create(root, seq[i], Vector3.zero);
                b.transform.position = new Vector3(FrontX - i * Gap, inBelt.TopY + b.HalfHeight, 0);
                Object.Destroy(b.GetComponent<Collider2D>());
                queue.Add(b);
            }

            float postH = 2.0f - Backdrop.FloorY;
            Art.Rect(root, "Post", new Vector2(0.16f, postH), Palette.MetalDark, 2, new Vector3(PostX, Backdrop.FloorY + postH * 0.5f, 0), false);
            lamp = Pieces.MakeLamp(root, new Vector3(PostX, 2.2f, 0), 0.6f, 6);

            var screen = new GameObject("RleScreen");
            screen.transform.SetParent(root, false);
            screen.transform.localPosition = LcdPos;
            lcd = WorldLabel.Attach(screen, "_", Vector3.zero, "wl-lcd");

            yield return ctx.SlideIn(root);

            ctx.Ui.SetObjective("Ile klocków ma seria?");
            ctx.Ui.SetActions(Enumerable.Range(1, 9).Select(d => new UiAction(d.ToString(), () => { if (ctx.Accepting) typed = d; })).ToArray());
            yield return SpawnCrate();

            while (queue.Count > 0)
            {
                typed = -1;
                while (typed < 1)
                {
                    int d = ctx.DigitDown();
                    if (d >= 1) typed = d;
                    yield return null;
                }

                int run = RunLength();
                if (typed != run)
                {
                    lamp.Set(LampState.Error);
                    ctx.Mistake(typed < run ? "Seria jest dłuższa" : "Seria jest krótsza", crate.transform);
                    yield return Tween.Wait(0.45f);
                    lamp.Set(LampState.Idle);
                    continue;
                }
                yield return Pack(run);
            }

            ctx.Runs = runs;
            yield return ctx.EndStage(root);
        }

        int RunLength()
        {
            int n = 1;
            while (n < queue.Count && queue[n].Symbol == queue[0].Symbol) n++;
            return n;
        }

        IEnumerator SpawnCrate()
        {
            var pos = new Vector3(CrateX, outBelt.TopY + CrateSize.y * 0.5f, 0);
            crate = Pieces.Crate(root, pos + Vector3.up * 7f, CrateSize, out crateContents, out lid);
            yield return Tween.Move(crate.transform, pos, 0.45f, Tween.OutBounce);
        }

        static Vector3 Slot(int k) => new Vector3(-0.55f + (k % 3) * 0.55f, 0.05f + (k / 3) * 0.28f, 0);

        IEnumerator Pack(int count)
        {
            lamp.Set(LampState.Ok);
            char sym = queue[0].Symbol;
            for (int k = 0; k < count; k++)
            {
                var b = queue[0];
                queue.RemoveAt(0);
                if (b.Label) Object.Destroy(b.Label);
                b.transform.SetParent(crateContents, true);
                var target = crate.transform.TransformPoint(Slot(k));
                ctx.Run(Tween.Arc(b.transform, target, 1.2f, 0.38f));
                ctx.Run(Tween.Scale(b.transform, Vector3.one * MiniScale, 0.38f));
                yield return Tween.Wait(0.08f);
            }
            yield return Tween.Wait(0.4f);

            var run = new Run(sym, count);
            runs.Add(run);
            lid.SetActive(true);
            lid.transform.localScale = new Vector3(1f, 0f, 1f);
            yield return Tween.Scale(lid.transform, Vector3.one, 0.18f, Tween.OutBack);
            var sticker = WorldLabel.Attach(crate, run.ToString(), new Vector3(0, -0.32f, 0), "wl-sticker wl-pop");
            sticker.Element.schedule.Execute(() => sticker.SetClass("wl-pop", false)).StartingIn(40);
            lcd.Text = Rle.ToText(runs) + (queue.Count > 0 ? "_" : "");
            lamp.Set(LampState.Idle);
            yield return Tween.Wait(0.2f);

            // Skrzynka odjeżdża, kolejka podjeżdża do stanowiska.
            var sent = crate;
            crate = null;
            inBelt.Running = outBelt.Running = true;
            var moves = queue.Select((q, i) => Tween.Move(q.transform, new Vector3(FrontX - i * Gap, q.transform.position.y, 0), 0.5f)).ToList();
            moves.Add(Tween.Move(sent.transform, sent.transform.position + Vector3.right * 9.5f, 0.8f));
            yield return Tween.All(ctx.Host, moves.ToArray());
            inBelt.Running = outBelt.Running = false;
            Object.Destroy(sent);

            if (queue.Count > 0) yield return SpawnCrate();
        }
    }
}
