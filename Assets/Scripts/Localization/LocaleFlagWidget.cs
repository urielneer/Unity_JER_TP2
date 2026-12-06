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
//  - La imagen sale de la ASSET TABLE de Localization "BanderasIdioma", clave "Bandera"        //
//    (es -> Argentina, en -> Reino Unido), igual que los textos salen de la String Table.      //
//    La tabla la crea Editor/CowboyFlagTableSetup.cs.                                          //
//  - Respaldo: si la tabla no existe o falla, dibuja las banderas por codigo.                  //
// ============================================================================================ //
public class LocaleFlagWidget : MonoBehaviour
{
    [SerializeField] private Sprite _flagSpanish;
    [SerializeField] private Sprite _flagEnglish;

    private Image _image;
    private GameObject _root;

    // Sprite localizado: Unity lo vuelve a cargar solo cada vez que cambia el idioma //
    public const string FlagTable = "BanderasIdioma";
    public const string FlagKey   = "Bandera";
    private readonly LocalizedSprite _localizedFlag = new LocalizedSprite { TableReference = FlagTable, TableEntryReference = FlagKey };
    private bool _usingTable;

    private IEnumerator Start()
    {
        if (_flagSpanish == null) _flagSpanish = FlagFactory.Argentina();
        if (_flagEnglish == null) _flagEnglish = FlagFactory.UnitedKingdom();
        EnsureUI();
        yield return LocalizationSettings.InitializationOperation;
        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        OnLocaleChanged(LocalizationSettings.SelectedLocale);

        // Si existe la Asset Table, la bandera pasa a salir de ahi //
        var Op_Table = LocalizationSettings.AssetDatabase.GetTableAsync(FlagTable);
        yield return Op_Table;
        if (Op_Table.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded && Op_Table.Result != null)
        {
            _usingTable = true;
            _localizedFlag.AssetChanged += OnFlagFromTable;
            Debug.Log("[Banderas] Usando la Asset Table '" + FlagTable + "'");
        }
        else Debug.LogWarning("[Banderas] No esta la Asset Table '" + FlagTable + "': uso las banderas dibujadas por codigo");
    }

    private void OnDestroy()
    {
        LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        if (_usingTable) _localizedFlag.AssetChanged -= OnFlagFromTable;
    }

    private void OnFlagFromTable(Sprite Spr_Flag)
    {
        if (_image == null) return;
        if (Spr_Flag != null) _image.sprite = Spr_Flag;
        else if (LocalizationSettings.SelectedLocale != null) // la tabla no tiene esa entrada: respaldo //
            _image.sprite = LocalizationSettings.SelectedLocale.Identifier.Code.StartsWith("en") ? _flagEnglish : _flagSpanish;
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
        if (_usingTable && _image.sprite != null && _image.sprite != _flagSpanish && _image.sprite != _flagEnglish) return; // la tabla se encarga //
        _image.sprite = locale.Identifier.Code.StartsWith("en") ? _flagEnglish : _flagSpanish;
    }

    private void ToggleLanguage()
    {
        var locales = LocalizationSettings.AvailableLocales.Locales;
        if (locales == null || locales.Count < 2) return;
        int current = locales.IndexOf(LocalizationSettings.SelectedLocale);
        LocalizationSettings.SelectedLocale = locales[(current + 1) % locales.Count];
    }

    // Instancia el prefab Resources/CowboyUI/LocaleFlag y conecta el click //
    private void EnsureUI()
    {
        _root = CowboyUI.Spawn(CowboyUI.LocaleFlag);
        if (_root == null) _root = CowboyUI.Keep(BuildUI());
        UIRefs Refs = _root.GetComponent<UIRefs>();
        _image = Refs.Get<Image>("Image");
        Button Btn = Refs.Get<Button>("Button");
        if (Btn != null) Btn.onClick.AddListener(ToggleLanguage);
    }

    // Arma la jerarquia de la bandera. La usa el generador de prefabs (y el respaldo) //
    public static GameObject BuildUI()
    {
        GameObject root = new GameObject(CowboyUI.LocaleFlag, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        UIRefs Refs = root.AddComponent<UIRefs>();
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 29500;
        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject flag = new GameObject("Flag", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
        flag.transform.SetParent(root.transform, false);
        RectTransform r = (RectTransform)flag.transform;
        r.anchorMin = r.anchorMax = new Vector2(1f, 1f);
        r.pivot = new Vector2(1f, 1f);
        r.anchoredPosition = new Vector2(-24f, -24f);
        r.sizeDelta = new Vector2(96f, 60f);
        Image image = flag.GetComponent<Image>();
        image.preserveAspect = false;
        flag.GetComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.8f);
        Refs.Set("Image", image);
        Refs.Set("Button", flag.GetComponent<Button>());
        return root;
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
