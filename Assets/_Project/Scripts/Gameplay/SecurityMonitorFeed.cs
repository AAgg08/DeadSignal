using System.Collections;
using UnityEngine;
using DeadSignal.AI;

namespace DeadSignal.Gameplay
{
    /// <summary>
    /// Diegetic throttled CCTV RenderTexture feed (8-10 Hz, NO AudioListener, NO MSAA/shadows)
    /// driving DeadSignal/CRTMonitorScanline static spike when Subject-04 crosses the frustum.
    /// </summary>
    public class SecurityMonitorFeed : MonoBehaviour
    {
        [SerializeField, Tooltip("Disabled-by-default security Camera rendered manually via coroutine.")]
        private Camera cctvCamera;

        [SerializeField, Tooltip("Screen quad Renderer displaying the CRT shader.")]
        private Renderer screenRenderer;

        [SerializeField, Tooltip("Feed width (pixels).")]
        private int feedWidth = 320;

        [SerializeField, Tooltip("Feed height (pixels).")]
        private int feedHeight = 180;

        [SerializeField, Tooltip("Manual renders per second (throttled for < 1 ms impact).")]
        private float refreshHz = 9.0f;

        [SerializeField, Tooltip("Base resting static level.")]
        private float baseStatic = 0.12f;

        [SerializeField, Tooltip("Static spike level when Subject-04 crosses this camera's frustum.")]
        private float stalkerStaticSpike = 0.72f;

        [SerializeField, Tooltip("Phosphor tint color.")]
        private Color phosphorTint = new Color(0.52f, 1.0f, 0.72f, 1f);

        private RenderTexture _rt;
        private Material _screenMat;
        private StalkerAI _stalker;
        private Coroutine _loop;
        private static readonly int StaticProp = Shader.PropertyToID("_StaticAmount");
        private static readonly int TintProp = Shader.PropertyToID("_Tint");
        private int _renderCount;
        private bool _stalkerInView;
        private float _nextResolveTime;

        public RenderTexture FeedTexture => _rt;
        public int RenderCount => _renderCount;
        public bool StalkerInView => _stalkerInView;
        public float CurrentStatic { get; private set; }

        private void Awake()
        {
            if (cctvCamera != null)
            {
                // Guarantee zero duplicate AudioListeners!
                AudioListener al = cctvCamera.GetComponent<AudioListener>();
                if (al != null) Destroy(al);
                cctvCamera.enabled = false;
                cctvCamera.allowMSAA = false;
                cctvCamera.allowHDR = false;

                _rt = new RenderTexture(feedWidth, feedHeight, 16, RenderTextureFormat.ARGB32)
                {
                    name = $"RT_CCTV_{name}",
                    filterMode = FilterMode.Bilinear,
                    antiAliasing = 1
                };
                _rt.Create();
                cctvCamera.targetTexture = _rt;
            }

            if (screenRenderer != null)
            {
                _screenMat = screenRenderer.material;
                if (_screenMat != null && _rt != null)
                {
                    _screenMat.SetTexture("_MainTex", _rt);
                    _screenMat.SetColor(TintProp, phosphorTint);
                    _screenMat.SetFloat(StaticProp, baseStatic);
                }
            }
            CurrentStatic = baseStatic;
        }

        private void OnEnable()
        {
            if (_loop == null) _loop = StartCoroutine(FeedLoop());
        }

        private void OnDisable()
        {
            if (_loop != null)
            {
                StopCoroutine(_loop);
                _loop = null;
            }
        }

        private void OnDestroy()
        {
            if (cctvCamera != null) cctvCamera.targetTexture = null;
            if (_rt != null) { _rt.Release(); Destroy(_rt); _rt = null; }
            if (_screenMat != null) { Destroy(_screenMat); _screenMat = null; }
        }

        public void RenderOnceNow()
        {
            if (cctvCamera == null || _rt == null) return;
            cctvCamera.Render();
            _renderCount++;
            UpdateStatic();
        }

        private IEnumerator FeedLoop()
        {
            yield return new WaitForSeconds(Random.Range(0f, 0.2f));
            var wait = new WaitForSecondsRealtime(1f / Mathf.Max(2f, refreshHz));
            while (true)
            {
                RenderOnceNow();
                yield return wait;
            }
        }

        private void UpdateStatic()
        {
            if (_stalker == null && Time.unscaledTime >= _nextResolveTime)
            {
                _stalker = FindFirstObjectByType<StalkerAI>();
                _nextResolveTime = Time.unscaledTime + 1.5f;
            }
            _stalkerInView = false;
            if (_stalker != null && cctvCamera != null)
            {
                Vector3 toS = _stalker.transform.position + Vector3.up * 1.2f - cctvCamera.transform.position;
                float dist = toS.magnitude;
                if (dist < 14f && dist > 0.2f)
                {
                    float dot = Vector3.Dot(cctvCamera.transform.forward, toS / dist);
                    _stalkerInView = dot > 0.58f;
                }
            }
            float target = _stalkerInView ? stalkerStaticSpike : baseStatic;
            CurrentStatic = Mathf.Lerp(CurrentStatic, target, 0.45f);
            if (_screenMat != null) _screenMat.SetFloat(StaticProp, CurrentStatic);
        }
    }
}
