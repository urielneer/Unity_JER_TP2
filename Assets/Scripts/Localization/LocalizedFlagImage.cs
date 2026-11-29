using System.Collections;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

// Version "componente": se pone sobre cualquier Image del proyecto con los dos sprites. //
public class LocalizedFlagImage : MonoBehaviour
{
    [SerializeField] private Image _target;
    [SerializeField] private Sprite _flagSpanish;
    [SerializeField] private Sprite _flagEnglish;

    private IEnumerator Start()
    {
        if (_target == null) _target = GetComponent<Image>();
        yield return LocalizationSettings.InitializationOperation;
        LocalizationSettings.SelectedLocaleChanged += Apply;
        Apply(LocalizationSettings.SelectedLocale);
    }
    private void OnDestroy() { LocalizationSettings.SelectedLocaleChanged -= Apply; }
    private void Apply(Locale locale)
    {
        if (_target == null || locale == null) return;
        Sprite s = locale.Identifier.Code.StartsWith("en") ? _flagEnglish : _flagSpanish;
        if (s != null) _target.sprite = s;
    }
}

