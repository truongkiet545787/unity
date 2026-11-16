using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Shield : MonoBehaviour
{
    Renderer _renderer;
    [SerializeField] AnimationCurve _DisplacementCurve;
    [SerializeField] float _DisplacementMagnitude;
    [SerializeField] float _LerpSpeed;
    [SerializeField] float _DisolveSpeed;
    [Tooltip("Ngưỡng _Disolve khi vòm hiển thị đầy đủ theo BubbleShield_Mat. Shader này dùng ngưỡng thấp hơn để hiện nhiều bề mặt hơn.")]
    [SerializeField, Range(0f, 1f)] float _VisibleDisolveValue = 0.433f;
    [Tooltip("Ngưỡng _Disolve khi vòm bị ẩn hoàn toàn.")]
    [SerializeField, Range(0f, 1f)] float _HiddenDisolveValue = 1f;
    [Tooltip("Chỉ bật cho SampleScene của asset. PoseKart điều khiển Shield qua API runtime.")]
    [SerializeField] bool _enableDemoInput;
    bool _shieldOn;
    Coroutine _disolveCoroutine;
    // Start is called before the first frame update
    void Start()
    {
        _renderer = GetComponent<Renderer>();
    }

    // Update is called once per frame
    void Update()
    {
        // The original asset listens to mouse/F for its demo scene. Do not let
        // that input path run inside PoseKart, especially with the Input System.
        if (!_enableDemoInput)
        {
            return;
        }

        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit))
            {
                HitShield(hit.point);
            }
        }
        if (Input.GetKeyDown(KeyCode.F))
        {
            OpenCloseShield();
        }
    }

    public void HitShield(Vector3 hitPos)
    {
        EnsureRenderer();
        if (_renderer == null)
        {
            return;
        }

        _renderer.material.SetVector("_HitPos", hitPos);
        StopAllCoroutines();
        StartCoroutine(Coroutine_HitDisplacement());
    }

    public void OpenCloseShield()
    {
        SetShieldVisible(!_shieldOn, true);
    }

    /// <summary>
    /// Runtime-safe API used by PoseKart's authoritative shield visual flow.
    /// This keeps the sample asset's dissolve animation without relying on its
    /// mouse/F demo controls.
    /// </summary>
    public void SetShieldVisible(bool visible, bool animate)
    {
        SetShieldVisible(visible, animate, 1f / Mathf.Max(0.01f, _DisolveSpeed));
    }

    /// <summary>
    /// PoseKart entry point: use the same shader dissolve as the sample scene,
    /// but let the vehicle visual controller synchronize its duration with the
    /// shield activation/retraction animation.
    /// </summary>
    public void SetShieldVisible(bool visible, bool animate, float duration)
    {
        EnsureRenderer();
        if (_renderer == null)
        {
            return;
        }

        bool wasShieldOn = _shieldOn;
        _shieldOn = visible;
        if (_disolveCoroutine != null)
        {
            StopCoroutine(_disolveCoroutine);
        }

        // BubbleShieldShader uses _Disolve as a clipping edge: a higher value
        // hides more of the sphere. The authored BubbleShield_Mat value
        // (0.433) is the full readable dome; 1 is the hidden state.
        float target = visible
            ? Mathf.Clamp01(_VisibleDisolveValue)
            : Mathf.Clamp01(_HiddenDisolveValue);
        if (!animate || !HasDissolveProperty())
        {
            SetDissolveValue(target);
            _disolveCoroutine = null;
            return;
        }

        // Start activation at the hidden threshold, then lower the clipping
        // edge so the dome reveals progressively from the bottom upward.
        float start = visible && !wasShieldOn
            ? Mathf.Clamp01(_HiddenDisolveValue)
            : GetDissolveValue();
        SetDissolveValue(start);
        _disolveCoroutine = StartCoroutine(Coroutine_DisolveShield(start, target, duration));
    }

    public bool IsShieldVisible => _shieldOn;

    private void EnsureRenderer()
    {
        if (_renderer == null)
        {
            _renderer = GetComponent<Renderer>();
        }
    }

    private bool HasDissolveProperty()
    {
        return _renderer != null && _renderer.material != null &&
            (_renderer.material.HasProperty("_Disolve") ||
             _renderer.material.HasProperty("_Dissolve"));
    }

    private float GetDissolveValue()
    {
        if (_renderer == null || _renderer.material == null)
            return 0f;

        if (_renderer.material.HasProperty("_Disolve"))
            return _renderer.material.GetFloat("_Disolve");
        if (_renderer.material.HasProperty("_Dissolve"))
            return _renderer.material.GetFloat("_Dissolve");
        return 0f;
    }

    private void SetDissolveValue(float value)
    {
        if (_renderer == null || _renderer.material == null)
            return;

        if (_renderer.material.HasProperty("_Disolve"))
            _renderer.material.SetFloat("_Disolve", value);
        if (_renderer.material.HasProperty("_Dissolve"))
            _renderer.material.SetFloat("_Dissolve", value);
    }

    IEnumerator Coroutine_HitDisplacement()
    {
        EnsureRenderer();
        if (_renderer == null || !_renderer.material.HasProperty("_DisplacementStrength"))
        {
            yield break;
        }

        float lerp = 0;
        while (lerp < 1)
        {
            _renderer.material.SetFloat("_DisplacementStrength", _DisplacementCurve.Evaluate(lerp) * _DisplacementMagnitude);
            lerp += Time.deltaTime*_LerpSpeed;
            yield return null;
        }
    }

    IEnumerator Coroutine_DisolveShield(float start, float target, float duration)
    {
        EnsureRenderer();
        if (_renderer == null || !HasDissolveProperty())
        {
            yield break;
        }

        float lerp = 0;
        while (lerp < 1)
        {
            SetDissolveValue(Mathf.Lerp(start, target, lerp));
            lerp += Time.deltaTime / Mathf.Max(0.01f, duration);
            yield return null;
        }

        SetDissolveValue(target);
    }
}
