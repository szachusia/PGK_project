using System.Collections.Generic;
using UnityEngine;

namespace CompressionFactory
{
    // Gotowe grafiki z Assets/Game/Resources (paczki Kenney). Podmiana pliku = nowa grafika w grze.
    public static class Kit
    {
        static readonly Dictionary<string, Object> cache = new Dictionary<string, Object>();
        static readonly Dictionary<string, Sprite> parts = new Dictionary<string, Sprite>();

        public static Sprite Img(string name) => Load<Sprite>("Art/" + name);
        public static Sprite Icon(string name) => Load<Sprite>("Icons/" + name);

        public static Sprite Block(char symbol) => Img("Blocks/element_" + Art.Style(symbol).Sprite);

        // Fragment grafiki; współrzędne w pikselach od lewego górnego rogu (jak w edytorze grafiki).
        public static Sprite Part(string name, int x, int y, int w, int h)
        {
            string key = $"{name}:{x},{y},{w},{h}";
            if (parts.TryGetValue(key, out var s) && s) return s;
            var src = Img(name);
            if (!src) return null;
            var r = src.rect;
            s = Sprite.Create(src.texture, new Rect(r.x + x, r.y + r.height - y - h, w, h), new Vector2(0.5f, 0.5f), src.pixelsPerUnit);
            s.name = key;
            parts[key] = s;
            return s;
        }

        static T Load<T>(string path) where T : Object
        {
            if (cache.TryGetValue(path, out var o) && o) return o as T;
            var asset = Resources.Load<T>(path);
            if (!asset) Debug.LogWarning($"Brak zasobu: Resources/{path}");
            cache[path] = asset;
            return asset;
        }
    }
}
