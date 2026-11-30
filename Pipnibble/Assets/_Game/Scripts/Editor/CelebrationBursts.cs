using System;
using UnityEngine;

namespace WTF.Editor
{
    /// <summary>
    /// Các kiểu pháo hoa của ếch thường ngoài kiểu "phép + ngôi sao": ruy băng, pháo sáng, pháo vòng, pháo dải.
    /// Mỗi lần nổ chỉ một kiểu. Gọi từ menu WTF/Build/Celebration.
    /// </summary>
    internal static class CelebrationBursts
    {
        private static readonly Color[] Party =
        {
            new Color(1f, 0.28f, 0.35f), new Color(1f, 0.8f, 0.15f), new Color(0.35f, 0.9f, 0.4f),
            new Color(0.25f, 0.72f, 1f), new Color(0.75f, 0.45f, 1f), new Color(1f, 0.55f, 0.8f),
        };

        private static readonly Quaternion Screen = Quaternion.Euler(60f, 0f, 0f); // mặt phẳng màn hình

        public static GameObject[] Build(Func<string, Action<Transform>, GameObject> prefab, Material star, Material paper,
            Material dot, Material ring, Material glow)
        {
            // 1. ruy băng: dải màu bay vồng lên rồi lượn xuống
            var ribbons = prefab("RibbonBurst", root =>
            {
                CelebrationBuilder.Flash(root, "Flash", glow, new Color(1f, 0.9f, 0.7f, 0.9f), 7f, 0.35f);
                for (var i = 0; i < Party.Length; i++)
                {
                    var ps = Streak(root, "Ribbon" + i, paper, Party[i], 7, new Vector2(7f, 15f), new Vector2(0.2f, 0.3f), new Vector2(1.2f, 1.9f), 0.75f, 0.42f);
                    var shape = ps.shape;
                    shape.shapeType = ParticleSystemShapeType.Sphere;
                    shape.radius = 0.2f;
                    Drag(ps, 4.5f, 0.1f);
                    var noise = ps.noise; // lượn sóng như giấy
                    noise.enabled = true;
                    noise.strength = 2.2f;
                    noise.frequency = 0.9f;
                    noise.scrollSpeed = 1.5f;
                }
                CelebrationBuilder.Burst(root, "Bits", paper, 40, new Vector2(4f, 11f), new Vector2(0.12f, 0.22f), new Vector2(0.8f, 1.4f), 0.6f,
                    CelebrationBuilder.Colors(Party[0], Party[1], Party[3]), true);
            });

            // 2. pháo sáng: chùm tia vàng trắng xoè dày, lấp lánh
            var sparkler = prefab("SparklerBurst", root =>
            {
                CelebrationBuilder.Flash(root, "Flash", glow, new Color(1f, 0.95f, 0.6f, 1f), 10f, 0.5f);
                var gold = Streak(root, "Gold", dot, new Color(1f, 0.72f, 0.08f), 70, new Vector2(10f, 21f), new Vector2(0.34f, 0.55f), new Vector2(0.6f, 1.1f), 0.45f, 0.3f);
                Drag(gold, 3f, 0.14f);
                var white = Streak(root, "White", dot, new Color(1f, 0.97f, 0.75f), 40, new Vector2(6f, 14f), new Vector2(0.24f, 0.42f), new Vector2(0.7f, 1.2f), 0.4f, 0.24f);
                Drag(white, 2f, 0.12f);
                var twinkle = CelebrationBuilder.Burst(root, "Twinkle", dot, 60, new Vector2(2f, 13f), new Vector2(0.3f, 0.75f), new Vector2(0.7f, 1.4f), 0.2f,
                    CelebrationBuilder.Colors(Color.white, new Color(1f, 0.9f, 0.4f), new Color(1f, 0.7f, 0.2f)), false);
                var noise = twinkle.noise;
                noise.enabled = true;
                noise.strength = 1.2f;
                noise.frequency = 2f;
            });

            // 3. pháo vòng: hai vòng hạt tròn đều nở ra
            var rings = prefab("RingBurst", root =>
            {
                CelebrationBuilder.Flash(root, "Flash", glow, new Color(0.6f, 0.9f, 1f, 1f), 7f, 0.4f);
                CelebrationBuilder.Flash(root, "Wave", ring, new Color(0.8f, 0.95f, 1f, 1f), 9f, 0.55f, true);
                Ring(root, "Outer", dot, new Color(0.15f, 0.8f, 1f), 36, 13f, 0.75f, 0f);
                Ring(root, "Middle", dot, new Color(1f, 0.3f, 0.72f), 26, 8.5f, 0.68f, 0.1f);
                Ring(root, "Inner", dot, new Color(1f, 0.8f, 0.1f), 16, 4.5f, 0.6f, 0.2f);
                CelebrationBuilder.Burst(root, "Stars", star, 8, new Vector2(4f, 9f), new Vector2(0.45f, 0.8f), new Vector2(0.7f, 1.1f), 0.3f,
                    CelebrationBuilder.Colors(new Color(1f, 0.9f, 0.3f), Color.white, new Color(0.6f, 0.95f, 1f)), true);
            });

            // 4. pháo dải: hai ống bắn chéo lên từ hai bên, giấy dài lật phật rơi
            var poppers = prefab("PopperBurst", root =>
            {
                CelebrationBuilder.Flash(root, "Flash", glow, new Color(1f, 0.75f, 0.85f, 0.9f), 6f, 0.35f);
                foreach (var side in new[] { -1f, 1f })
                    for (var i = 0; i < 3; i++)
                    {
                        var color = Party[(i * 2 + (side < 0f ? 0 : 1)) % Party.Length];
                        var ps = Streak(root, "Popper" + (side < 0f ? "L" : "R") + i, paper, color, 14, new Vector2(11f, 22f), new Vector2(0.24f, 0.38f), new Vector2(0.9f, 1.5f), 0.9f, 0.18f);
                        ps.transform.localPosition = Screen * new Vector3(side * 1.6f, -1.2f, 0f);
                        var shape = ps.shape;
                        shape.shapeType = ParticleSystemShapeType.Cone;
                        shape.angle = 34f;
                        shape.radius = 0.15f;
                        // trục nón mặc định là +z của hệ: quay cho bắn chéo vào giữa phía trên màn hình
                        var aim = Screen * new Vector3(-side * 0.55f, 1f, 0f).normalized;
                        ps.transform.localRotation = Quaternion.LookRotation(aim, Screen * Vector3.back);
                        Drag(ps, 5f, 0.1f);
                    }
                CelebrationBuilder.Burst(root, "Dots", dot, 30, new Vector2(3f, 10f), new Vector2(0.15f, 0.35f), new Vector2(0.5f, 1f), 0.3f,
                    CelebrationBuilder.Colors(Color.white, new Color(1f, 0.8f, 0.4f), new Color(1f, 0.6f, 0.85f)), false);
            });

            return new[] { ribbons, sparkler, rings, poppers };
        }

        /// <summary>Hạt chỉ vẽ cái đuôi (dải dài theo đường bay).</summary>
        private static ParticleSystem Streak(Transform root, string name, Material material, Color color, int count, Vector2 speed,
            Vector2 width, Vector2 life, float gravity, float tail)
        {
            var ps = CelebrationBuilder.Base(root, name, material, count);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(width.x, width.y);
            main.startColor = color;
            main.gravityModifier = gravity;
            var trails = ps.trails;
            trails.enabled = true;
            trails.ratio = 1f;
            trails.lifetime = tail;
            trails.minVertexDistance = 0.08f;
            trails.worldSpace = true;
            trails.dieWithParticles = true;
            trails.sizeAffectsWidth = true;
            trails.inheritParticleColor = true;
            trails.widthOverTrail = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.15f));
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.None;
            renderer.trailMaterial = material;
            CelebrationBuilder.Fade(ps, 0.7f);
            return ps;
        }

        /// <summary>Văng nhanh rồi chậm lại.</summary>
        private static void Drag(ParticleSystem ps, float limit, float dampen)
        {
            var l = ps.limitVelocityOverLifetime;
            l.enabled = true;
            l.limit = limit;
            l.dampen = dampen;
        }

        private static void Ring(Transform root, string name, Material material, Color color, int count, float speed, float size, float delay)
        {
            var ps = Streak(root, name, material, color, count, new Vector2(speed, speed), new Vector2(size, size), new Vector2(0.75f, 0.85f), 0.2f, 0.2f);
            var main = ps.main;
            main.startDelay = delay;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.2f;
            shape.arcMode = ParticleSystemShapeMultiModeValue.BurstSpread;
            shape.rotation = Screen.eulerAngles;
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = material;
            Drag(ps, speed * 0.25f, 0.1f);
        }
    }
}
