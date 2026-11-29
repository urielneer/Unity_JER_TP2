using System.Collections;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// ============================================================================================ //
//  Bandera del idioma actual                                                                   //
// ============================================================================================ //
//  - Muestra una bandera en la esquina del menu que cambia segun el idioma de Localization.    //
//  - Al hacerle click se cambia el idioma (ES <-> EN) y la bandera se actualiza sola.          //
//  - Si no le asignan sprites, dibuja banderas simples por codigo (Argentina / Reino Unido).    //
//    Para usar arte propio: asignen _flagSpanish y _flagEnglish (o usen LocalizedFlagImage).   //
// ============================================================================================ //
public class LocaleFlagWidget : MonoBehaviour
{
    [SerializeField] private Sprite _flagSpanish;
    [SerializeField] private Sprite _flagEnglish;

    private Image _image;
    private GameObject _root;

    private IEnumerator Start()
    {
        if (_flagSpanish == null) _flagSpanish = FlagFactory.Argentina();
        if (_flagEnglish == null) _flagEnglish = FlagFactory.UnitedKingdom();
        Build();
        yield return LocalizationSettings.InitializationOperation;
        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        OnLocaleChanged(LocalizationSettings.SelectedLocale);
    }

    private void OnDestroy()
    {
        LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
    }

    private void Update()
    {
        // Visible solo en los menus (en partida el HUD ocupa las esquinas) //
            bool show = SceneManager.GetActiveScene().buildIndex == 0;
            if (_root != null && _root.activeSelf != show) _root.SetActive(show);
    }

    private void OnLocaleChanged(Locale locale)
    {
        if (_image == null || locale == null) return;
        _image.sprite = locale.Identifier.Code.StartsWith("en") ? _flagEnglish : _flagSpanish;
    }

    private void ToggleLanguage()
    {
        var locales = LocalizationSettings.AvailableLocales.Locales;
        if (locales == null || locales.Count < 2) return;
        int current = locales.IndexOf(LocalizationSettings.SelectedLocale);
        LocalizationSettings.SelectedLocale = locales[(current + 1) % locales.Count];
    }

    private void Build()
    {
        _root = new GameObject("LocaleFlag", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        DontDestroyOnLoad(_root);
        Canvas canvas = _root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 29500;
        CanvasScaler scaler = _root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject flag = new GameObject("Flag", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
        flag.transform.SetParent(_root.transform, false);
        RectTransform r = (RectTransform)flag.transform;
        r.anchorMin = r.anchorMax = new Vector2(1f, 1f);
        r.pivot = new Vector2(1f, 1f);
        r.anchoredPosition = new Vector2(-24f, -24f);
        r.sizeDelta = new Vector2(96f, 60f);
        _image = flag.GetComponent<Image>();
        _image.preserveAspect = false;
        flag.GetComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.8f);
        flag.GetComponent<Button>().onClick.AddListener(ToggleLanguage);
    }
}

// Banderas dibujadas por codigo (respaldo si no hay arte) //
public static class FlagFactory
{
    private const int W = 96, H = 60;

    public static Sprite Argentina()
    {
        Texture2D t = New();
        Color celeste = new Color(0.45f, 0.67f, 0.87f), blanco = Color.white, sol = new Color(0.98f, 0.75f, 0.15f);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                Color c = (y < H / 3 || y >= 2 * H / 3) ? celeste : blanco;
                float dx = x - W / 2f, dy = y - H / 2f;
                if (dx * dx + dy * dy < 36f) c = sol;
                t.SetPixel(x, y, c);
            }
        return Finish(t);
    }

    public static Sprite UnitedKingdom()
    {
        Texture2D t = New();
        Color azul = new Color(0.0f, 0.14f, 0.49f), rojo = new Color(0.78f, 0.06f, 0.18f), blanco = Color.white;
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float u = x / (float)W, v = y / (float)H;
                Color c = azul;
                // Diagonales (aspas) //
                    float d1 = Mathf.Abs(v - u), d2 = Mathf.Abs(v - (1f - u));
                    if (d1 < 0.09f || d2 < 0.09f) c = blanco;
                    if (d1 < 0.035f || d2 < 0.035f) c = rojo;
                // Cruz //
                    if (Mathf.Abs(u - 0.5f) < 0.11f || Mathf.Abs(v - 0.5f) < 0.17f) c = blanco;
                    if (Mathf.Abs(u - 0.5f) < 0.065f || Mathf.Abs(v - 0.5f) < 0.10f) c = rojo;
                t.SetPixel(x, y, c);
            }
        return Finish(t);
    }

    private static Texture2D New()
    {
        return new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
    }

    private static Sprite Finish(Texture2D t)
    {
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f);
    }
}
