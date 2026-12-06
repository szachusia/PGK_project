using System;
using UnityEngine;

namespace CompressionFactory
{
    // Obiekt świata, który da się kliknąć (myszą lub palcem) - patrz WorldPointer.
    public class Clickable : MonoBehaviour
    {
        public Action Clicked;
        public bool Interactable = true;
    }

    public class BlockView : MonoBehaviour
    {
        public char Symbol;
        public Vector2 Size;
        public WorldLabel Label;

        public float HalfHeight => Size.y * 0.5f * transform.localScale.y;

        public static BlockView Create(Transform parent, char symbol, Vector3 position, int order = 20, bool withLabel = true)
        {
            var style = Art.Style(symbol);
            var go = new GameObject($"Block_{symbol}");
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            var view = go.AddComponent<BlockView>();
            view.Symbol = symbol;
            view.Size = style.Size;

            var sprite = Kit.Block(symbol);
            if (sprite) Art.Sprite(go.transform, "Sprite", sprite, style.Size, order);
            else Art.Rect(go.transform, "Sprite", style.Size, style.Fill, order);

            var col = go.AddComponent<BoxCollider2D>();
            col.size = style.Size;

            if (withLabel) view.Label = WorldLabel.Attach(go, symbol.ToString(), Vector3.zero, "wl-block", true);
            return view;
        }
    }

    // Kręci kółkami wózka proporcjonalnie do przejechanej drogi.
    public class Wheels : MonoBehaviour
    {
        public Transform[] Items;
        public float Radius = 0.16f;
        Vector3 last;

        void Start() => last = transform.position;

        void LateUpdate()
        {
            var p = transform.position;
            float dist = (p - last).x;
            last = p;
            if (Mathf.Abs(dist) < 1e-5f) return;
            foreach (var w in Items) if (w) w.Rotate(0, 0, -dist / Radius * Mathf.Rad2Deg);
        }
    }

    // Obraca element w kółko (koła zębate maszyn).
    public class Spin : MonoBehaviour
    {
        public float Speed = 60f;
        public bool Running = true;

        void Update()
        {
            if (Running) transform.Rotate(0, 0, -Speed * Time.deltaTime);
        }
    }

    public static class Pieces
    {
        static readonly Color Shade = new Color(0.55f, 0.55f, 0.55f);

        // Otwarta drewniana skrzynia: tył, (miejsce na klocki), niższy przód, wieko.
        public static GameObject Crate(Transform parent, Vector3 position, Vector2 size, out Transform contents, out GameObject lid)
        {
            var go = new GameObject("Crate");
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            Art.Sprite(go.transform, "Back", Kit.Img("crate_wood"), size, 5).color = Shade;
            Art.Sprite(go.transform, "Front", Kit.Part("crate_wood", 0, 56, 128, 72), new Vector2(size.x, size.y * 0.56f), 40,
                new Vector3(0, -size.y * 0.22f, 0));

            contents = new GameObject("Contents").transform;
            contents.SetParent(go.transform, false);

            lid = new GameObject("Lid");
            lid.transform.SetParent(go.transform, false);
            lid.transform.localPosition = new Vector3(0, size.y * 0.5f, 0);
            Art.Sprite(lid.transform, "Board", Kit.Part("crate_wood", 0, 0, 128, 24), new Vector2(size.x + 0.1f, 0.26f), 45);
            lid.SetActive(false);

            var col = go.AddComponent<BoxCollider2D>();
            col.size = size;
            return go;
        }

        // Metalowy pojemnik sortowni z ikoną symbolu na froncie.
        public static GameObject Bin(Transform parent, Vector3 position, Vector2 size, char symbol, out Transform contents)
        {
            var go = new GameObject($"Bin_{symbol}");
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            Art.Sprite(go.transform, "Back", Kit.Img("plate"), size, 5).color = new Color(0.4f, 0.44f, 0.5f);
            Art.Sprite(go.transform, "Front", Kit.Part("plate", 0, 64, 140, 76), new Vector2(size.x, size.y * 0.55f), 40,
                new Vector3(0, -size.y * 0.225f, 0));
            Art.Rect(go.transform, "Band", new Vector2(size.x - 0.24f, 0.08f), Art.Style(symbol).Fill, 41, new Vector3(0, 0.02f, 0), false);

            var icon = BlockView.Create(go.transform, symbol, position + new Vector3(0, -size.y * 0.25f, 0), 42, false);
            icon.transform.localScale = Vector3.one * 0.5f;
            UnityEngine.Object.Destroy(icon.GetComponent<Collider2D>());

            contents = new GameObject("Contents").transform;
            contents.SetParent(go.transform, false);

            var col = go.AddComponent<BoxCollider2D>();
            col.size = size;
            return go;
        }

        // Paczka (węzeł wewnętrzny drzewa Huffmana) - zamknięta drewniana skrzynka.
        public static GameObject Package(Transform parent, Vector3 position, Vector2 size, int order = 20)
        {
            var go = new GameObject("Package");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            Art.Sprite(go.transform, "Sprite", Kit.Img("crate_wood"), size, order);
            var col = go.AddComponent<BoxCollider2D>();
            col.size = size;
            return go;
        }

        public static GameObject Cart(Transform parent, Vector3 position)
        {
            var go = new GameObject("Cart");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            Art.Sprite(go.transform, "Body", Kit.Img("plate_small"), new Vector2(1.2f, 0.46f), 60, new Vector3(0, 0.02f, 0));
            Art.Sprite(go.transform, "Stripe", Kit.Part("hazard_thin", 0, 0, 140, 20), new Vector2(1.1f, 0.1f), 61, new Vector3(0, 0.12f, 0));
            var wheels = go.AddComponent<Wheels>();
            wheels.Items = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                var w = Art.Sprite(go.transform, "Wheel", Kit.Img("gear"), new Vector2(0.36f, 0.36f), 62, new Vector3(i == 0 ? -0.36f : 0.36f, -0.24f, 0));
                w.color = new Color(0.45f, 0.5f, 0.56f);
                wheels.Items[i] = w.transform;
            }
            wheels.Radius = 0.18f;
            return go;
        }

        // Lampka sygnalizacyjna (kopułka); kolor przełączany przez Lamp.Set.
        public static Lamp MakeLamp(Transform parent, Vector3 localPos, float size, int order)
        {
            var go = new GameObject("Lamp");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var lamp = go.AddComponent<Lamp>();
            lamp.Renderer = Art.Sprite(go.transform, "Dome", Kit.Part("lamp_blue", 20, 60, 100, 80), new Vector2(size, size * 0.8f), order);
            lamp.Set(LampState.Idle);
            return lamp;
        }
    }

    public enum LampState { Idle, Ok, Error }

    public class Lamp : MonoBehaviour
    {
        public SpriteRenderer Renderer;

        public void Set(LampState state)
        {
            if (!Renderer) return;
            string name = state == LampState.Ok ? "lamp_green" : state == LampState.Error ? "lamp_orange" : "lamp_blue";
            Renderer.sprite = Kit.Part(name, 20, 60, 100, 80);
            Renderer.color = state == LampState.Idle ? new Color(0.5f, 0.55f, 0.6f) : Color.white;
        }
    }
}
