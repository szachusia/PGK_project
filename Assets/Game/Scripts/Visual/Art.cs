using System.Collections.Generic;
using UnityEngine;

namespace CompressionFactory
{
    public class SymbolStyle
    {
        public Color Fill;
        public Vector2 Size;
        public string Sprite;
    }

    // Paleta (art bible): ciemna, industrialna hala + nasycone, czytelne kolory klocków jak w prototypie.
    public static class Palette
    {
        public static readonly Color Wall = Hex("#2a323d");
        public static readonly Color WallDark = Hex("#222932");
        public static readonly Color Floor = Hex("#1b2027");
        public static readonly Color Decor = new Color(0.42f, 0.47f, 0.53f);
        public static readonly Color Metal = Hex("#4b5565");
        public static readonly Color MetalLight = Hex("#7b8698");
        public static readonly Color MetalDark = Hex("#323946");
        public static readonly Color Belt = Hex("#20242c");
        public static readonly Color BeltStripe = Hex("#3a404c");
        public static readonly Color Hazard = Hex("#f5b301");
        public static readonly Color Cardboard = Hex("#c8955a");
        public static readonly Color CardboardDark = Hex("#8f6232");
        public static readonly Color Tape = Hex("#e8c48e");
        public static readonly Color Ok = Hex("#34d399");
        public static readonly Color Error = Hex("#f43f5e");
        public static readonly Color Highlight = Hex("#fde047");
        public static readonly Color Rail = Hex("#9aa4b5");
        public static readonly Color RailActive = Hex("#fbbf24");
        public static readonly Color RailIdle = Hex("#434b59");

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }
    }

    public static class Art
    {
        static Sprite square, circle, roundRect, roundRectSmall, ring;

        public static Sprite Square => square ? square : square = MakeSquare();
        public static Sprite Circle => circle ? circle : circle = MakeCircle(128, 0f);
        public static Sprite Ring => ring ? ring : ring = MakeCircle(128, 0.16f);
        public static Sprite RoundRect => roundRect ? roundRect : roundRect = MakeRoundRect(64, 18);
        public static Sprite RoundRectSmall => roundRectSmall ? roundRectSmall : roundRectSmall = MakeRoundRect(32, 6);

        // Każdy symbol różni się kolorem i (prawie zawsze) kształtem - czytelne także dla daltonistów.
        static readonly Dictionary<char, SymbolStyle> styles = new Dictionary<char, SymbolStyle>
        {
            ['A'] = new SymbolStyle { Fill = Palette.Hex("#7ac142"), Size = new Vector2(0.8f, 0.8f), Sprite = "green_square" },
            ['B'] = new SymbolStyle { Fill = Palette.Hex("#f9c80e"), Size = new Vector2(0.88f, 0.84f), Sprite = "yellow_polygon" },
            ['C'] = new SymbolStyle { Fill = Palette.Hex("#e8463b"), Size = new Vector2(0.92f, 0.92f), Sprite = "red_diamond" },
            ['D'] = new SymbolStyle { Fill = Palette.Hex("#3f9fe0"), Size = new Vector2(1.2f, 0.6f), Sprite = "blue_rectangle" },
            ['E'] = new SymbolStyle { Fill = Palette.Hex("#9b6bcc"), Size = new Vector2(0.88f, 0.84f), Sprite = "purple_polygon" },
            ['F'] = new SymbolStyle { Fill = Palette.Hex("#b8c2c8"), Size = new Vector2(0.92f, 0.92f), Sprite = "grey_diamond" },
        };

        public static SymbolStyle Style(char symbol) => styles.TryGetValue(symbol, out var s) ? s : styles['A'];

        public static string CssColor(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);

        // --- Budowanie prostych obiektów ze sprite'ów ---

        public static SpriteRenderer Rect(Transform parent, string name, Vector2 size, Color color, int order, Vector3 localPos = default, bool rounded = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.color = color;
            sr.sortingOrder = order;
            if (rounded)
            {
                sr.sprite = size.x < 0.5f || size.y < 0.5f ? RoundRectSmall : RoundRect;
                sr.drawMode = SpriteDrawMode.Sliced;
                sr.size = size;
            }
            else
            {
                sr.sprite = Square;
                go.transform.localScale = new Vector3(size.x, size.y, 1f);
            }
            return sr;
        }

        public static SpriteRenderer Disc(Transform parent, string name, float diameter, Color color, int order, Vector3 localPos = default, bool asRing = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = Vector3.one * diameter;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = asRing ? Ring : Circle;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        public static SpriteRenderer Sprite(Transform parent, string name, Sprite sprite, Vector2 size, int order, Vector3 localPos = default)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            var b = sprite.bounds.size;
            go.transform.localScale = new Vector3(size.x / Mathf.Max(0.01f, b.x), size.y / Mathf.Max(0.01f, b.y), 1f);
            return sr;
        }

        public static void Line(Transform line, Vector3 from, Vector3 to, float width)
        {
            var d = to - from;
            line.position = (from + to) * 0.5f;
            line.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            line.localScale = new Vector3(d.magnitude, width, 1f);
        }

        public static void SetSortingOffset(GameObject root, int offset)
        {
            foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true)) sr.sortingOrder += offset;
        }

        // --- Generowanie tekstur ---

        static Sprite MakeSquare()
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[16];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px);
            tex.Apply();
            return UnityEngine.Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        }

        static Sprite MakeCircle(int size, float ringThickness)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            float r = size * 0.5f;
            float inner = r * (1f - ringThickness * 2f);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                float a = Mathf.Clamp01(r - d);
                if (ringThickness > 0f) a *= Mathf.Clamp01(d - inner);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(px);
            tex.Apply();
            return UnityEngine.Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        static Sprite MakeRoundRect(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                float a = Mathf.Clamp01(radius - d + 0.5f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(px);
            tex.Apply();
            // 100 px na jednostkę świata: promień 18 px = 0.18 j. Ramki 9-slice trzymają rogi przy każdym rozmiarze.
            return UnityEngine.Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }
    }
}
