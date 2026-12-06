using Photon.Pun;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// ============================================================================================ //
//  Nickname elegido por el jugador                                                             //
// ============================================================================================ //
//  - En los menus aparece un campo "Tu nombre" arriba a la izquierda.                          //
//  - Se guarda en PlayerPrefs (queda para la proxima vez) y se aplica a PhotonNetwork.NickName //
//    al instante: si estas en una sala, los demas lo ven actualizado (Photon sincroniza el     //
//    nickname como una Player Property mas).                                                   //
// ============================================================================================ //
public class PlayerNameService : MonoBehaviour
{
    private const string PrefsKey = "cowboy_nick";
    private const int MaxLength = 16;

    private GameObject _root;
    private InputField _input;

    public static string CurrentName
    {
        get
        {
            string saved = PlayerPrefs.GetString(PrefsKey, "").Trim();
            if (!string.IsNullOrEmpty(saved)) return saved;
            // Sin nombre elegido: uno al azar, como antes //
                string id = PhotonNetwork.LocalPlayer != null && !string.IsNullOrEmpty(PhotonNetwork.LocalPlayer.UserId)
                    ? PhotonNetwork.LocalPlayer.UserId.Substring(0, Mathf.Min(5, PhotonNetwork.LocalPlayer.UserId.Length))
                    : Random.Range(10000, 99999).ToString();
                return "Player " + id;
        }
    }

    public static void SetName(string name)
    {
        name = (name ?? "").Trim();
        if (name.Length > MaxLength) name = name.Substring(0, MaxLength);
        if (string.IsNullOrEmpty(name)) return;
        PlayerPrefs.SetString(PrefsKey, name);
        PlayerPrefs.Save();
        PhotonNetwork.NickName = name;
        Debug.Log("[Name] Nickname: " + name);
    }

    private void Start()
    {
        if (!string.IsNullOrEmpty(PlayerPrefs.GetString(PrefsKey, ""))) PhotonNetwork.NickName = CurrentName;
    }

    private void Update()
    {
        bool show = SceneManager.GetActiveScene().buildIndex == 0;
        if (show && _root == null) EnsureUI();
        if (_root != null && _root.activeSelf != show) _root.SetActive(show);
    }

    private void OnSubmit(string value)
    {
        SetName(value);
        _input.text = CurrentName;
    }

    // Instancia el prefab Resources/CowboyUI/NameEditor y conecta el campo //
    private void EnsureUI()
    {
        _root = CowboyUI.Spawn(CowboyUI.NameEditor);
        if (_root == null) _root = CowboyUI.Keep(BuildUI());
        UIRefs Refs = _root.GetComponent<UIRefs>();
        Text Title = Refs.Get<Text>("Title");
        if (Title != null) Title.text = Loc.Get("NombreTitulo", "Tu nombre (Enter para guardar)");
        Text Placeholder = Refs.Get<Text>("Placeholder");
        if (Placeholder != null) Placeholder.text = Loc.Get("NombrePlaceholder", "Escribí tu nombre...");
        _input = Refs.Get<InputField>("Input");
        if (_input == null) return;
        _input.characterLimit = MaxLength;
        _input.text = CurrentName;
        _input.onEndEdit.AddListener(OnSubmit);
    }

    // Arma la jerarquia del editor de nombre. La usa el generador de prefabs (y el respaldo) //
    public static GameObject BuildUI()
    {
        Font font = null;
        try { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
        if (font == null) try { font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { }

        GameObject root = new GameObject(CowboyUI.NameEditor, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        UIRefs Refs = root.AddComponent<UIRefs>();
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 29400;
        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // Panel //
            GameObject panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(root.transform, false);
            RectTransform pr = (RectTransform)panel.transform;
            pr.anchorMin = pr.anchorMax = new Vector2(0f, 1f);
            pr.pivot = new Vector2(0f, 1f);
            pr.anchoredPosition = new Vector2(30f, -30f);
            pr.sizeDelta = new Vector2(380f, 100f);
            panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
        // Titulo //
            Text title = NewText(panel.transform, font, 22, TextAnchor.UpperLeft, Color.white);
            title.name = "Title";
            title.text = "Tu nombre (Enter para guardar)";
            RectTransform tr = title.rectTransform;
            tr.anchorMin = new Vector2(0f, 1f); tr.anchorMax = new Vector2(1f, 1f); tr.pivot = new Vector2(0f, 1f);
            tr.anchoredPosition = new Vector2(12f, -6f); tr.sizeDelta = new Vector2(-24f, 30f);
            Refs.Set("Title", title);
        // Campo //
            GameObject field = new GameObject("Input", typeof(RectTransform), typeof(Image), typeof(InputField));
            field.transform.SetParent(panel.transform, false);
            RectTransform fr = (RectTransform)field.transform;
            fr.anchorMin = new Vector2(0f, 0f); fr.anchorMax = new Vector2(1f, 0f); fr.pivot = new Vector2(0.5f, 0f);
            fr.anchoredPosition = new Vector2(0f, 12f); fr.sizeDelta = new Vector2(-24f, 46f);
            field.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.92f);
            Text text = NewText(field.transform, font, 26, TextAnchor.MiddleLeft, Color.black);
            Stretch(text.rectTransform, 10f);
            text.supportRichText = false;
            Text placeholder = NewText(field.transform, font, 26, TextAnchor.MiddleLeft, new Color(0f, 0f, 0f, 0.4f));
            placeholder.name = "Placeholder";
            Stretch(placeholder.rectTransform, 10f);
            placeholder.text = "Escribí tu nombre...";
            placeholder.fontStyle = FontStyle.Italic;
            InputField input = field.GetComponent<InputField>();
            input.textComponent = text;
            input.placeholder = placeholder;
            input.characterLimit = MaxLength;
            input.lineType = InputField.LineType.SingleLine;
            Refs.Set("Input", input);
            Refs.Set("Placeholder", placeholder);
        return root;
    }

    private static Text NewText(Transform parent, Font font, int size, TextAnchor anchor, Color color)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        Text t = go.GetComponent<Text>();
        if (font != null) t.font = font;
        t.fontSize = size;
        t.alignment = anchor;
        t.color = color;
        t.raycastTarget = false;
        return t;
    }

    private static void Stretch(RectTransform r, float pad)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(pad, 0f); r.offsetMax = new Vector2(-pad, 0f);
    }
}
