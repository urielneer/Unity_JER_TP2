using Photon.Pun;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// ============================================================================================ //
//  Selector de ciudad del clima (API)                                                          //
// ============================================================================================ //
//  - Boton abajo a la derecha, visible en la SALA DE ESPERA. En la partida no se muestra: el   //
//    clima ya aparece en el HUD (mismo texto, WeatherService.DescribeCurrent) y se usa la C.   //
//  - Click o tecla C: pasa a la otra ciudad (Buenos Aires <-> Tokio). En partida se usa la C   //
//    porque el cursor esta oculto y el click dispara.                                          //
//  - Lo puede usar cualquiera de los dos jugadores: se guarda en la sala ("wx.ci") y el        //
//    Master vuelve a consultar Open-Meteo. El fondo pasa a dia o noche segun la ciudad.        //
// ============================================================================================ //
public class CityToggleWidget : MonoBehaviour
{
    private GameObject _root;
    private Text _label;
    private float _cooldown;

    private void Start()
    {
        EnsureUI();
        WeatherService.OnCityChanged += Refresh;
        WeatherService.OnWeatherChanged += Refresh;
        Refresh();
    }

    private void OnDestroy()
    {
        WeatherService.OnCityChanged -= Refresh;
        WeatherService.OnWeatherChanged -= Refresh;
    }

    private void Update()
    {
        bool Bool_Active = PhotonNetwork.InRoom && DuelConfig.WeatherEnabled;
        bool Bool_Show = Bool_Active && UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex == 0;
        if (_root != null && _root.activeSelf != Bool_Show) { _root.SetActive(Bool_Show); if (Bool_Show) Refresh(); }
        if (!Bool_Active) return;
        _cooldown -= Time.unscaledDeltaTime;
        Keyboard Kb = Keyboard.current;
        if (Kb != null && Kb.cKey.wasPressedThisFrame && !GameManager.IsTypingInUI()) Next();
    }

    private void Next()
    {
        // Evita que dos toques seguidos le peguen dos veces a la API //
            if (_cooldown > 0f) return;
        _cooldown = 1.5f;
        WeatherService.RequestNextCity();
    }

    private void Refresh()
    {
        if (_label == null) return;
        _label.text = WeatherService.DescribeCurrent() + "   " + WeatherService.ChangeCityHint;
    }

    // Instancia el prefab Resources/CowboyUI/CityToggle y conecta el click //
    private void EnsureUI()
    {
        _root = CowboyUI.Spawn(CowboyUI.CityToggle);
        if (_root == null) _root = CowboyUI.Keep(BuildUI());
        UIRefs Refs = _root.GetComponent<UIRefs>();
        _label = Refs.Get<Text>("Label");
        Button Btn = Refs.Get<Button>("Button");
        if (Btn != null) Btn.onClick.AddListener(Next);
        _root.SetActive(false);
    }

    // Arma la jerarquia del boton. La usa el generador de prefabs (y el respaldo) //
    public static GameObject BuildUI()
    {
        GameObject root = new GameObject(CowboyUI.CityToggle, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        UIRefs Refs = root.AddComponent<UIRefs>();
        Canvas Cnv = root.GetComponent<Canvas>();
        Cnv.renderMode = RenderMode.ScreenSpaceOverlay;
        Cnv.sortingOrder = 29450;
        CanvasScaler Scl = root.GetComponent<CanvasScaler>();
        Scl.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        Scl.referenceResolution = new Vector2(1920f, 1080f);
        Scl.matchWidthOrHeight = 0.5f;

        GameObject GObj_Btn = new GameObject("Button", typeof(RectTransform), typeof(Image), typeof(Button));
        GObj_Btn.transform.SetParent(root.transform, false);
        RectTransform Rt = (RectTransform)GObj_Btn.transform;
        Rt.anchorMin = Rt.anchorMax = new Vector2(1f, 0f);
        Rt.pivot = new Vector2(1f, 0f);
        Rt.anchoredPosition = new Vector2(-20f, 20f);
        Rt.sizeDelta = new Vector2(620f, 52f);
        GObj_Btn.GetComponent<Image>().color = new Color(0.08f, 0.10f, 0.18f, 0.85f);
        Refs.Set("Button", GObj_Btn.GetComponent<Button>());

        Font Fnt = null;
        try { Fnt = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
        if (Fnt == null) try { Fnt = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { }
        GameObject GObj_Txt = new GameObject("Text", typeof(RectTransform), typeof(Text));
        GObj_Txt.transform.SetParent(GObj_Btn.transform, false);
        RectTransform RtT = (RectTransform)GObj_Txt.transform;
        RtT.anchorMin = Vector2.zero; RtT.anchorMax = Vector2.one; RtT.offsetMin = new Vector2(12f, 0f); RtT.offsetMax = new Vector2(-12f, 0f);
        Text Lbl = GObj_Txt.GetComponent<Text>();
        Lbl.font = Fnt;
        Lbl.text = "Buenos Aires   [C] Cambiar ciudad";
        Lbl.fontSize = 24;
        Lbl.alignment = TextAnchor.MiddleCenter;
        Lbl.color = Color.white;
        Lbl.raycastTarget = false;
        Refs.Set("Label", Lbl);
        return root;
    }
}
