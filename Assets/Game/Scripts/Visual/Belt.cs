using System.Collections.Generic;
using UnityEngine;

namespace CompressionFactory
{
    public class Belt : MonoBehaviour
    {
        public const float Thickness = 0.5f;
        public bool Running;
        public float Speed = 2.2f;

        readonly List<Transform> ticks = new List<Transform>();
        float tx0, tx1;
        const float TickGap = 0.5f;

        public float TopY => transform.position.y + Thickness * 0.5f;

        public static Belt Create(Transform parent, float x0, float x1, float y, float floorY = Backdrop.FloorY)
        {
            var go = new GameObject("Belt");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(0, y, 0);
            var belt = go.AddComponent<Belt>();
            float len = x1 - x0;

            // Nogi do podłogi
            float h = y - floorY;
            for (float lx = x0 + 0.7f; lx < x1 - 0.3f; lx += 2.6f)
            {
                Art.Rect(go.transform, "Leg", new Vector2(0.16f, h), Palette.MetalDark, 1, new Vector3(lx, -h * 0.5f, 0), false);
                Art.Rect(go.transform, "Foot", new Vector2(0.5f, 0.1f), Palette.Metal, 1, new Vector3(lx, -h + 0.05f, 0), false);
            }

            int n = Mathf.Max(2, Mathf.RoundToInt(len / 1.17f));
            float w = len / n;
            for (int i = 0; i < n; i++)
            {
                string tile = i == 0 ? "conveyor_l" : i == n - 1 ? "conveyor_r" : "conveyor_m";
                Art.Sprite(go.transform, "Tile", Kit.Part(tile, 0, 0, 140, 60), new Vector2(w + 0.01f, Thickness), 3,
                    new Vector3(x0 + (i + 0.5f) * w, 0, 0));
            }

            // Ruchome znaczniki na górnej krawędzi taśmy
            belt.tx0 = x0 + 0.35f;
            belt.tx1 = x1 - 0.35f;
            for (float sx = belt.tx0; sx < belt.tx1; sx += TickGap)
            {
                var t = Art.Rect(go.transform, "Tick", new Vector2(0.14f, 0.05f), new Color(0, 0, 0, 0.3f), 4,
                    new Vector3(sx, Thickness * 0.5f - 0.035f, 0), false);
                belt.ticks.Add(t.transform);
            }
            return belt;
        }

        void Update()
        {
            if (!Running) return;
            float dx = Speed * Time.deltaTime;
            float span = tx1 - tx0;
            foreach (var s in ticks)
            {
                var p = s.localPosition;
                p.x += dx;
                if (p.x > tx1) p.x -= span;
                s.localPosition = p;
            }
        }
    }

    // Tło hali: ściana, okna, rury, drabina, beczki i podłoga z blach (grafiki Kenney, przyciemnione).
    public static class Backdrop
    {
        public const float FloorY = -3.6f;

        public static GameObject Build(Transform parent)
        {
            var root = new GameObject("Backdrop").transform;
            root.SetParent(parent, false);

            Art.Rect(root, "Wall", new Vector2(30f, 14f), Palette.Wall, -100, new Vector3(0, 1f, 0), false);
            Art.Rect(root, "WallLow", new Vector2(30f, 2.2f), Palette.WallDark, -99, new Vector3(0, FloorY + 1.1f, 0), false);

            // Okna hali
            for (int i = -2; i <= 2; i++)
            {
                var w = new GameObject("Window").transform;
                w.SetParent(root, false);
                w.localPosition = new Vector3(i * 4.6f, 2.7f, 0);
                Art.Rect(w, "Frame", new Vector2(2.8f, 1.9f), Palette.Hex("#1c222a"), -98);
                Art.Rect(w, "Glass", new Vector2(2.6f, 1.7f), Palette.Hex("#34465e"), -97);
                Art.Rect(w, "Glow", new Vector2(2.6f, 0.55f), Palette.Hex("#3f5675"), -96, new Vector3(0, 0.57f, 0));
                Art.Rect(w, "MullionV", new Vector2(0.07f, 1.7f), Palette.Hex("#1c222a"), -95, default, false);
                Art.Rect(w, "MullionH", new Vector2(2.6f, 0.07f), Palette.Hex("#1c222a"), -95, default, false);
            }

            // Rury pionowe po bokach
            foreach (float x in new[] { -9.1f, 9.1f })
            {
                for (float y = FloorY + 0.7f; y < 6f; y += 1.4f)
                    Art.Sprite(root, "Pipe", Kit.Part("pipe", 20, 0, 100, 140), new Vector2(0.6f, 1.41f), -94, new Vector3(x, y, 0)).color = Palette.Decor;
            }
            // Rura pozioma pod sufitem
            var pipeH = Art.Sprite(root, "PipeTop", Kit.Part("pipe", 20, 0, 100, 140), new Vector2(0.4f, 19f), -93, new Vector3(0, 4.35f, 0));
            pipeH.transform.localRotation = Quaternion.Euler(0, 0, 90);
            pipeH.color = Palette.Decor * 0.85f;

            // Drabina i znak ostrzegawczy
            for (float y = FloorY + 0.7f; y < 3.5f; y += 1.36f)
                Art.Sprite(root, "Ladder", Kit.Img("ladder"), new Vector2(1.0f, 1.4f), -92, new Vector3(-7.9f, y, 0)).color = Palette.Decor * 0.8f;
            Art.Sprite(root, "Warning", Kit.Part("sign_warning", 20, 20, 100, 100), new Vector2(0.7f, 0.7f), -92, new Vector3(7.9f, 0.4f, 0)).color = new Color(0.6f, 0.65f, 0.6f);

            // Podłoga z blach i pas ostrzegawczy
            for (float x = -10.5f; x <= 10.5f; x += 1.4f)
            {
                Art.Sprite(root, "FloorPlate", Kit.Img("plate"), new Vector2(1.4f, 1.4f), -90, new Vector3(x, FloorY - 0.7f, 0)).color = new Color(0.3f, 0.33f, 0.37f);
                Art.Sprite(root, "Hazard", Kit.Part("hazard_thin", 0, 0, 140, 20), new Vector2(1.4f, 0.16f), -89, new Vector3(x, FloorY - 0.08f, 0)).color = new Color(0.75f, 0.75f, 0.75f);
            }

            // Beczki w rogach hali
            var barrels = new[] { ("barrel_blue", -9.6f), ("barrel_yellow", -8.85f), ("barrel_green", 9.4f) };
            foreach (var (name, x) in barrels)
                Art.Sprite(root, "Barrel", Kit.Part(name, 20, 0, 100, 140), new Vector2(0.7f, 0.98f), -85, new Vector3(x, FloorY + 0.49f, 0)).color = new Color(0.55f, 0.55f, 0.55f);
            return root.gameObject;
        }
    }

    // Taśma w tle menu: przypadkowe klocki jadą bez końca.
    public class Showcase : MonoBehaviour
    {
        const float Y = -2.9f, X0 = -11f, X1 = 11f, Gap = 1.7f;
        readonly List<Transform> blocks = new List<Transform>();
        Belt belt;

        public static Showcase Build(Transform parent)
        {
            var go = new GameObject("Showcase");
            go.transform.SetParent(parent, false);
            var s = go.AddComponent<Showcase>();
            s.belt = Belt.Create(go.transform, -10.6f, 10.6f, Y);
            s.belt.Running = true;
            s.belt.Speed = 1.2f;
            const string symbols = "ABCDEF";
            for (float x = X0; x < X1; x += Gap)
            {
                char c = symbols[Random.Range(0, symbols.Length)];
                var b = BlockView.Create(go.transform, c, Vector3.zero, 20, false);
                b.transform.position = new Vector3(x, s.belt.TopY + b.HalfHeight, 0);
                Destroy(b.GetComponent<Collider2D>());
                s.blocks.Add(b.transform);
            }
            return s;
        }

        void Update()
        {
            float dx = belt.Speed * Time.deltaTime;
            foreach (var b in blocks)
            {
                var p = b.position;
                p.x += dx;
                if (p.x > X1) p.x -= blocks.Count * Gap;
                b.position = p;
            }
        }
    }
}
