using Members.PSW._01.Code.CombatSystem;
using UnityEngine;
using UnityEngine.Rendering;

namespace Members.KJS._01.Scripts.Modules
{
    [DisallowMultipleComponent]
    public sealed class CombatFeedback : MonoBehaviour
    {
        private const float ComboWindow = 1.35f;
        private int _combo;
        private float _lastHit, _resumeAt, _savedScale, _strength;
        private Vector2 _direction;
        private Camera _shaken;
        private Vector3 _offset;
        private GUIStyle _label;
        private HealthModule _health;

        private void OnEnable()
        {
            _health = GetComponent<HealthModule>();
            if (_health) _health.OnDamage += ResetCombo;
            RenderPipelineManager.beginCameraRendering += BeforeCamera;
            RenderPipelineManager.endCameraRendering += AfterCamera;
        }

        private void ResetCombo() => _combo = 0;

        public void Hit(Vector2 point, Vector2 direction, float power, bool killed)
        {
            if (Time.time - _lastHit > ComboWindow) ResetCombo();
            _combo++;
            float strength = power + (killed ? .35f : 0);
            if (_lastHit != Time.time || strength > _strength) _strength = strength;
            _lastHit = Time.time;
            _direction = direction;
            if (power > 1f) CombatParticles.Instance.Ripple(point, 1.25f * power);

            // Multiple victims in one swing share a single real-time pause.
            if (Time.timeScale > 0 && _savedScale == 0)
            {
                _savedScale = Time.timeScale;
                Time.timeScale = 0;
            }
            if (_savedScale > 0)
                _resumeAt = Mathf.Max(_resumeAt, Time.unscaledTime + .035f + .015f * (_strength - 1));
        }

        private void Update()
        {
            if (_savedScale > 0 && Time.unscaledTime >= _resumeAt) Resume();
        }

        private void Resume()
        {
            if (_savedScale > 0 && Time.timeScale == 0) Time.timeScale = _savedScale;
            _savedScale = 0;
        }

        // Apply the offset only while the main camera is rendering.
        private void BeforeCamera(ScriptableRenderContext context, Camera cam)
        {
            float t = (Time.time - _lastHit) / .085f;
            if (_strength <= 0 || t >= 1 || _shaken || cam != Camera.main) return;
            _shaken = cam;
            _offset = (Vector3)_direction * (.067f * _strength * (1-t) * Mathf.Cos(t*11));
            cam.transform.position += _offset;
        }

        private void AfterCamera(ScriptableRenderContext context, Camera cam)
        {
            if (cam == _shaken) RestoreCamera();
        }

        private void RestoreCamera()
        {
            if (_shaken) _shaken.transform.position -= _offset;
            _shaken = null;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= BeforeCamera;
            RenderPipelineManager.endCameraRendering -= AfterCamera;
            if (_health) _health.OnDamage -= ResetCombo;
            RestoreCamera();
            Resume();
            ResetCombo();
        }

        private void OnGUI()
        {
            float remaining = 1 - (Time.time - _lastHit) / ComboWindow;
            if (_combo < 2 || remaining <= 0 || Event.current.type != EventType.Repaint) return;
            _label ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
            float s = Mathf.Clamp(Screen.height / 900f, .55f, 2.5f);
            float x = Screen.width - 202*s, y = Screen.height * .16f;
            Color previous = GUI.color;
            Color mint = _combo >= 5 ? new Color(1,.83f,.35f) : new Color(.41f,1,.88f);
            GUI.color = new Color(.055f,.05f,.14f,.85f);
            GUI.DrawTexture(new Rect(x,y,162*s,58*s), Texture2D.whiteTexture);
            GUI.color = mint;
            _label.fontSize = Mathf.RoundToInt(s * (30 + 8*Mathf.Pow(remaining,22)));
            GUI.Label(new Rect(x,y,70*s,54*s), _combo.ToString(), _label);
            _label.fontSize = Mathf.RoundToInt(18*s);
            GUI.color = Color.white;
            GUI.Label(new Rect(x+65*s,y,87*s,54*s), "COMBO", _label);
            GUI.color = mint;
            GUI.DrawTexture(new Rect(x,y+54*s,162*s*remaining,4*s), Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
