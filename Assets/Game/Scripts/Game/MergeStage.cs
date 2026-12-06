using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CompressionFactory
{
    // Stanowisko 3: maszyna łącząca. Gracz wybiera dwie najlżejsze paczki, maszyna skleja je w nową (drzewo Huffmana).
    public class MergeStage
    {
        const float LeafY = -1.9f, CenterX = -2.4f, Width = 12.4f, LeafScale = 0.85f;
        static readonly Vector2 PackageSize = new Vector2(1.1f, 0.72f);
        static readonly Vector3 MachinePos = new Vector3(7.4f, 0.3f, 0);

        class NodeView
        {
            public Transform T;
            public GameObject Highlight;
            public Clickable Click;
            public WorldLabel Label;
        }

        LevelContext ctx;
        Transform root, linesRoot, pressHead;
        Spin gear;
        Lamp lamp;
        readonly Dictionary<HuffNode, NodeView> views = new Dictionary<HuffNode, NodeView>();
        readonly List<HuffNode> pool = new List<HuffNode>();
        readonly List<HuffNode> selected = new List<HuffNode>();
        float levelH;
        int nextId;
        bool busy;

        public IEnumerator Play(LevelContext context)
        {
            ctx = context;
            root = ctx.NewStageRoot("Stage_Merge");
            linesRoot = new GameObject("Lines").transform;
            linesRoot.SetParent(root, false);
            BuildMachine();

            foreach (var kv in ctx.Counts.OrderBy(_ => Random.value))
            {
                var node = new HuffNode { Id = nextId++, Symbol = kv.Key, Weight = kv.Value };
                pool.Add(node);
                CreateLeafView(node);
            }
            levelH = Mathf.Min(1.3f, 4.8f / Mathf.Max(1, pool.Count - 1));
            yield return Layout(0f);

            yield return ctx.SlideIn(root);
            ctx.Ui.SetObjective("Połącz dwie najlżejsze paczki");
            RefreshTray();

            while (pool.Count > 1 || busy)
            {
                if (ctx.KeyDown(UnityEngine.InputSystem.Key.Enter) || ctx.KeyDown(UnityEngine.InputSystem.Key.NumpadEnter) ||
                    ctx.KeyDown(UnityEngine.InputSystem.Key.Space)) RequestMerge();
                yield return null;
            }

            ctx.Tree = pool[0];
            yield return Tween.Wait(0.6f);
            yield return ctx.EndStage(root);
        }

        void BuildMachine()
        {
            var m = new GameObject("Machine").transform;
            m.SetParent(root, false);
            m.position = MachinePos;
            float floor = Backdrop.FloorY - MachinePos.y;
            foreach (float x in new[] { -0.9f, 0.9f })
                Art.Rect(m, "Leg", new Vector2(0.24f, -floor), Palette.MetalDark, 1, new Vector3(x, floor * 0.5f, 0), false);

            Art.Sprite(m, "Hopper", Kit.Img("plate_small"), new Vector2(1.9f, 0.5f), 9, new Vector3(0, 1.5f, 0)).color = new Color(0.55f, 0.6f, 0.66f);
            Art.Sprite(m, "Body", Kit.Img("plate"), new Vector2(2.7f, 2.7f), 10).color = new Color(0.62f, 0.68f, 0.75f);
            Art.Sprite(m, "Window", Kit.Img("screen_small"), new Vector2(1.7f, 1.2f), 11, new Vector3(0, 0.25f, 0));

            pressHead = new GameObject("PressHead").transform;
            pressHead.SetParent(m, false);
            pressHead.localPosition = new Vector3(0, 0.6f, 0);
            Art.Rect(pressHead, "Rod", new Vector2(0.16f, 0.6f), Palette.MetalLight, 12, new Vector3(0, 0.33f, 0), false);
            Art.Sprite(pressHead, "Head", Kit.Part("hazard_thin", 0, 0, 140, 20), new Vector2(1.3f, 0.3f), 13);

            var g = Art.Sprite(m, "Gear", Kit.Img("gear"), new Vector2(0.8f, 0.8f), 14, new Vector3(-1.05f, -0.95f, 0));
            g.color = new Color(0.7f, 0.74f, 0.8f);
            gear = g.gameObject.AddComponent<Spin>();
            gear.Speed = 360f;
            gear.Running = false;

            Art.Rect(m, "Chute", new Vector2(1.2f, 0.3f), Palette.MetalDark, 12, new Vector3(0, -1.35f, 0));
            lamp = Pieces.MakeLamp(m, new Vector3(0.95f, 1.05f, 0), 0.5f, 14);
        }

        void CreateLeafView(HuffNode node)
        {
            var b = BlockView.Create(root, node.Symbol, Vector3.zero);
            b.transform.localScale = Vector3.one * LeafScale;
            var size = Art.Style(node.Symbol).Size;
            var label = WorldLabel.Attach(b.gameObject, node.Weight.ToString(), new Vector3(0, -size.y * 0.5f * LeafScale - 0.32f, 0), "wl-weight");
            var hl = Art.Rect(b.transform, "Highlight", size + Vector2.one * 0.4f, Palette.Highlight, 15).gameObject;
            hl.SetActive(false);
            var click = b.gameObject.AddComponent<Clickable>();
            click.Clicked = () => OnNodeClicked(node);
            views[node] = new NodeView { T = b.transform, Highlight = hl, Click = click, Label = label };
        }

        NodeView CreatePackageView(HuffNode node, Vector3 pos)
        {
            var p = Pieces.Package(root, pos, PackageSize, 20);
            var label = WorldLabel.Attach(p, node.Weight.ToString(), Vector3.zero, "wl-package", true);
            var hl = Art.Rect(p.transform, "Highlight", PackageSize + Vector2.one * 0.4f, Palette.Highlight, 15).gameObject;
            hl.SetActive(false);
            var click = p.AddComponent<Clickable>();
            click.Clicked = () => OnNodeClicked(node);
            var view = new NodeView { T = p.transform, Highlight = hl, Click = click, Label = label };
            views[node] = view;
            return view;
        }

        Dictionary<HuffNode, Vector3> ComputeLayout()
        {
            var target = new Dictionary<HuffNode, Vector3>();
            var leaves = pool.SelectMany(t => t.LeavesInOrder()).ToList();
            float s = Mathf.Min(2.3f, Width / leaves.Count);
            float x0 = CenterX - (leaves.Count - 1) * s * 0.5f;
            for (int i = 0; i < leaves.Count; i++) target[leaves[i]] = new Vector3(x0 + i * s, LeafY, 0);
            foreach (var tree in pool) Place(tree, target);
            return target;
        }

        void Place(HuffNode n, Dictionary<HuffNode, Vector3> target)
        {
            if (n.IsLeaf) return;
            Place(n.Left, target);
            Place(n.Right, target);
            float x = (target[n.Left].x + target[n.Right].x) * 0.5f;
            target[n] = new Vector3(x, LeafY + n.Height * levelH, 0);
        }

        IEnumerator Layout(float duration)
        {
            var target = ComputeLayout();
            for (int i = linesRoot.childCount - 1; i >= 0; i--) Object.Destroy(linesRoot.GetChild(i).gameObject);

            if (duration <= 0f)
            {
                foreach (var kv in target) views[kv.Key].T.position = kv.Value;
            }
            else
            {
                var moves = target.Select(kv => Tween.Move(views[kv.Key].T, kv.Value, duration)).ToArray();
                yield return Tween.All(ctx.Host, moves);
            }

            foreach (var tree in pool)
            foreach (var n in tree.AllNodes())
            {
                views[n].Click.Interactable = n == tree;
                if (n.IsLeaf) continue;
                foreach (var child in new[] { n.Left, n.Right })
                {
                    var line = Art.Rect(linesRoot, "Line", Vector2.one, Palette.Rail, 8, default, false).transform;
                    Art.Line(line, target[n], target[child], 0.08f);
                }
            }
        }

        void OnNodeClicked(HuffNode node)
        {
            if (busy || !ctx.Accepting || !pool.Contains(node)) return;
            if (selected.Contains(node))
            {
                Deselect(node);
                return;
            }
            // Trzecie kliknięcie zastępuje najstarszy wybór.
            if (selected.Count == 2) Deselect(selected[0], false);
            selected.Add(node);
            SetSelected(node, true);
            ctx.Run(Tween.Punch(views[node].T, 0.12f, 0.2f));
            RefreshTray();
        }

        void Deselect(HuffNode node, bool refresh = true)
        {
            if (busy || !selected.Remove(node)) return;
            SetSelected(node, false);
            if (refresh) RefreshTray();
        }

        void SetSelected(HuffNode node, bool on)
        {
            var v = views[node];
            v.Highlight.SetActive(on);
            v.Label.SetClass("wl--selected", on);
        }

        void RefreshTray()
        {
            ctx.Ui.SetMergeTray(selected.Count > 0 ? selected[0] : null, selected.Count > 1 ? selected[1] : null,
                RequestMerge, n => Deselect(n));
        }

        void RequestMerge()
        {
            if (busy || !ctx.Accepting || selected.Count < 2) return;
            ctx.Run(TryMerge());
        }

        void ClearSelection()
        {
            foreach (var n in selected) SetSelected(n, false);
            selected.Clear();
            RefreshTray();
        }

        IEnumerator TryMerge()
        {
            busy = true;
            var a = selected[0];
            var b = selected[1];
            if (!Huffman.IsValidMerge(pool, a, b, out _, out _))
            {
                lamp.Set(LampState.Error);
                ctx.Mistake("To nie są dwie najlżejsze");
                yield return Tween.All(ctx.Host, Tween.Shake(views[a].T), Tween.Shake(views[b].T));
                yield return Tween.Wait(0.2f);
                lamp.Set(LampState.Idle);
                ClearSelection();
                busy = false;
                yield break;
            }

            lamp.Set(LampState.Ok);
            ClearSelection();

            var parent = Huffman.Merge(a, b, nextId++);
            int idx = Mathf.Min(pool.IndexOf(a), pool.IndexOf(b));
            pool.Remove(a);
            pool.Remove(b);
            pool.Insert(idx, parent);

            // Prasa: głowica w dół, koło zębate się kręci, z rynny wysuwa się nowa paczka.
            var headUp = pressHead.position;
            gear.Running = true;
            yield return Tween.Move(pressHead, headUp + Vector3.down * 0.5f, 0.16f, Tween.Linear);
            ctx.Run(Tween.Shake(pressHead.parent, 0.06f, 0.25f));
            yield return Tween.Move(pressHead, headUp, 0.25f);
            gear.Running = false;

            var view = CreatePackageView(parent, MachinePos + new Vector3(0, -1.75f, 0));
            view.T.localScale = Vector3.zero;
            yield return Tween.Scale(view.T, Vector3.one, 0.25f, Tween.OutBack);

            yield return Layout(0.6f);
            lamp.Set(LampState.Idle);
            busy = false;
        }
    }
}
