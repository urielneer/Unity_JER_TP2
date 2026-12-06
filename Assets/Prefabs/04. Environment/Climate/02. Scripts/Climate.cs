using System.Collections;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UI;

// Capa de clima del escenario (va en el prefab Climate dentro del HUD). //
// Tiñe la imagen superpuesta segun el clima REAL que trajo el Master de la API //
// (WeatherService) y lo muestra en el HUD. Es solo visual: no afecta el juego. //
// FONDO DIA / NOCHE: los dos fondos salen de la Asset Table de Localization "FondosClima"   //
// (claves FondoDia y FondoNoche, la crea Editor/CowboyBackgroundTableSetup.cs). Se pasa de   //
// uno a otro con un fundido. Si la tabla no existe, de noche se oscurece y aparecen estrellas //
public class Climate : MonoBehaviour
{
    [SerializeField] private Graphic _overlay;      // Si queda vacio usa la Image del mismo objeto //
    [SerializeField] private float _pulseSpeed = 6f; // Para el relampago de la tormenta //
    [Header(" Fondo por clima (opcional)")]
    [Tooltip("Image del fondo del escenario. Si queda vacio no se cambia el fondo")]
    [SerializeField] private Image _background;
    [Tooltip("Orden: Despejado, Nublado, Niebla, Lluvia, Nieve, Tormenta. Los que queden vacios usan el fondo original")]
    [SerializeField] private Sprite[] _backgroundsByWeather = new Sprite[6];
    [SerializeField] private Sprite _backgroundNight;
    [Header(" Dia / noche")]
    [Tooltip("Color que se le aplica al fondo de noche (si no hay sprite de noche)")]
    [SerializeField] private Color _nightTint = new Color(0.38f, 0.42f, 0.68f, 1f);
    [Tooltip("Velocidad de la transicion dia <-> noche")]
    [SerializeField] private float _dayNightSpeed = 1.2f;
    private Sprite _originalBackground;
    private Image _nightSky;          // capa de noche: el FondoNoche de la tabla (o un oscurecido) //
    private float _night;             // 0 = dia, 1 = noche (animado) //
    public const string BackgroundTable = "FondosClima";
    public const string KeyDay   = "FondoDia";
    public const string KeyNight = "FondoNoche";
    private bool _nightFromTable;     // true = la capa de noche es el fondo de la tabla (fundido) //
    private bool _tableRequested;
    private float _nightTarget;

    private WeatherService.WeatherKind _kind = WeatherService.WeatherKind.Clear;
    private Color _baseColor = new Color(1f, 1f, 1f, 0f);
    private bool _hasWeather;

    private void Awake()
    {
        if (_overlay == null) _overlay = GetComponent<Graphic>();
        if (_overlay != null) _overlay.raycastTarget = false;
        // Si no lo asignaron, buscar el "Background" del Perspective (mismo HUD) //
            if (_background == null)
                foreach (Image img in transform.root.GetComponentsInChildren<Image>(true))
                    if (img.name == "Background") { _background = img; break; }
        if (_background != null)
        {
            _originalBackground = _background.sprite;
            BuildNightSky();
        }
    }

    // Capa de cielo nocturno justo encima del fondo (debajo de los personajes) //
    private void BuildNightSky()
    {
        RectTransform Rt_Bg = _background.rectTransform;
        // Si el prefab Perspective ya trae el objeto "NightSky" (lo agrega el generador de prefabs), se usa ese //
            Transform Tf_Existing = Rt_Bg.parent != null ? Rt_Bg.parent.Find("NightSky") : null;
            if (Tf_Existing != null && Tf_Existing.GetComponent<Image>() != null)
            {
                _nightSky = Tf_Existing.GetComponent<Image>();
                if (_nightSky.sprite == null) _nightSky.sprite = NightSkyFactory.Create();
                _nightSky.raycastTarget = false;
                _nightSky.color = new Color(1f, 1f, 1f, 0f);
                return;
            }
        GameObject GObj_Sky = new GameObject("NightSky", typeof(RectTransform), typeof(Image));
        RectTransform Rt_Sky = (RectTransform)GObj_Sky.transform;
        Rt_Sky.SetParent(Rt_Bg.parent, false);
        Rt_Sky.SetSiblingIndex(Rt_Bg.GetSiblingIndex() + 1);
        Rt_Sky.anchorMin = Rt_Bg.anchorMin; Rt_Sky.anchorMax = Rt_Bg.anchorMax;
        Rt_Sky.pivot = Rt_Bg.pivot; Rt_Sky.sizeDelta = Rt_Bg.sizeDelta;
        Rt_Sky.anchoredPosition = Rt_Bg.anchoredPosition;
        Rt_Sky.localScale = Rt_Bg.localScale; Rt_Sky.localRotation = Rt_Bg.localRotation;
        _nightSky = GObj_Sky.GetComponent<Image>();
        _nightSky.preserveAspect = _background.preserveAspect;
        _nightSky.type = _background.type;
        _nightSky.sprite = NightSkyFactory.Create();
        _nightSky.raycastTarget = false;
        _nightSky.color = new Color(1f, 1f, 1f, 0f);
    }

    private void OnEnable()
    {
        WeatherService.OnWeatherChanged += Apply;
        WeatherService.OnCityChanged += Apply;
        Apply();
        if (!_tableRequested && _background != null) { _tableRequested = true; StartCoroutine(LoadBackgroundsFromTable()); }
    }

    // Trae FondoDia y FondoNoche de la Asset Table (si existe) //
    private IEnumerator LoadBackgroundsFromTable()
    {
        yield return LocalizationSettings.InitializationOperation;
        var Op_Table = LocalizationSettings.AssetDatabase.GetTableAsync(BackgroundTable);
        yield return Op_Table;
        if (Op_Table.Status != AsyncOperationStatus.Succeeded || Op_Table.Result == null)
        {
            Debug.LogWarning("[Fondos] No esta la Asset Table '" + BackgroundTable + "': de noche se tiñe el fondo por codigo");
            yield break;
        }
        var Op_Day = LocalizationSettings.AssetDatabase.GetLocalizedAssetAsync<Sprite>(BackgroundTable, KeyDay);
        yield return Op_Day;
        var Op_Night = LocalizationSettings.AssetDatabase.GetLocalizedAssetAsync<Sprite>(BackgroundTable, KeyNight);
        yield return Op_Night;
        if (Op_Day.Status == AsyncOperationStatus.Succeeded && Op_Day.Result != null && _background != null)
        {
            _originalBackground = Op_Day.Result;
            _background.sprite = Op_Day.Result;
        }
        if (Op_Night.Status == AsyncOperationStatus.Succeeded && Op_Night.Result != null && _nightSky != null)
        {
            _nightSky.sprite = Op_Night.Result;
            _nightFromTable = true;
        }
        Debug.Log($"[Fondos] Usando la Asset Table '{BackgroundTable}' (dia={Op_Day.Result != null}, noche={Op_Night.Result != null})");
        Apply();
    }

    private void OnDisable()
    {
        WeatherService.OnWeatherChanged -= Apply;
        WeatherService.OnCityChanged -= Apply;
    }

    private void Apply()
    {
        _hasWeather = WeatherService.TryGetCurrent(out _kind, out float temp, out bool isDay, out string city) && DuelConfig.WeatherEnabled;
        if (!_hasWeather)
        {
            _baseColor = new Color(1f, 1f, 1f, 0f);
            if (_overlay != null) _overlay.color = _baseColor;
            if (DuelHUD.Exists)
            {
                DuelHUD.Instance.SetWeather(DuelConfig.WeatherEnabled ? WeatherService.DescribeCurrent() + "   " + WeatherService.ChangeCityHint : "");
                DuelHUD.Instance.Weather.SetKind(WeatherService.WeatherKind.Clear, false);
            }
            if (_background != null && _originalBackground != null) _background.sprite = _originalBackground;
            _nightTarget = 0f;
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
        _nightTarget = isDay ? 0f : 1f;
        DuelHUD.Instance.SetWeather(WeatherService.DescribeCurrent() + "   " + WeatherService.ChangeCityHint);
        // Lluvia / nieve animada //
            DuelHUD.Instance.Weather.SetKind(_kind, true);
        // Fondo segun clima (si asignaron sprites) //
            if (_background != null)
            {
                Sprite s = null;
                if (_nightFromTable) s = null; // dia = FondoDia; la noche la pone la capa de arriba //
                else if (!isDay && _backgroundNight != null) s = _backgroundNight;
                else if (_backgroundsByWeather != null && (int)_kind < _backgroundsByWeather.Length) s = _backgroundsByWeather[(int)_kind];
                _background.sprite = s != null ? s : _originalBackground;
            }
    }

    private void Update()
    {
        // Transicion suave dia <-> noche del fondo //
            _night = Mathf.MoveTowards(_night, _nightTarget, Time.unscaledDeltaTime * _dayNightSpeed);
            if (_background != null)
            {
                // Con la tabla, la noche es otro sprite encima (fundido): el fondo de dia no se tiñe //
                    bool Bool_NightArt = _nightFromTable || (_backgroundNight != null && _background.sprite == _backgroundNight);
                    _background.color = Bool_NightArt ? Color.white : Color.Lerp(Color.white, _nightTint, _night);
            }
            if (_nightSky != null) _nightSky.color = new Color(1f, 1f, 1f, _night);
        if (!_hasWeather || _overlay == null || _kind != WeatherService.WeatherKind.Storm) return;
        // Relampago cada tanto //
            float flash = Mathf.PerlinNoise(Time.time * _pulseSpeed, 0f) > 0.82f ? 0.35f : 0f;
            _overlay.color = Color.Lerp(_baseColor, new Color(1f, 1f, 1f, 0.6f), flash);
    }
}

// Respaldo si no hay tabla: degradado oscuro y estrellas encima del fondo (sin luna) //
public static class NightSkyFactory
{
    private static Sprite _cached;
    public static Sprite Create()
    {
        if (_cached != null) return _cached;
        const int W = 320, H = 180;
        Texture2D Tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        Color[] Px = new Color[W * H];
        // Degradado: arriba azul noche bien oscuro, abajo casi transparente //
            for (int y = 0; y < H; y++)
            {
                float t = y / (float)(H - 1);
                Color c = new Color(0.03f, 0.05f, 0.16f, Mathf.Lerp(0.10f, 0.60f, t));
                for (int x = 0; x < W; x++) Px[y * W + x] = c;
            }
        // Estrellas (semilla fija: siempre el mismo cielo). Sin luna //
            System.Random Rnd = new System.Random(7);
            for (int i = 0; i < 140; i++)
            {
                int x = Rnd.Next(W), y = Rnd.Next(H / 3, H);
                float a = 0.5f + (float)Rnd.NextDouble() * 0.5f;
                Px[y * W + x] = new Color(1f, 1f, 0.95f, a);
                if (Rnd.Next(5) == 0 && x + 1 < W) Px[y * W + x + 1] = new Color(1f, 1f, 0.95f, a * 0.6f);
            }
        Tex.SetPixels(Px);
        Tex.Apply();
        _cached = Sprite.Create(Tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f);
        return _cached;
    }
}
