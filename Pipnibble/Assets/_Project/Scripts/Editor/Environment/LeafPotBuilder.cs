using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace WTF.Editor
{
    /// <summary>
    /// "Bàn lá": nồi dạng lá theo bản dựng của người thiết kế. Thân, lòng, cổ đế và ghế lá sen được nặn bằng mặt cắt
    /// quay tròn (toạ độ cục bộ của object Toy nên khớp nguyên vật lý, đường băng chuyền); đế, máng và hộp nghiền dùng
    /// lại lưới gốc. Chỉ THÊM object con và tắt renderer cũ — menu (tắt) trả lại đúng như trước.
    /// Material đã có thì giữ nguyên số chỉnh tay; lưới luôn dựng lại.
    /// </summary>
    public static class LeafPotBuilder
    {
        private const string Feature = "Pot";
        private const string GameScene = AssetPaths.GameScene;
        private const string PotName = "LeafPot", SeatName = "LeafSeatBack", OldSeatName = "LeafSeat";
        // ghế lùi ra sau thành bàn (xa tâm bàn) và hạ nhẹ để cọc khuất sau mép; cọc luôn đúng tâm đĩa
        private const float SeatBack = 0.48f, SeatDown = 0.07f;
        // cả chậu dời ra xa đường ray (sang trái, ra sau) so với bàn gốc; máng và hộp nghiền đứng yên
        private static readonly Vector3 PotShift = new Vector3(-0.22f, 0f, 0.42f);
        private const float SkyBack = 4f; // ảnh trời lùi theo hướng nhìn (camera trực giao: trông y nguyên) cho ghế khỏi bị che
        private const string ShiftName = "Shift"; // object con ghi lại độ dời đã áp, để tắt là trả đúng chỗ
        private const float CenterZ = 0.31f;   // tâm bàn trong toạ độ Toy
        private const float Y0 = -0.27f, Y1 = 2.10f, VLip = 0.72f; // khớp leaf_tex.py
        private static readonly Vector3 PlateOffset = new Vector3(0f, -0.08f, -0.86f);
        private static readonly string[] Seats = { "Slots/SeatA", "Slots/SeatB", "Slots/SeatC" };

        [MenuItem("WTF/Build/Leaf Pot (bật)")]
        public static void Enable()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[WTF] Dừng Play trước."); return; }
            var toy = OpenToy();
            Remove(toy);

            var leafTex = Texture(AssetPaths.Texture(Feature, "PotLeaf"));
            var padTex = Texture(AssetPaths.Texture(Feature, "PadLeaf"));
            var leaf = Material("PotLeaf", Color.white, leafTex);
            var floor = Material("PotFloor", Color.white, Texture(AssetPaths.Texture(Feature, "PotFloor")), m => { m.SetFloat("_SpecStrength", 0.03f); m.SetFloat("_RimStrength", 0f); });
            var neck = Material("PotNeck", Color.white, Texture(AssetPaths.Texture(Feature, "PotStep")));
            var baseMat = Material("PotBase", new Color(0.92f, 0.94f, 0.96f), Texture(AssetPaths.Texture(Feature, "PotStep")));
            var belt = Material("PotBelt", Hex("#3B76B8"), null);
            var beltInner = Material("PotBeltInner", Hex("#2F5F9C"), null);
            var housing = Material("PotHousing", Hex("#386480"), null);
            var knob = Material("PotKnob", Hex("#8FD08A"), null);
            var pad = Material("SeatPad", Color.white, padTex);
            var stem = Material("SeatStem", Hex("#4A9440"), null);

            var source = toy.GetComponent<MeshFilter>().sharedMesh;
            var pot = Child(toy, PotName);
            var beltMesh = Extract(source, 2, c => !IsHousing(c));
            var beltInnerMesh = Extract(source, 5, null);
            var mask = new BeltMask();
            mask.Add(beltMesh);
            mask.Add(beltInnerMesh);
            var body = Child(pot, ShiftName);
            body.localPosition = PotShift;
            Part(body, "Bowl", Save(Bowl(mask), "PotBowl"), leaf);
            Part(body, "Floor", Save(Floor(), "PotFloorMesh"), floor);
            // bệ phẳng hai bậc: đĩa rộng ở dưới, bậc tròn nhỏ hơn đỡ chậu lá
            Part(body, "Base", Save(Tier(3.74f, -2.9f, -1.0f, 2.8f), "PotBaseMesh"), baseMat);
            Part(body, "Step", Save(Tier(3.0f, -1.02f, -0.12f, 0.4f), "PotNeckMesh"), neck);
            Part(pot, "Belt", Save(beltMesh, "PotBeltMesh"), belt);
            Part(pot, "Housing", Save(Extract(source, 2, IsHousing), "PotHousingMesh"), housing);
            Part(pot, "BeltInner", Save(beltInnerMesh, "PotBeltInnerMesh"), beltInner);
            Part(pot, "Knob", Save(Extract(source, 0, null), "PotKnobMesh"), knob);
            toy.GetComponent<MeshRenderer>().enabled = false;

            var padMesh = Save(Pad(), "SeatPadMesh");
            var stemMesh = Save(Stem(), "SeatStemMesh");
            var yaw = new[] { -20f, 5f, 28f };
            for (var i = 0; i < Seats.Length; i++)
            {
                var seat = GameObject.Find(Seats[i]).transform;
                foreach (var r in seat.GetComponentsInChildren<MeshRenderer>()) r.enabled = false;
                var outward = Outward(toy, seat, Vector3.zero);
                MoveSeat(toy, seat, outward * SeatBack + Vector3.down * SeatDown + PotShift); // điểm ếch ngồi là con của ghế nên đi theo
                var holder = Child(seat, SeatName);
                Part(holder, "Pad", padMesh, pad).localRotation = Quaternion.Euler(0f, yaw[i], 0f);
                Part(holder, "Stem", stemMesh, stem);
            }

            var plate = toy.Find("Tabela");
            if (plate != null) plate.localPosition = PlateOffset + PotShift; // bảng đếm đưa ra trước bụng bàn mới
            var shadow = toy.Find("ShadowNest");
            if (shadow != null) shadow.gameObject.SetActive(false);
            MovePotRig(toy.TransformVector(PotShift)); // tâm nồi, thành vật lý, chỗ đứng chờ
            FitPhysics(toy);                            // thành va chạm và giới hạn hạt theo viền bàn lá
            MoveSky(SkyBack);
            SaveScene(toy);
            Debug.Log("[WTF] Bật bàn lá.");
        }

        /// <summary>Chỉ dựng lại lưới thân nồi (PotBowl) theo độ phân giải hiện tại — không dời / thay gì khác trong scene.</summary>
        [MenuItem("WTF/Build/Leaf Pot - rebuild bowl mesh only")]
        public static void RebuildBowl()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[WTF] Dừng Play trước."); return; }
            var toy = OpenToy();
            var source = toy.GetComponent<MeshFilter>().sharedMesh;
            var mask = new BeltMask();
            mask.Add(Extract(source, 2, c => !IsHousing(c)));
            mask.Add(Extract(source, 5, null));
            var mesh = Save(Bowl(mask), "PotBowl");
            AssetDatabase.SaveAssets();
            Debug.Log("[WTF] PotBowl: " + mesh.triangles.Length / 3 + " tam giác");
        }

        [MenuItem("WTF/Build/Leaf Pot (tắt)")]
        public static void Disable()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[WTF] Dừng Play trước."); return; }
            var toy = OpenToy();
            Remove(toy);
            SaveScene(toy);
            Debug.Log("[WTF] Tắt bàn lá.");
        }

        private static void Remove(Transform toy)
        {
            RoundPhysics();
            var shift = Vector3.zero;
            var pot = toy.Find(PotName);
            if (pot != null)
            {
                var marker = pot.Find(ShiftName);
                if (marker != null) shift = marker.localPosition;
                Object.DestroyImmediate(pot.gameObject);
            }
            if (shift != Vector3.zero)
            {
                MovePotRig(-toy.TransformVector(shift));
                MoveSky(-SkyBack);
            }
            toy.GetComponent<MeshRenderer>().enabled = true;
            foreach (var path in Seats)
            {
                var seat = GameObject.Find(path).transform;
                var holder = seat.Find(SeatName);
                if (holder != null)
                {
                    Object.DestroyImmediate(holder.gameObject);
                    MoveSeat(toy, seat, -(Outward(toy, seat, shift) * SeatBack + Vector3.down * SeatDown + shift));
                }
                var old = seat.Find(OldSeatName);
                if (old != null) Object.DestroyImmediate(old.gameObject);
                foreach (var r in seat.GetComponentsInChildren<MeshRenderer>()) r.enabled = true;
            }
            var plate = toy.Find("Tabela");
            if (plate != null) plate.localPosition = Vector3.zero;
            var shadow = toy.Find("ShadowNest");
            if (shadow != null) shadow.gameObject.SetActive(true);
        }

        /// <summary>Hướng từ tâm bàn ra ghế (toạ độ Toy, nằm ngang); shift = độ dời đang cộng vào ghế.</summary>
        private static Vector3 Outward(Transform toy, Transform seat, Vector3 shift)
        {
            var at = toy.InverseTransformPoint(seat.position) - shift;
            return new Vector3(at.x, 0f, at.z - CenterZ).normalized;
        }

        private static void MoveSeat(Transform toy, Transform seat, Vector3 local) => // điểm ếch ngồi là con của ghế nên đi theo
            seat.position += toy.TransformVector(local);

        private const string WallsName = "LeafWalls";
        private const float LeafAim = 1.8f, RoundAim = 1.45f; // bán kính chọn chỗ hạt rơi: bàn lá rộng lòng hơn bàn gốc
        private const float WallInset = 0.04f, WallThickness = 0.5f, WallHeight = 1.4f;

        /// <summary>Thay thành tròn bằng thành đi theo viền trong của bàn lá (kể cả mũi gấp), và ghi viền cho PotView.</summary>
        private static void FitPhysics(Transform toy)
        {
            var view = new SerializedObject(Object.FindObjectOfType<WTF.Presentation.Pot.PotView>(true));
            var physics = (Transform)view.FindProperty("_physicsRoot").objectReferenceValue;
            foreach (var c in physics.GetComponentsInChildren<BoxCollider>(true))
                if (c.name.StartsWith("Wall_")) SetEnabled(c, false);

            const int samples = 120;
            _path = null;
            var inner = BowlProfile[BowlProfile.Length - 1].x;
            var outline = new Vector2[samples];
            for (var i = 0; i < samples; i++)
            {
                var edge = Offset(-180f + 360f * i / samples, inner - LipRadius - WallInset) + new Vector2(PotShift.x, PotShift.z + CenterZ);
                var local = physics.InverseTransformPoint(toy.TransformPoint(new Vector3(edge.x, 2.3f, edge.y)));
                outline[i] = new Vector2(local.x, local.z);
            }

            var walls = Child(physics, WallsName);
            var floor = Child(walls, "Floor").gameObject.AddComponent<BoxCollider>();
            floor.size = new Vector3(7.5f, 3f, 7.5f);
            floor.center = new Vector3(0f, -1.5f, 0f);
            var like = physics.GetComponentsInChildren<BoxCollider>(true)[0];
            floor.sharedMaterial = like.sharedMaterial;
            var middle = Vector2.zero;
            foreach (var p in outline) middle += p / samples;
            const int step = 2;
            for (var i = 0; i < samples; i += step)
            {
                Vector2 a = outline[i], b = outline[(i + step) % samples], along = b - a;
                var outward = new Vector2(along.y, -along.x).normalized;
                if (Vector2.Dot(outward, (a + b) * 0.5f - middle) < 0f) outward = -outward;
                var at = (a + b) * 0.5f + outward * (WallThickness * 0.5f);
                var wall = Child(walls, "LeafWall_" + i / step);
                wall.localPosition = new Vector3(at.x, WallHeight * 0.5f, at.y);
                wall.localRotation = Quaternion.LookRotation(new Vector3(outward.x, 0f, outward.y), Vector3.up);
                var box = wall.gameObject.AddComponent<BoxCollider>();
                box.size = new Vector3(along.magnitude + 0.06f, WallHeight, WallThickness);
                box.sharedMaterial = like.sharedMaterial;
            }

            var shape = walls.gameObject.AddComponent<WTF.Presentation.Pot.PotShape>();
            shape.SetOutline(outline);
            view.FindProperty("_shape").objectReferenceValue = shape;
            view.FindProperty("_aimRadius").floatValue = LeafAim;
            view.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Trả thành va chạm tròn như bàn gốc.</summary>
        private static void RoundPhysics()
        {
            var component = Object.FindObjectOfType<WTF.Presentation.Pot.PotView>(true);
            if (component == null) return;
            var view = new SerializedObject(component);
            var physics = (Transform)view.FindProperty("_physicsRoot").objectReferenceValue;
            var walls = physics.Find(WallsName);
            if (walls == null) return;
            Object.DestroyImmediate(walls.gameObject);
            foreach (var c in physics.GetComponentsInChildren<BoxCollider>(true))
                if (c.name.StartsWith("Wall_")) SetEnabled(c, true);
            view.FindProperty("_shape").objectReferenceValue = null;
            view.FindProperty("_aimRadius").floatValue = RoundAim;
            view.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetEnabled(Collider c, bool on)
        {
            c.enabled = on;
            EditorUtility.SetDirty(c);
            PrefabUtility.RecordPrefabInstancePropertyModifications(c);
        }

        private static void MoveSky(float distance)
        {
            var camera = Camera.main;
            if (camera == null) return;
            foreach (var name in new[] { "Environment/BG_Sky", "Environment/BG_Clouds" })
            {
                var sky = GameObject.Find(name);
                if (sky == null) continue;
                sky.transform.position += camera.transform.forward * distance;
                EditorUtility.SetDirty(sky.transform);
                PrefabUtility.RecordPrefabInstancePropertyModifications(sky.transform);
            }
        }

        /// <summary>Dời những thứ trong PotView bám theo tâm bàn: tâm nồi, thành vật lý, chỗ ếch đứng chờ.</summary>
        private static void MovePotRig(Vector3 world)
        {
            var so = new SerializedObject(Object.FindObjectOfType<WTF.Presentation.Pot.PotView>(true));
            var moved = new List<Transform> { (Transform)so.FindProperty("_potCenter").objectReferenceValue, (Transform)so.FindProperty("_physicsRoot").objectReferenceValue };
            var waits = so.FindProperty("_waitSpots");
            for (var i = 0; i < waits.arraySize; i++) moved.Add((Transform)waits.GetArrayElementAtIndex(i).objectReferenceValue);
            for (var i = 0; i < moved.Count; i++)
            {
                var t = moved[i];
                if (t == null || moved.Exists(o => o != t && o != null && t.IsChildOf(o))) continue;
                t.position += world;
                EditorUtility.SetDirty(t);
                PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            }
        }

        private static Transform OpenToy()
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != GameScene) EditorSceneManager.OpenScene(GameScene);
            return GameObject.Find("Environment/Toy").transform;
        }

        private static void SaveScene(Transform toy)
        {
            EditorSceneManager.MarkSceneDirty(toy.gameObject.scene);
            EditorSceneManager.SaveScene(toy.gameObject.scene);
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ hình khối
        // mặt cắt ngoài của thân bàn, từ đáy lên mép rồi vòng vào trong (bán kính, độ cao)
        private static readonly Vector2[] BowlProfile =
        {
            new Vector2(1.75f, -0.27f), new Vector2(2.62f, -0.06f), new Vector2(3.16f, 0.38f), new Vector2(3.47f, 0.88f),
            new Vector2(3.56f, 1.42f), new Vector2(3.52f, 1.82f), new Vector2(3.45f, 2.10f), // thành ngoài cong liền
            new Vector2(3.40f, 2.23f), new Vector2(3.37f, 2.31f),
            new Vector2(3.345f, 2.37f), new Vector2(3.325f, 2.42f), new Vector2(3.28f, 2.465f),   // cạnh ngoài mặt mép
            new Vector2(3.215f, 2.485f),
            new Vector2(3.11f, 2.49f), new Vector2(3.01f, 2.485f), new Vector2(2.965f, 2.462f), new Vector2(2.945f, 2.41f), // mặt mép dẹt
            new Vector2(2.945f, 2.31f), new Vector2(2.945f, 2.22f),                          // thành trong đứng
        };
        private const int LipStart = 6; // từ điểm này là mép: không bị khoét cho máng

        private const float BeltGap = 0.02f;  // khe hở chừa giữa thân bàn và ray
        private const float LipRadius = 3.12f; // bán kính đường tâm của mép tròn ở chỗ không bị cuộn

        // đường mép nhìn từ trên xuống: (góc tham số, x, z so với tâm bàn). Đo bằng tia từ camera qua mép trong ảnh dựng:
        // phía trước phồng một mấu cạnh máng, rồi gấp gắt thành mũi chìa vào lòng bàn, sau đó đi chéo ra sau hộp nghiền.
        private static readonly Vector3[] Notch =
        {
            new Vector3(0f, 0.05f, -3.12f), new Vector3(15f, 0.86f, -3.03f), new Vector3(25f, 1.47f, -2.86f), new Vector3(31f, 1.83f, -2.63f),
            new Vector3(36f, 2.10f, -2.42f), new Vector3(40f, 2.25f, -2.18f), new Vector3(44f, 2.20f, -1.98f), new Vector3(47.5f, 2.08f, -1.86f),
            new Vector3(51f, 2.04f, -1.72f), new Vector3(54.5f, 2.12f, -1.59f), new Vector3(58f, 2.33f, -1.49f), new Vector3(65f, 2.70f, -1.28f),
            new Vector3(76f, 3.02f, -0.80f), new Vector3(89f, 3.14f, -0.15f), new Vector3(100f, 3.10f, 0.52f),
        };

        private static Vector3[] _path; // điểm điều khiển đủ một vòng

        private static Vector3[] Path()
        {
            if (_path != null) return _path;
            var list = new List<Vector3>();
            foreach (var a in new[] { -180f, -160f, -140f, -120f, -100f, -80f, -60f, -40f, -20f }) list.Add(Circle(a));
            list.AddRange(Notch);
            foreach (var a in new[] { 115f, 135f, 157f, 180f }) list.Add(Circle(a));
            return _path = list.ToArray();

            Vector3 Circle(float a)
            {
                var q = Polar(a, LipRadius);
                return new Vector3(a, q.x, q.y);
            }
        }

        private static Vector2 Polar(float angle, float radius)
        {
            var rad = angle * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(rad) * radius, -Mathf.Cos(rad) * radius);
        }

        /// <summary>Điểm trên đường mép (Catmull-Rom hướng tâm: không vọt lố ở khúc gấp).</summary>
        private static Vector2 Rim(float angle)
        {
            var p = Path();
            var n = p.Length - 1; // điểm cuối trùng điểm đầu
            angle = Mathf.Repeat(angle + 180f, 360f) - 180f;
            var i = 0;
            while (i < n - 1 && angle > p[i + 1].x) i++;
            Vector2 At(int k)
            {
                k = ((k % n) + n) % n;
                return new Vector2(p[k].y, p[k].z);
            }
            return Centripetal(At(i - 1), At(i), At(i + 1), At(i + 2), Mathf.InverseLerp(p[i].x, p[i + 1].x, angle));
        }

        private static Vector2 Centripetal(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float u)
        {
            float Knot(float t, Vector2 a, Vector2 b) => t + Mathf.Max(1e-3f, Mathf.Sqrt((b - a).magnitude));
            float t0 = 0f, t1 = Knot(t0, p0, p1), t2 = Knot(t1, p1, p2), t3 = Knot(t2, p2, p3);
            var t = Mathf.Lerp(t1, t2, u);
            var a1 = Vector2.LerpUnclamped(p0, p1, (t - t0) / (t1 - t0));
            var a2 = Vector2.LerpUnclamped(p1, p2, (t - t1) / (t2 - t1));
            var a3 = Vector2.LerpUnclamped(p2, p3, (t - t2) / (t3 - t2));
            var b1 = Vector2.LerpUnclamped(a1, a2, (t - t0) / (t2 - t0));
            var b2 = Vector2.LerpUnclamped(a2, a3, (t - t1) / (t3 - t1));
            return Vector2.LerpUnclamped(b1, b2, (t - t1) / (t2 - t1));
        }

        /// <summary>Pháp tuyến hướng ra ngoài của đường mép: bề dày mép giữ đều cả ở khúc gấp.</summary>
        private static Vector2 RimNormal(float angle)
        {
            var t = Rim(angle + 0.7f) - Rim(angle - 0.7f);
            return new Vector2(t.y, -t.x).normalized;
        }

        /// <summary>Điểm lệch khỏi đường mép một đoạn; ở khúc gấp thu đoạn lệch lại để mặt không tự gập chồng lên nhau.</summary>
        private static Vector2 Offset(float angle, float distance)
        {
            Vector2 a = Rim(angle - 2f), b = Rim(angle), c = Rim(angle + 2f);
            float ab = (b - a).magnitude, bc = (c - b).magnitude, ca = (a - c).magnitude;
            var cross = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
            var normal = RimNormal(angle);
            if (Mathf.Abs(cross) > 1e-6f)
            {
                var radius = ab * bc * ca / (2f * Mathf.Abs(cross));
                var inside = Vector2.Dot((a + c) * 0.5f - b, normal) * distance > 0f; // lệch về phía tâm cong
                if (inside) distance = Mathf.Sign(distance) * Mathf.Min(Mathf.Abs(distance), radius * 0.85f);
            }
            return b + normal * distance;
        }

        // thân bàn cạnh khúc gấp: (góc, độ thụt so với thân tròn). Múi phía trước giữ đầy tới mũi rồi cuộn sâu vào trong,
        // ăn suốt từ vành xuống đáy; ra sau hộp nghiền thì trở lại tròn.
        private static readonly Vector2[] BodyFold =
        {
            new Vector2(-180f, 0f), new Vector2(26f, 0f), new Vector2(38f, 0.03f), new Vector2(46f, -0.08f),
            new Vector2(54f, -0.26f), new Vector2(64f, -0.18f), new Vector2(76f, 0f), new Vector2(180f, 0f),
        };

        /// <summary>Độ thụt của thân tại một góc, vuốt tròn theo độ rộng spread (độ): càng xuống thấp càng mềm.</summary>
        private static float Fold(float angle, float spread)
        {
            float sum = 0f, weight = 0f;
            for (var k = -8; k <= 8; k++)
            {
                var w = Mathf.Exp(-k * k / 18f);
                var a = Mathf.Repeat(angle + k * spread / 4f + 180f, 360f) - 180f;
                var i = 0;
                while (i < BodyFold.Length - 2 && a > BodyFold[i + 1].x) i++;
                sum += w * Mathf.Lerp(BodyFold[i].y, BodyFold[i + 1].y, Mathf.InverseLerp(BodyFold[i].x, BodyFold[i + 1].x, a));
                weight += w;
            }
            return sum / weight;
        }

        private static float Smooth(float from, float to, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, x));

        private static Mesh Bowl(BeltMask belt)
        {
            const int seg = 180, sub = 4; // 360×6 cho ~78k tam giác — quá nặng cho điện thoại; 180×4 vẫn tròn mịn ở khoảng nhìn của game
            var pts = new List<Vector2>();
            for (var i = 0; i < BowlProfile.Length - 1; i++)
                for (var k = 0; k < sub; k++) pts.Add(Catmull(BowlProfile, i, k / (float)sub));
            pts.Add(BowlProfile[BowlProfile.Length - 1]);
            var lipPoint = LipStart * sub;
            _path = null;

            var grid = new Vector2[seg + 1, pts.Count];
            for (var i = 0; i <= seg; i++)
            {
                var angle = -180f + 360f * i / seg;
                for (var j = 0; j < pts.Count; j++)
                {
                    var p = pts[j];
                    var lip = Smooth(2.05f, 2.42f, p.y); // sát mép bám đúng đường gấp, dưới đó là múi tròn của thân
                    var fold = Fold(angle, Mathf.Lerp(14f, 7f, Smooth(0.5f, 2.1f, p.y)));
                    var belly = Polar(angle, p.x + fold * Smooth(-0.35f, 0.75f, p.y));
                    grid[i, j] = Vector2.Lerp(belly, Offset(angle, p.x - LipRadius), lip);
                }
            }
            ClearBelt(grid, pts, lipPoint, belt);

            return Grid(seg, pts.Count, (i, j) => new Vector3(grid[i, j].x, pts[j].y, CenterZ + grid[i, j].y),
                j => j <= lipPoint
                    ? Mathf.Clamp01((pts[j].y - Y0) / (Y1 - Y0)) * VLip
                    : Mathf.Lerp(VLip, 1f, (j - lipPoint) / (float)(pts.Count - 1 - lipPoint)));
        }

        /// <summary>
        /// Thân bàn không được che đường ray khi nhìn từ camera: chỗ nào che thì thụt vào đủ để lộ ray, rồi làm mượt
        /// tỉ lệ thụt (chỉ thụt thêm, không phồng lại) nên khối vẫn tròn đều.
        /// </summary>
        private static void ClearBelt(Vector2[,] grid, List<Vector2> pts, int lipPoint, BeltMask belt)
        {
            int columns = grid.GetLength(0) - 1, rows = pts.Count;
            float Weight(float y) => 1f - Smooth(1.1f, 2.55f, y);
            var need = new float[columns];
            for (var i = 0; i < columns; i++)
            {
                var column = 1f;
                for (var j = 0; j <= lipPoint; j++)
                {
                    var w = Weight(pts[j].y);
                    if (w < 0.3f) continue; // sát mép: để đường mép quyết định hình
                    var f = 1f;
                    while (f > 0.8f && belt.Hides(PotShift + new Vector3(grid[i, j].x * (f - BeltGap), pts[j].y, CenterZ + grid[i, j].y * (f - BeltGap))))
                        f -= 0.005f;
                    column = Mathf.Min(column, 1f - (1f - f) / w);
                }
                need[i] = Mathf.Max(0.8f, column);
            }
            // nới vùng thụt sang hai bên rồi vuốt mượt theo vòng: mỗi góc một tỉ lệ nên không thành gờ
            var spread = new float[columns];
            for (var i = 0; i < columns; i++)
            {
                var min = 1f;
                for (var d = -14; d <= 14; d++) min = Mathf.Min(min, need[(i + d + columns) % columns]);
                spread[i] = min;
            }
            for (var pass = 0; pass < 160; pass++)
            {
                var from = (float[])spread.Clone();
                for (var i = 0; i < columns; i++)
                    spread[i] = from[i] * 0.5f + (from[(i + 1) % columns] + from[(i + columns - 1) % columns]) * 0.25f;
            }
            for (var i = 0; i <= columns; i++)
                for (var j = 0; j < rows; j++)
                    grid[i, j] *= Mathf.Lerp(1f, spread[i % columns], Weight(pts[j].y));
        }

        /// <summary>Hình chiếu của máng và hộp nghiền lên màn hình (camera trực giao nghiêng 60°, object Toy nghiêng 30°).</summary>
        private sealed class BeltMask
        {
            private const float Cell = 0.25f;
            private readonly Dictionary<Vector2Int, List<Vector3[]>> _buckets = new Dictionary<Vector2Int, List<Vector3[]>>();

            // x, y = vị trí trên màn hình; z = độ sâu (nhỏ hơn = gần camera hơn)
            private static Vector3 View(Vector3 p) => new Vector3(p.x, 0.866f * p.y + 0.5f * p.z, -0.5f * p.y + 0.866f * p.z);

            public void Add(Mesh mesh)
            {
                var v = mesh.vertices;
                var t = mesh.triangles;
                for (var i = 0; i < t.Length; i += 3)
                {
                    var tri = new[] { View(v[t[i]]), View(v[t[i + 1]]), View(v[t[i + 2]]) };
                    var min = Vector3.Min(tri[0], Vector3.Min(tri[1], tri[2]));
                    var max = Vector3.Max(tri[0], Vector3.Max(tri[1], tri[2]));
                    for (var x = Mathf.FloorToInt(min.x / Cell); x <= Mathf.FloorToInt(max.x / Cell); x++)
                        for (var y = Mathf.FloorToInt(min.y / Cell); y <= Mathf.FloorToInt(max.y / Cell); y++)
                        {
                            var key = new Vector2Int(x, y);
                            if (!_buckets.TryGetValue(key, out var list)) _buckets[key] = list = new List<Vector3[]>();
                            list.Add(tri);
                        }
                }
            }

            /// <summary>Điểm này có đứng chắn trước máng không.</summary>
            public bool Hides(Vector3 local)
            {
                var q = View(local);
                if (!_buckets.TryGetValue(new Vector2Int(Mathf.FloorToInt(q.x / Cell), Mathf.FloorToInt(q.y / Cell)), out var list)) return false;
                foreach (var t in list)
                {
                    var area = (t[1].x - t[0].x) * (t[2].y - t[0].y) - (t[2].x - t[0].x) * (t[1].y - t[0].y);
                    if (Mathf.Abs(area) < 1e-6f) continue;
                    var b = ((q.x - t[0].x) * (t[2].y - t[0].y) - (t[2].x - t[0].x) * (q.y - t[0].y)) / area;
                    var c = ((t[1].x - t[0].x) * (q.y - t[0].y) - (q.x - t[0].x) * (t[1].y - t[0].y)) / area;
                    if (b < 0f || c < 0f || b + c > 1f) continue;
                    if (q.z < t[0].z + b * (t[1].z - t[0].z) + c * (t[2].z - t[0].z) - 0.01f) return true;
                }
                return false;
            }
        }

        private static Mesh Floor()
        {
            const int seg = 360;
            var scale = new[] { 1f, 0.66f, 0.33f, 0.001f };
            var inner = BowlProfile[BowlProfile.Length - 1].x;
            var floor = Grid(seg, scale.Length, (i, j) =>
            {
                var angle = -180f + 360f * i / seg;
                var edge = Offset(angle, inner - LipRadius + 0.07f) * scale[j];
                return new Vector3(edge.x, 2.3f, CenterZ + edge.y);
            }, j => j / 3f);
            // độ đậm nhạt theo khoảng cách tới tâm (không chạy theo khúc gấp, kẻo in bóng lạ quanh mũi)
            var verts = floor.vertices;
            var uvs = floor.uv;
            for (var i = 0; i < verts.Length; i++)
                uvs[i].y = Mathf.Clamp01(1f - new Vector2(verts[i].x, verts[i].z - CenterZ).magnitude / 3f);
            floor.uv = uvs;
            return floor;
        }

        /// <summary>Một bậc bệ: thành đứng, mặt trên phẳng, cạnh vát nhỏ cho nét.</summary>
        private static Mesh Tier(float radius, float bottom, float top, float inner)
        {
            var p = new[]
            {
                new Vector2(radius, bottom), new Vector2(radius, top - 0.17f), new Vector2(radius - 0.025f, top - 0.075f),
                new Vector2(radius - 0.075f, top - 0.022f), new Vector2(radius - 0.16f, top), new Vector2(inner, top), new Vector2(0.001f, top),
            };
            return Revolve(144, p.Length, (angle, j) => p[j], j => j / (p.Length - 1f));
        }

        private static Vector2 Catmull(Vector2[] p, int i, float t)
        {
            Vector2 p0 = p[Mathf.Max(0, i - 1)], p1 = p[i], p2 = p[i + 1], p3 = p[Mathf.Min(p.Length - 1, i + 2)];
            return Centripetal(p0, p1, p2, p3, t);
        }

        /// <summary>Quay mặt cắt quanh trục đứng của bàn. Góc 0 = phía trước (-z), +90 = bên phải.</summary>
        private static Mesh Revolve(int segments, int count, System.Func<float, int, Vector2> point, System.Func<int, float> v) =>
            Grid(segments, count, (i, j) =>
            {
                var angle = -180f + 360f * i / segments;
                var p = point(angle, j);
                var at = Polar(angle, p.x);
                return new Vector3(at.x, p.y, CenterZ + at.y);
            }, v);

        /// <summary>Lưới khép kín theo vòng (cột 0 trùng cột cuối), hàng đi dọc mặt cắt.</summary>
        private static Mesh Grid(int segments, int count, System.Func<int, int, Vector3> point, System.Func<int, float> v)
        {
            var verts = new Vector3[(segments + 1) * count];
            var uvs = new Vector2[verts.Length];
            for (var i = 0; i <= segments; i++)
                for (var j = 0; j < count; j++)
                {
                    verts[i * count + j] = point(i, j);
                    uvs[i * count + j] = new Vector2(i / (float)segments, v(j));
                }
            var tris = new List<int>(segments * (count - 1) * 6);
            for (var i = 0; i < segments; i++)
                for (var j = 0; j < count - 1; j++)
                {
                    int a = i * count + j, b = a + count;
                    tris.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
                }
            var mesh = new Mesh { vertices = verts, uv = uvs, triangles = tris.ToArray() };
            mesh.RecalculateNormals();
            // hàn pháp tuyến ở đường nối ±180°
            var normals = mesh.normals;
            for (var j = 0; j < count; j++)
            {
                var n = (normals[j] + normals[segments * count + j]).normalized;
                normals[j] = normals[segments * count + j] = n;
            }
            mesh.normals = normals;
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Ghế lá sen: đĩa dày bo tròn, mặt trên chiếu ảnh gân lá.</summary>
        private static Mesh Pad()
        {
            var p = new[]
            {
                new Vector2(0.001f, 0.50f), new Vector2(0.56f, 0.50f), new Vector2(0.68f, 0.52f), new Vector2(0.725f, 0.58f),
                new Vector2(0.73f, 0.64f), new Vector2(0.715f, 0.715f), new Vector2(0.66f, 0.75f), new Vector2(0.45f, 0.755f),
                new Vector2(0.001f, 0.755f),
            };
            var mesh = Revolve(72, p.Length, (angle, j) => p[j], j => 0f);
            var verts = mesh.vertices;
            var uvs = new Vector2[verts.Length];
            for (var i = 0; i < verts.Length; i++)
            {
                verts[i].z -= CenterZ; // ghế có tâm riêng
                uvs[i] = new Vector2(verts[i].x / 1.5f + 0.5f, verts[i].z / 1.5f + 0.5f);
            }
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh Stem()
        {
            var p = new[] { new Vector2(0.27f, -1.5f), new Vector2(0.23f, -0.6f), new Vector2(0.21f, 0.2f), new Vector2(0.25f, 0.38f), new Vector2(0.34f, 0.43f) };
            var mesh = Revolve(32, p.Length, (angle, j) => p[j], j => j / (p.Length - 1f));
            var verts = mesh.vertices;
            for (var i = 0; i < verts.Length; i++) verts[i].z -= CenterZ;
            mesh.vertices = verts;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static bool IsHousing(Bounds b) => b.center.y > 1.7f && b.center.x > 2.5f && b.size.x < 2f;

        /// <summary>Tách một submesh của lưới gốc; keep lọc theo từng khối rời (null = lấy hết).</summary>
        private static Mesh Extract(Mesh source, int sub, System.Func<Bounds, bool> keep)
        {
            var v = source.vertices;
            var n = source.normals;
            var tris = source.GetTriangles(sub);
            var parent = new int[v.Length];
            for (var i = 0; i < v.Length; i++) parent[i] = i;
            int Find(int x)
            {
                while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; }
                return x;
            }
            var welded = new Dictionary<Vector3Int, int>();
            foreach (var i in tris)
            {
                var key = Vector3Int.RoundToInt(v[i] * 500f);
                if (welded.TryGetValue(key, out var j)) parent[Find(i)] = Find(j);
                else welded[key] = i;
            }
            for (var t = 0; t < tris.Length; t += 3)
            {
                parent[Find(tris[t + 1])] = Find(tris[t]);
                parent[Find(tris[t + 2])] = Find(tris[t]);
            }
            var bounds = new Dictionary<int, Bounds>();
            foreach (var i in tris)
            {
                var root = Find(i);
                if (!bounds.TryGetValue(root, out var b)) b = new Bounds(v[i], Vector3.zero);
                b.Encapsulate(v[i]);
                bounds[root] = b;
            }
            var map = new Dictionary<int, int>();
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var output = new List<int>();
            for (var t = 0; t < tris.Length; t += 3)
            {
                if (keep != null && !keep(bounds[Find(tris[t])])) continue;
                for (var k = 0; k < 3; k++)
                {
                    var i = tris[t + k];
                    if (!map.TryGetValue(i, out var at))
                    {
                        at = map[i] = verts.Count;
                        verts.Add(v[i]);
                        normals.Add(n[i]);
                    }
                    output.Add(at);
                }
            }
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetTriangles(output, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // ------------------------------------------------------------------ asset
        private static Mesh Save(Mesh mesh, string name)
        {
            var path = AssetPaths.Mesh(Feature, name);
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                mesh.name = name;
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            existing.Clear(); // ghi qua API để lưới trên GPU cũng được nạp lại
            existing.vertices = mesh.vertices;
            existing.normals = mesh.normals;
            existing.uv = mesh.uv;
            existing.triangles = mesh.triangles;
            existing.RecalculateBounds();
            EditorUtility.SetDirty(existing);
            existing.name = name;
            return existing;
        }

        private static Texture2D Texture(string path)
        {
            AssetDatabase.ImportAsset(path);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            if (ti.wrapMode != TextureWrapMode.Clamp || ti.maxTextureSize != 2048)
            {
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.maxTextureSize = 2048;
                ti.anisoLevel = 4;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;

        private static Material Material(string name, Color color, Texture2D map, System.Action<Material> setup = null)
        {
            var path = AssetPaths.Material(Feature, name);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(Shader.Find("WTF/Soft Toy")) { name = name };
            m.SetColor("_BaseColor", color);
            if (map != null) m.SetTexture("_BaseMap", map);
            setup?.Invoke(m);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static Transform Child(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.layer = parent.gameObject.layer;
            return go.transform;
        }

        private static Transform Part(Transform parent, string name, Mesh mesh, Material material)
        {
            var t = Child(parent, name);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
            return t;
        }
    }
}
