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
        Build();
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

    private void Build()
    {
        _root = new GameObject("CityToggle", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        DontDestroyOnLoad(_root);
        Canvas Cnv = _root.GetComponent<Canvas>();
        Cnv.renderMode = RenderMode.ScreenSpaceOverlay;
        Cnv.sortingOrder = 29450;
        CanvasScaler Scl = _root.GetComponent<CanvasScaler>();
        Scl.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        Scl.referenceResolution = new Vector2(1920f, 1080f);
        Scl.matchWidthOrHeight = 0.5f;

        GameObject GObj_Btn = new GameObject("Button", typeof(RectTransform), typeof(Image), typeof(Button));
        GObj_Btn.transform.SetParent(_root.transform, false);
        RectTransform Rt = (RectTransform)GObj_Btn.transform;
        Rt.anchorMin = Rt.anchorMax = new Vector2(1f, 0f);
        Rt.pivot = new Vector2(1f, 0f);
        Rt.anchoredPosition = new Vector2(-20f, 20f);
        Rt.sizeDelta = new Vector2(620f, 52f);
        GObj_Btn.GetComponent<Image>().color = new Color(0.08f, 0.10f, 0.18f, 0.85f);
        GObj_Btn.GetComponent<Button>().onClick.AddListener(Next);

        Font Fnt = null;
        try { Fnt = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
        if (Fnt == null) try { Fnt = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { }
        GameObject GObj_Txt = new GameObject("Text", typeof(RectTransform), typeof(Text));
        GObj_Txt.transform.SetParent(GObj_Btn.transform, false);
        RectTransform RtT = (RectTransform)GObj_Txt.transform;
        RtT.anchorMin = Vector2.zero; RtT.anchorMax = Vector2.one; RtT.offsetMin = new Vector2(12f, 0f); RtT.offsetMax = new Vector2(-12f, 0f);
        _label = GObj_Txt.GetComponent<Text>();
        _label.font = Fnt;
        _label.fontSize = 24;
        _label.alignment = TextAnchor.MiddleCenter;
        _label.color = Color.white;
        _label.raycastTarget = false;
        _root.SetActive(false);
    }
}
