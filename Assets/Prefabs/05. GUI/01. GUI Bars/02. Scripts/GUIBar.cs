using System.Collections;
using Photon.Pun;
using UnityEngine;
using UnityEngine.UI;

// Barra del HUD (prefab "Bar GUI" y sus variantes Health / Windhorn). //
// Lee el valor que VALIDO EL MASTER desde las Room Properties y: //
//  - llena la imagen "GUI Bar Filler" proporcionalmente (Image tipo Filled), //
//  - dispara las animaciones que ya existian (IsDamaged / IsHealing / IsDead en vida, //
//    WasWindhornUsed / IsEnemyHiding en bocina). //
// Que barra es se detecta solo: por los parametros del Animator o por el nombre del objeto. //
public class GUIBar : MonoBehaviour
{
    public enum BarKind { Auto, Health, Windhorn }

    [SerializeField] private BarKind _kind = BarKind.Auto;
    [SerializeField] private Image _filler;           // si queda vacio busca "GUI Bar Filler" //
    [SerializeField] private float _smoothSpeed = 6f;

    private Animator _animator;
    private int _lastValue = int.MinValue;
    private float _shownFill = 1f;
    private Coroutine _pulse;

    private void Awake()
    {
        _animator = GetComponent<Animator>();
        if (_filler == null)
        {
            Transform t = transform.Find("GUI Bar Filler");
            if (t != null) _filler = t.GetComponent<Image>();
        }
        if (_filler != null)
        {
            _filler.type = Image.Type.Filled;
            _filler.fillMethod = Image.FillMethod.Horizontal;
            _filler.fillOrigin = (int)Image.OriginHorizontal.Left;
        }
        if (_kind == BarKind.Auto) _kind = DetectKind();
    }

    private BarKind DetectKind()
    {
        if (_animator != null && _animator.runtimeAnimatorController != null)
            foreach (AnimatorControllerParameter p in _animator.parameters)
            {
                if (p.name == "IsDamaged") return BarKind.Health;
                if (p.name == "WasWindhornUsed") return BarKind.Windhorn;
            }
        return name.Contains("Windhorn") ? BarKind.Windhorn : BarKind.Health;
    }

    private void Update()
    {
        if (!PhotonNetwork.InRoom) return;
        int me = DuelState.LocalActor;
        int value, max;
        if (_kind == BarKind.Windhorn)
        {
            max = Mathf.Max(1, DuelConfig.HornCharges);
            value = DuelState.Get(DuelState.Horn(me), max);
            // Animacion de "enemigo escondido" que ya tenia el controller //
                if (_animator != null && HasParam("IsEnemyHiding") && MasterManager.Instance != null
                    && MasterManager.Instance.CharacterManager.EnemyPlayer is EnemyCharacter enemy)
                    _animator.SetBool("IsEnemyHiding", enemy.LocationIndex == LocationHistory.HiddenIndex);
        }
        else
        {
            max = Mathf.Max(1, DuelConfig.MaxHealth);
            value = DuelState.Get(DuelState.Hp(me), max);
        }

        if (value != _lastValue)
        {
            if (_lastValue != int.MinValue) OnValueChanged(_lastValue, value);
            _lastValue = value;
        }
        float target = Mathf.Clamp01(value / (float)max);
        _shownFill = Mathf.MoveTowards(_shownFill, target, _smoothSpeed * Time.deltaTime);
    }

    // Despues del Animator: si alguna animacion toca el filler, el valor real gana //
    private void LateUpdate()
    {
        if (_filler != null && PhotonNetwork.InRoom) _filler.fillAmount = _shownFill;
    }

    private void OnValueChanged(int before, int now)
    {
        if (_animator == null) return;
        if (_kind == BarKind.Health)
        {
            if (now <= 0 && HasParam("IsDead")) _animator.SetBool("IsDead", true);
            else if (now < before) Pulse("IsDamaged");
            else if (now > before) { if (HasParam("IsDead")) _animator.SetBool("IsDead", false); Pulse("IsHealing"); }
        }
        else if (now < before) Pulse("WasWindhornUsed");
    }

    private void Pulse(string param)
    {
        if (!HasParam(param)) return;
        if (_pulse != null) StopCoroutine(_pulse);
        _pulse = StartCoroutine(PulseRoutine(param));
    }

    private IEnumerator PulseRoutine(string param)
    {
        _animator.SetBool(param, true);
        yield return new WaitForSeconds(0.4f);
        _animator.SetBool(param, false);
        _pulse = null;
    }

    private bool HasParam(string param)
    {
        if (_animator == null || _animator.runtimeAnimatorController == null) return false;
        foreach (AnimatorControllerParameter p in _animator.parameters) if (p.name == param) return true;
        return false;
    }

    #region    Animation (eventos que ya existian en los clips)
        public void AnimOver() { }
        public void WindhornEmptyOver() { }
    #endregion Animation
}
