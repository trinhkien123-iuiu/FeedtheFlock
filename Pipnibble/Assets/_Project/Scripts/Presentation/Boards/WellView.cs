using System.Collections.Generic;
using TMPro;
using UnityEngine;
using WTF.Core.Grid;
using WTF.Data.Config;
using WTF.Presentation.Objects;

namespace WTF.Presentation.Boards
{
    /// <summary>
    /// Giếng: biển số vật còn trong hàng đợi; mỗi lần nhả thì thân giếng nén xuống rồi bật cao ("khạc"), bụi phụt ở miệng,
    /// số nảy to và giảm 1. Hết hàng đợi thì cất biển số.
    /// Trong ống có mô hình tí hon của vật sắp được nhả (như bản gốc).
    /// </summary>
    public sealed class WellView : MonoBehaviour
    {
        [Tooltip("Phần hình nén / giãn khi nhả (không gồm biển số)")]
        [SerializeField] private Transform _body;
        [SerializeField] private TMP_Text _counter;
        [Tooltip("Cả biển số (ẩn khi giếng đã hết)")]
        [SerializeField] private GameObject _badge;
        [Tooltip("Vị trí biển số so với gốc giếng (toạ độ bàn: z lớn = lên cao trên màn hình), để không che mô hình trong ống")]
        [SerializeField] private Vector3 _badgePosition = new Vector3(0f, 1.5f, 0.36f);
        [SerializeField, Range(0.3f, 1.5f)] private float _badgeSize = 0.72f;
        [Tooltip("Bụi phụt ra ở miệng giếng (để trống = không có)")]
        [SerializeField] private GameObject _spitPuff;
        [Tooltip("Miệng giếng so với gốc (theo hướng giếng quay: z = phía trước)")]
        [SerializeField] private Vector3 _mouth = new Vector3(0f, 0.2f, 0.5f);

        [Header("Nhịp khạc")]
        [SerializeField, Min(0.05f)] private float _time = 0.32f;
        [SerializeField, Range(0f, 0.6f)] private float _squash = 0.28f;

        [Header("Mô hình tí hon trong ống")]
        [SerializeField] private BoardObjectView _frogPreview;
        [SerializeField] private BoardObjectView _foodPreview;
        [Tooltip("Vật kế tiếp nằm trong hòm thì trong ống cũng chỉ thấy hòm")]
        [SerializeField] private GameObject _cratePreview;
        [SerializeField] private ColorPalette _palette;
        [Tooltip("Màu khối thức ăn (để trống = dùng chung màu ếch)")]
        [SerializeField] private ColorPalette _foodPalette;
        [Tooltip("TÂM mô hình trong ống, theo hướng giếng quay (z = phía miệng)")]
        [SerializeField] private Vector3 _previewPosition = new Vector3(0f, 0.75f, -0.07f);
        [SerializeField, Range(0.2f, 1f)] private float _frogScale = 0.7f;
        [SerializeField, Range(0.2f, 1f)] private float _foodScale = 0.64f;
        [Header("Ống quay ngang / quay lên (miệng không che mô hình)")]
        [Tooltip("Tâm mô hình: giữa thân ống, theo hướng giếng quay")]
        [SerializeField] private Vector3 _sidePreviewPosition = new Vector3(0f, 0.5f, 0.02f);
        [Tooltip("Biển số: trên nóc ống, theo hướng giếng quay")]
        [SerializeField] private Vector3 _sideBadgePosition = new Vector3(0f, 1.55f, -0.11f);

        [Header("Khối thức ăn dịch thêm so với ếch (toạ độ bàn: y / z âm = xuống thấp trên màn hình)")]
        [SerializeField] private Vector3 _foodShiftDown = new Vector3(0f, -0.23f, -0.025f);
        [Tooltip("Ống quay lên trên")]
        [SerializeField] private Vector3 _foodShiftUp = new Vector3(0f, -0.1f, -0.1f);

        [Tooltip("Ếch trong ống quay mặt về phía người chơi")]
        [SerializeField] private float _frogYaw = 180f;

        private readonly Queue<ObjectSpec> _queue = new Queue<ObjectSpec>();
        private Transform _preview;
        private float _previewScale = 1f;
        private float _previewAge;

        private int _remaining;

        /// <summary>Miệng quay xuống (về phía camera): vành miệng che nửa dưới ống nên mô hình và biển số phải đẩy lên cao.</summary>
        private bool FacingCamera => transform.forward.z < -0.5f;

        private bool _previewFrog;

        private Vector3 PreviewPoint
        {
            get
            {
                var point = transform.TransformPoint(FacingCamera ? _previewPosition : _sidePreviewPosition);
                if (_previewFrog) return point;
                if (FacingCamera) return point + _foodShiftDown;
                return transform.forward.z > 0.5f ? point + _foodShiftUp : point;
            }
        }
        private Vector3 BadgePoint => FacingCamera ? transform.position + _badgePosition : transform.TransformPoint(_sideBadgePosition);
        private float _since = -1f;
        private Vector3 _bodyScale = Vector3.one;
        private Vector3 _badgeScale = Vector3.one;
        private bool _saved;

        private void Save()
        {
            if (_saved) return;
            _saved = true;
            if (_body != null) _bodyScale = _body.localScale;
            if (_badge != null) _badgeScale = _badge.transform.localScale;
        }

        /// <summary>Số vật còn trong hàng đợi (đang hiện trên biển số).</summary>
        public int Remaining => _remaining;

        /// <summary>Tâm biển số (toạ độ thế giới) — để hướng dẫn chỉ vào.</summary>
        public Vector3 BadgeWorldPoint => _badge != null ? _badge.transform.position : BadgePoint;

        public void SetRemaining(int remaining)
        {
            Save();
            _remaining = Mathf.Max(0, remaining);
            if (_counter != null) _counter.text = _remaining.ToString();
            if (_badge != null) _badge.SetActive(_remaining > 0);
        }

        /// <summary>Hàng đợi của giếng (theo thứ tự nhả) để hiện mô hình vật kế tiếp trong ống.</summary>
        public void SetQueue(IEnumerable<ObjectSpec> queue)
        {
            _queue.Clear();
            foreach (var spec in queue) _queue.Enqueue(spec);
            ShowNext();
        }

        private void ShowNext()
        {
            if (_preview != null) Destroy(_preview.gameObject);
            _preview = null;
            if (_queue.Count == 0) return;
            var spec = _queue.Peek();
            var frog = spec.Kind == ObjectKind.Frog && !spec.Hidden;
            var prefab = spec.Kind == ObjectKind.Frog ? _frogPreview : _foodPreview;
            var source = spec.Hidden ? _cratePreview : prefab != null ? prefab.gameObject : null;
            if (source == null) return;

            // dựng trong object đang tắt để gỡ các phần chỉ dành cho vật trên bàn trước khi chúng kịp chạy
            var holder = new GameObject("Preview");
            holder.SetActive(false);
            holder.transform.SetParent(transform, false);
            var model = Instantiate(source, holder.transform);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            var view = spec.Hidden ? null : model.GetComponent<BoardObjectView>();
            if (view != null)
            {
                var palette = spec.Kind == ObjectKind.Food && _foodPalette != null ? _foodPalette : _palette;
            view.Init(-1, spec.Kind, spec.Color, palette != null ? palette.Get(spec.Color) : Color.white);
                view.SetGroundShadow(false);
                view.enabled = false;
            }
            // đứng yên trong ống: không thở / ngó nghiêng, nhưng vẫn ngả về camera như ếch ngoài bàn
            foreach (var m in model.GetComponentsInChildren<FrogMotion>(true)) m.Still = true;
            foreach (var a in model.GetComponentsInChildren<Animator>(true)) a.enabled = false;
            foreach (var c in model.GetComponentsInChildren<LilyPadSource>(true)) DestroyImmediate(c);
            foreach (var c in model.GetComponentsInChildren<WakeSource>(true)) DestroyImmediate(c);
            foreach (var c in model.GetComponentsInChildren<ParticleSystem>(true)) c.gameObject.SetActive(false);
            foreach (var c in model.GetComponentsInChildren<Canvas>(true)) c.gameObject.SetActive(false);
            foreach (var c in model.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            var shadow = model.transform.Find("HolderShadow");
            if (shadow != null) shadow.gameObject.SetActive(false);
            foreach (var r in model.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            _preview = holder.transform;
            _previewFrog = frog;
            _preview.position = PreviewPoint;
            // quay theo bàn chơi, không theo hướng giếng: ếch luôn nhìn về người chơi
            _preview.rotation = Quaternion.Euler(0f, frog ? _frogYaw : 0f, 0f);
            _previewScale = frog ? _frogScale : _foodScale;
            _previewAge = 0f;
            holder.SetActive(true);
            CenterOnHolder(model.transform, _preview);
            _preview.localScale = Vector3.zero;
        }

        /// <summary>Gốc ếch và gốc khối nằm khác chỗ: dời để TÂM hình trùng điểm đặt trong ống.</summary>
        private static void CenterOnHolder(Transform model, Transform holder)
        {
            var first = true;
            var bounds = new Bounds();
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r is ParticleSystemRenderer) continue;
                if (first) { bounds = r.bounds; first = false; }
                else bounds.Encapsulate(r.bounds);
            }
            if (!first) model.position += holder.position - bounds.center;
        }

        /// <summary>Vừa nhả một vật.</summary>
        public void Spit()
        {
            if (_queue.Count > 0) _queue.Dequeue();
            ShowNext();
            SetRemaining(_remaining - 1);
            _since = 0f;
            if (_spitPuff != null) Instantiate(_spitPuff, transform.TransformPoint(_mouth), Quaternion.identity, transform.parent);
        }

        private Camera _camera;

        private void LateUpdate()
        {
            if (_preview != null)
            {
                // vật mới trồi lên sau nhịp khạc rồi đứng yên trong ống
                _previewAge += Time.deltaTime;
                var grow = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_time * 0.6f, _time * 1.6f, _previewAge));
                _preview.localScale = Vector3.one * (_previewScale * grow);
                _preview.position = PreviewPoint;
            }
            // biển số luôn quay mặt về camera (giếng quay hướng nào cũng đọc được)
            if (_badge != null)
            {
                if (_camera == null) _camera = Camera.main;
                if (_camera != null) _badge.transform.rotation = _camera.transform.rotation;
                Save();
                _badge.transform.position = BadgePoint;
                if (_since < 0f) _badge.transform.localScale = _badgeScale * _badgeSize;
            }
            if (_since < 0f) return;
            _since += Time.deltaTime;
            var k = Mathf.Clamp01(_since / _time);
            // nén nhanh → bật giãn → tắt dần
            var wave = Mathf.Sin(k * Mathf.PI * 3f) * (1f - k);
            if (_body != null)
                _body.localScale = Vector3.Scale(_bodyScale, new Vector3(1f + _squash * 0.6f * wave, 1f - _squash * wave, 1f + _squash * 0.6f * wave));
            if (_badge != null) _badge.transform.localScale = _badgeScale * (_badgeSize * (1f + 0.45f * Mathf.Sin(k * Mathf.PI)));
            if (k >= 1f) _since = -1f;
        }
    }
}
