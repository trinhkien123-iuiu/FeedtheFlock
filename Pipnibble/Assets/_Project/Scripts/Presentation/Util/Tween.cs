using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WTF.Presentation.Util
{
    /// <summary>Tween tối giản bằng coroutine (không phụ thuộc thư viện ngoài). Mọi hàm đều tự an toàn khi đối tượng bị huỷ giữa chừng.</summary>
    public static class Tween
    {
        public static float EaseOutQuad(float t) => 1f - (1f - t) * (1f - t);
        public static float EaseInOutQuad(float t) => t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) / 2f;
        public static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }

        public static IEnumerator Run(float duration, Action<float> step, Func<float, float> ease = null)
        {
            ease ??= EaseInOutQuad;
            for (var t = 0f; t < duration; t += Time.deltaTime)
            {
                step(ease(Mathf.Clamp01(t / duration)));
                yield return null;
            }
            step(1f);
        }

        public static IEnumerator Move(Transform tr, Vector3 to, float duration, Func<float, float> ease = null)
        {
            var from = tr.position;
            yield return Run(duration, k => { if (tr) tr.position = Vector3.LerpUnclamped(from, to, k); }, ease);
        }

        /// <summary>Đi qua chuỗi điểm với tốc độ đều (đơn vị/giây), quay mặt theo hướng đi nếu <paramref name="face"/>.</summary>
        /// <param name="face">quay mặt theo hướng đi (chỉ trục Y)</param>
        /// <param name="followSlope">nghiêng theo dốc của đoạn đường (khối trượt lên ống), xoay mượt giữa các đoạn</param>
        public static IEnumerator Path(Transform tr, IReadOnlyList<Vector3> points, float speed, bool face = true, bool followSlope = false)
        {
            for (var i = 0; i < points.Count; i++)
            {
                if (!tr) yield break;
                var from = tr.position;
                var to = points[i];
                var dist = Vector3.Distance(from, to);
                if (dist < 1e-4f) continue;
                if (face)
                {
                    var flat = new Vector3(to.x - from.x, 0f, to.z - from.z);
                    if (flat.sqrMagnitude > 1e-6f) tr.rotation = Quaternion.LookRotation(flat, Vector3.up);
                }
                var rotFrom = tr.rotation;
                var rotTo = followSlope ? Quaternion.LookRotation(to - from, Vector3.up) : rotFrom;
                yield return Run(dist / speed, k =>
                {
                    if (!tr) return;
                    tr.position = Vector3.Lerp(from, to, k);
                    if (followSlope) tr.rotation = Quaternion.Slerp(rotFrom, rotTo, Mathf.Clamp01(k * 3f));
                }, t => t);
            }
        }

        /// <summary>Nhảy theo đường parabol tới <paramref name="to"/>.</summary>
        public static IEnumerator Jump(Transform tr, Vector3 to, float height, float duration)
        {
            var from = tr.position;
            yield return Run(duration, k =>
            {
                if (!tr) return;
                var p = Vector3.Lerp(from, to, k);
                p.y += 4f * height * k * (1f - k);
                tr.position = p;
            }, t => t);
        }

        public static IEnumerator Scale(Transform tr, Vector3 to, float duration, Func<float, float> ease = null)
        {
            var from = tr.localScale;
            yield return Run(duration, k => { if (tr) tr.localScale = Vector3.LerpUnclamped(from, to, k); }, ease);
        }

        /// <summary>Lắc ngang (báo chạm không hợp lệ).</summary>
        public static IEnumerator Shake(Transform tr, float amplitude, float duration)
        {
            var basePos = tr.position;
            yield return Run(duration, k =>
            {
                if (tr) tr.position = basePos + tr.right * Mathf.Sin(k * Mathf.PI * 6f) * amplitude * (1f - k);
            }, t => t);
        }
    }
}
