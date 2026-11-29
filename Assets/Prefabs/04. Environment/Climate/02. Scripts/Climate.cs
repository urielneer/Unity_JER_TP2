using UnityEngine;
using UnityEngine.UI;

// Capa de clima del escenario (va en el prefab Climate dentro del HUD). //
// Tiñe la imagen superpuesta segun el clima REAL que trajo el Master de la API //
// (WeatherService) y lo muestra en el HUD. Es solo visual: no afecta el juego. //
public class Climate : MonoBehaviour
{
    [SerializeField] private Graphic _overlay;      // Si queda vacio usa la Image del mismo objeto //
    [SerializeField] private float _pulseSpeed = 6f; // Para el relampago de la tormenta //

    private WeatherService.WeatherKind _kind = WeatherService.WeatherKind.Clear;
    private Color _baseColor = new Color(1f, 1f, 1f, 0f);
    private bool _hasWeather;

    private void Awake()
    {
        if (_overlay == null) _overlay = GetComponent<Graphic>();
        if (_overlay != null) _overlay.raycastTarget = false;
    }

    private void OnEnable()
    {
        WeatherService.OnWeatherChanged += Apply;
        Apply();
    }

    private void OnDisable()
    {
        WeatherService.OnWeatherChanged -= Apply;
    }

    private void Apply()
    {
        _hasWeather = WeatherService.TryGetCurrent(out _kind, out float temp, out bool isDay, out string city) && DuelConfig.WeatherEnabled;
        if (!_hasWeather)
        {
            _baseColor = new Color(1f, 1f, 1f, 0f);
            if (_overlay != null) _overlay.color = _baseColor;
            if (DuelHUD.Exists) DuelHUD.Instance.SetWeather("");
            return;
        }
        switch (_kind)
        {
            case WeatherService.WeatherKind.Clear:  _baseColor = new Color(1.00f, 0.85f, 0.55f, 0.10f); break;
            case WeatherService.WeatherKind.Cloudy: _baseColor = new Color(0.60f, 0.62f, 0.66f, 0.25f); break;
            case WeatherService.WeatherKind.Fog:    _baseColor = new Color(0.85f, 0.87f, 0.90f, 0.45f); break;
            case WeatherService.WeatherKind.Rain:   _baseColor = new Color(0.30f, 0.38f, 0.55f, 0.35f); break;
            case WeatherService.WeatherKind.Snow:   _baseColor = new Color(0.92f, 0.96f, 1.00f, 0.40f); break;
            case WeatherService.WeatherKind.Storm:  _baseColor = new Color(0.15f, 0.17f, 0.28f, 0.50f); break;
        }
        // De noche, todo un poco mas oscuro //
            if (!isDay) _baseColor = new Color(_baseColor.r * 0.4f, _baseColor.g * 0.4f, _baseColor.b * 0.6f, Mathf.Max(_baseColor.a, 0.35f));
        if (_overlay != null) _overlay.color = _baseColor;
        DuelHUD.Instance.SetWeather($"{city}: {WeatherService.Describe(_kind)} {temp:0}°C");
    }

    private void Update()
    {
        if (!_hasWeather || _overlay == null || _kind != WeatherService.WeatherKind.Storm) return;
        // Relampago cada tanto //
            float flash = Mathf.PerlinNoise(Time.time * _pulseSpeed, 0f) > 0.82f ? 0.35f : 0f;
            _overlay.color = Color.Lerp(_baseColor, new Color(1f, 1f, 1f, 0.6f), flash);
    }
}
