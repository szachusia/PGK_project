using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CompressionFactory
{
    public static class Tween
    {
        public static float Linear(float t) => t;
        public static float OutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);
        public static float InOutCubic(float t) => t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;

        public static float OutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }

        public static float OutBounce(float t)
        {
            const float n1 = 7.5625f, d1 = 2.75f;
            if (t < 1f / d1) return n1 * t * t;
            if (t < 2f / d1) return n1 * (t -= 1.5f / d1) * t + 0.75f;
            if (t < 2.5f / d1) return n1 * (t -= 2.25f / d1) * t + 0.9375f;
            return n1 * (t -= 2.625f / d1) * t + 0.984375f;
        }

        public static IEnumerator Move(Transform tr, Vector3 to, float duration, Func<float, float> ease = null)
        {
            if (!tr) yield break;
            ease ??= InOutCubic;
            var from = tr.position;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                if (!tr) yield break;
                tr.position = Vector3.LerpUnclamped(from, to, ease(t / duration));
                yield return null;
            }
            if (tr) tr.position = to;
        }

        public static IEnumerator Arc(Transform tr, Vector3 to, float height, float duration)
        {
            if (!tr) yield break;
            var from = tr.position;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                if (!tr) yield break;
                float k = t / duration;
                var p = Vector3.Lerp(from, to, InOutCubic(k));
                p.y += Mathf.Sin(k * Mathf.PI) * height;
                tr.position = p;
                yield return null;
            }
            if (tr) tr.position = to;
        }

        public static IEnumerator Scale(Transform tr, Vector3 to, float duration, Func<float, float> ease = null)
        {
            if (!tr) yield break;
            ease ??= OutCubic;
            var from = tr.localScale;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                if (!tr) yield break;
                tr.localScale = Vector3.LerpUnclamped(from, to, ease(t / duration));
                yield return null;
            }
            if (tr) tr.localScale = to;
        }

        public static IEnumerator Rotate(Transform tr, float toZ, float duration)
        {
            if (!tr) yield break;
            float from = tr.localEulerAngles.z;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                if (!tr) yield break;
                tr.localRotation = Quaternion.Euler(0, 0, Mathf.LerpAngle(from, toZ, OutBack(t / duration)));
                yield return null;
            }
            if (tr) tr.localRotation = Quaternion.Euler(0, 0, toZ);
        }

        // Obiekty w trakcie potrząsania/odbicia - drugie wywołanie nie może przejąć przesuniętej pozycji jako bazowej.
        static readonly HashSet<Transform> shaking = new HashSet<Transform>();
        static readonly HashSet<Transform> punching = new HashSet<Transform>();

        public static IEnumerator Shake(Transform tr, float amplitude = 0.12f, float duration = 0.3f)
        {
            if (!tr || !shaking.Add(tr)) yield break;
            var origin = tr.localPosition;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                if (!tr) break;
                float damp = 1f - t / duration;
                tr.localPosition = origin + new Vector3(Mathf.Sin(t * 70f) * amplitude * damp, 0, 0);
                yield return null;
            }
            if (tr) tr.localPosition = origin;
            shaking.Remove(tr);
        }

        public static IEnumerator Punch(Transform tr, float amount = 0.18f, float duration = 0.25f)
        {
            if (!tr || !punching.Add(tr)) yield break;
            var baseScale = tr.localScale;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                if (!tr) break;
                float k = t / duration;
                float s = 1f + Mathf.Sin(k * Mathf.PI) * amount * (1f - k * 0.5f);
                tr.localScale = new Vector3(baseScale.x * s, baseScale.y * (2f - s), baseScale.z);
                yield return null;
            }
            if (tr) tr.localScale = baseScale;
            punching.Remove(tr);
        }

        public static IEnumerator Wait(float seconds)
        {
            for (float t = 0; t < seconds; t += Time.deltaTime) yield return null;
        }

        // Uruchamia kilka animacji równolegle i czeka na wszystkie.
        public static IEnumerator All(MonoBehaviour host, params IEnumerator[] routines)
        {
            var running = new Coroutine[routines.Length];
            for (int i = 0; i < routines.Length; i++) running[i] = host.StartCoroutine(routines[i]);
            foreach (var c in running) yield return c;
        }
    }
}
