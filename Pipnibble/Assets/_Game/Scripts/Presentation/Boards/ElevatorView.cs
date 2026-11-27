using System.Collections;
using UnityEngine;
using WTF.Presentation.Util;

namespace WTF.Presentation.Boards
{
    /// <summary>
    /// Sàn thang máy (model gốc): hai cánh cửa gập xuống thành hố (góc ±100° như clip ElevatorDoubleOpen gốc),
    /// đưa lượt mới lên xong thì khép lại rồi cả sàn thu nhỏ biến mất.
    /// </summary>
    public sealed class ElevatorView : MonoBehaviour
    {
        [Tooltip("Cả sàn (khung, cửa, hố) — thu nhỏ biến mất khi xong việc")]
        [SerializeField] private Transform _platform;
        [SerializeField] private Transform _doorA;
        [SerializeField] private Transform _doorB;
        [SerializeField] private float _openAngle = 100f;
        [SerializeField, Min(0.01f)] private float _openTime = 0.15f;
        [Tooltip("Giữ cửa mở thêm sau khi lượt mới đã lên")]
        [SerializeField, Min(0f)] private float _holdTime = 0.05f;
        [SerializeField, Min(0.01f)] private float _closeTime = 0.14f;
        [SerializeField, Min(0.01f)] private float _vanishTime = 0.18f;

        /// <summary>Ô nền dưới sàn thang: giấu khi còn thang (để thấy hố), hiện lại khi thang biến mất.</summary>
        public readonly System.Collections.Generic.List<GameObject> CoveredTiles = new System.Collections.Generic.List<GameObject>();

        private void Doors(float k)
        {
            if (_doorA != null) _doorA.localRotation = Quaternion.Euler(0f, 0f, _openAngle * k);
            if (_doorB != null) _doorB.localRotation = Quaternion.Euler(0f, 0f, -_openAngle * k);
        }

        public IEnumerator Open() => Tween.Run(_openTime, k => { if (this) Doors(k); }, Tween.EaseOutQuad);

        public IEnumerator Close()
        {
            yield return new WaitForSeconds(_holdTime);
            yield return Tween.Run(_closeTime, k => { if (this) Doors(1f - k); });
            if (_platform != null)
                yield return Tween.Run(_vanishTime, k => { if (_platform) _platform.localScale = new Vector3(1f - k, 1f, 1f - k); });
            foreach (var tile in CoveredTiles) if (tile != null) tile.SetActive(true);
            if (this) gameObject.SetActive(false);
        }
    }
}
