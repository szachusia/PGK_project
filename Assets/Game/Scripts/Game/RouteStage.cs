using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CompressionFactory
{
    // Stanowisko 4: tory. Drzewo Huffmana jako rozjazdy; gracz prowadzi wózek do wyjścia z jego klockiem. Lewo = 0, prawo = 1.
    public class RouteStage
    {
        const float RootY = 2.3f, CenterX = -1.2f, Width = 13f, LeafScale = 0.72f, RailWidth = 0.16f;
        static readonly Vector3 CartOffset = new Vector3(0, 0.42f, 0);
        static readonly Vector3 EntryOffset = new Vector3(-2.4f, 0, 0);

        LevelContext ctx;
        Transform root;
        HuffNode tree, current;
        readonly Dictionary<HuffNode, Vector3> pos = new Dictionary<HuffNode, Vector3>();
        readonly Dictionary<HuffNode, SpriteRenderer> railTo = new Dictionary<HuffNode, SpriteRenderer>();
        readonly Dictionary<char, string> codes = new Dictionary<char, string>();
        GameObject cart;
        int choice = -1;

        public IEnumerator Play(LevelContext context)
        {
            ctx = context;
            tree = ctx.Tree;
            root = ctx.NewStageRoot("Stage_Route");
            BuildTracks();

            yield return ctx.SlideIn(root);
            ctx.Ui.SetObjective("Doprowadź wózek do jego klocka");
            ctx.Ui.SetActions(
                new UiAction("0", () => Choose(0), "key key--wide"),
                new UiAction("1", () => Choose(1), "key key--wide"));

            foreach (char sym in ctx.Counts.Keys.OrderBy(_ => Random.value).ToList())
                yield return Deliver(sym);

            ctx.Codes = codes;
            ctx.Ui.SetActions();
            ctx.Ui.SetObjective("");
            yield return Tween.Wait(0.8f);
        }

        void Choose(int bit)
        {
            if (ctx.Accepting && current != null) choice = bit;
        }

        void BuildTracks()
        {
            int maxDepth = tree.AllNodes().Max(n => n.Depth);
            float levelH = Mathf.Min(1.8f, 4.6f / Mathf.Max(1, maxDepth));
            var leaves = tree.LeavesInOrder().ToList();
            float s = Mathf.Min(2.6f, Width / leaves.Count);
            float x0 = CenterX - (leaves.Count - 1) * s * 0.5f;
            for (int i = 0; i < leaves.Count; i++) pos[leaves[i]] = new Vector3(x0 + i * s, RootY - leaves[i].Depth * levelH, 0);
            Place(tree, levelH);

            foreach (var n in tree.AllNodes())
            {
                if (n.IsLeaf)
                {
                    BuildExit(n);
                    continue;
                }
                foreach (var child in new[] { n.Left, n.Right })
                {
                    var rail = Art.Rect(root, "Rail", Vector2.one, Palette.RailIdle, 8, default, false);
                    Art.Line(rail.transform, pos[n], pos[child], RailWidth);
                    var col = rail.gameObject.AddComponent<BoxCollider2D>();
                    col.size = new Vector2(1f, 4f);
                    var node = n;
                    int bit = child == n.Left ? 0 : 1;
                    rail.gameObject.AddComponent<Clickable>().Clicked = () => { if (current == node) Choose(bit); };
                    railTo[child] = rail;

                    var mid = new GameObject("Bit").transform;
                    mid.SetParent(root, false);
                    var dir = (pos[child] - pos[n]).normalized;
                    var normal = new Vector3(-dir.y, dir.x, 0) * (bit == 0 ? 1f : -1f);
                    mid.position = (pos[n] + pos[child]) * 0.5f + normal * 0.32f;
                    WorldLabel.Attach(mid.gameObject, bit.ToString(), Vector3.zero, "wl-bit");
                }
                var gear = Art.Sprite(root, "Junction", Kit.Img("gear"), new Vector2(0.62f, 0.62f), 30, pos[n]);
                gear.color = Palette.MetalLight;
            }

            var entry = Art.Rect(root, "Entry", Vector2.one, Palette.RailActive, 8, default, false);
            Art.Line(entry.transform, pos[tree] + EntryOffset, pos[tree], RailWidth);
            Art.Rect(root, "EntryStop", new Vector2(0.14f, 0.5f), Palette.Hazard, 9, pos[tree] + EntryOffset, false);
        }

        void Place(HuffNode n, float levelH)
        {
            if (n.IsLeaf) return;
            Place(n.Left, levelH);
            Place(n.Right, levelH);
            pos[n] = new Vector3((pos[n.Left].x + pos[n.Right].x) * 0.5f, RootY - n.Depth * levelH, 0);
        }

        void BuildExit(HuffNode leaf)
        {
            Art.Rect(root, $"Exit_{leaf.Symbol}", new Vector2(1.1f, 0.16f), Palette.MetalDark, 9, pos[leaf] + new Vector3(0, -0.5f, 0));
            var b = BlockView.Create(root, leaf.Symbol, pos[leaf], 20, false);
            b.transform.localScale = Vector3.one * LeafScale;
            Object.Destroy(b.GetComponent<Collider2D>());
        }

        void PaintRails(HuffNode at, string path)
        {
            foreach (var r in railTo.Values) r.color = Palette.RailIdle;
            var n = tree;
            foreach (char c in path)
            {
                n = c == '0' ? n.Left : n.Right;
                railTo[n].color = Palette.RailActive;
            }
            if (at != null && !at.IsLeaf)
            {
                railTo[at.Left].color = Palette.Rail;
                railTo[at.Right].color = Palette.Rail;
            }
        }

        static bool Contains(HuffNode n, char sym) => n.LeavesInOrder().Any(l => l.Symbol == sym);

        IEnumerator Deliver(char sym)
        {
            var start = pos[tree] + EntryOffset + new Vector3(0.6f, 0, 0) + CartOffset;
            cart = Pieces.Cart(root, start + Vector3.left * 6f);
            var cargo = BlockView.Create(cart.transform, sym, cart.transform.position + new Vector3(0, 0.38f, 0), 63, false);
            cargo.transform.localScale = Vector3.one * 0.5f;
            Object.Destroy(cargo.GetComponent<Collider2D>());

            yield return Tween.Move(cart.transform, start, 0.6f, Tween.OutCubic);
            yield return Tween.Move(cart.transform, pos[tree] + CartOffset, 0.3f);

            WorldLabel pathLabel = null;
            string path = "";
            var n = tree;
            while (!n.IsLeaf)
            {
                PaintRails(n, path);
                current = n;
                choice = -1;
                while (choice < 0)
                {
                    if (ctx.KeyDown(UnityEngine.InputSystem.Key.Digit0) || ctx.KeyDown(UnityEngine.InputSystem.Key.Numpad0) ||
                        ctx.KeyDown(UnityEngine.InputSystem.Key.LeftArrow) || ctx.KeyDown(UnityEngine.InputSystem.Key.A)) Choose(0);
                    else if (ctx.KeyDown(UnityEngine.InputSystem.Key.Digit1) || ctx.KeyDown(UnityEngine.InputSystem.Key.Numpad1) ||
                             ctx.KeyDown(UnityEngine.InputSystem.Key.RightArrow) || ctx.KeyDown(UnityEngine.InputSystem.Key.D)) Choose(1);
                    yield return null;
                }
                current = null;

                var next = choice == 0 ? n.Left : n.Right;
                if (!Contains(next, sym))
                {
                    ctx.Mistake("Ślepy tor");
                    yield return DeadEnd(n, next);
                    continue;
                }

                path += choice == 0 ? "0" : "1";
                if (pathLabel) pathLabel.Text = path;
                else pathLabel = WorldLabel.Attach(cart, path, new Vector3(0, 0.95f, 0), "wl-path");
                PaintRails(null, path);
                yield return Tween.Move(cart.transform, pos[next] + CartOffset, 0.4f);
                n = next;
            }

            codes[sym] = path;
            var codeGo = new GameObject($"Code_{sym}");
            codeGo.transform.SetParent(root, false);
            codeGo.transform.position = pos[n] + new Vector3(0, -0.85f, 0);
            WorldLabel.Attach(codeGo, path, Vector3.zero, "wl-code");
            yield return Tween.Scale(cart.transform, Vector3.zero, 0.3f, Tween.InOutCubic);
            Object.Destroy(cart);
            PaintRails(null, "");
        }

        // Wózek wjeżdża kawałek w ślepy tor, miga na czerwono i wraca na rozjazd.
        IEnumerator DeadEnd(HuffNode from, HuffNode to)
        {
            var back = pos[from] + CartOffset;
            yield return Tween.Move(cart.transform, Vector3.Lerp(pos[from], pos[to], 0.3f) + CartOffset, 0.25f);
            var renderers = cart.GetComponentsInChildren<SpriteRenderer>();
            var colors = renderers.Select(r => r.color).ToArray();
            foreach (var r in renderers) r.color = Palette.Error;
            yield return Tween.Wait(0.25f);
            for (int i = 0; i < renderers.Length; i++) if (renderers[i]) renderers[i].color = colors[i];
            yield return Tween.Move(cart.transform, back, 0.3f);
        }
    }
}
