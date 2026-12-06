using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Hashtable = ExitGames.Client.Photon.Hashtable;

// ============================================================================================ //
//  Color de personaje                                                                          //
// ============================================================================================ //
//  - En la sala de espera aparece una fila de colores: el jugador elige el suyo.               //
//  - El color se guarda como Player Custom Property ("col"): Photon se lo manda a todos y      //
//    tambien a quien entra despues o reconecta. Ademas se recuerda en PlayerPrefs.             //
//  - En partida, el EnemyCharacter (el rival que ves en pantalla) se tiñe con SU color, y tu   //
//    nickname aparece con tu color en el HUD.                                                  //
//  - El tinte se aplica con un material propio, asi no pelea con las animaciones del Animator. //
// ============================================================================================ //
public class CharacterColorService : MonoBehaviourPunCallbacks
{
    public const string PropKey = "col";
    private const string PrefsKey = "cowboy_color";

    public static readonly Color[] Palette =
    {
        new Color(1.00f, 1.00f, 1.00f), // Original (sin tinte) //
        new Color(0.95f, 0.35f, 0.30f), // Rojo //
        new Color(0.35f, 0.60f, 1.00f), // Azul //
        new Color(0.40f, 0.85f, 0.40f), // Verde //
        new Color(1.00f, 0.80f, 0.25f), // Amarillo //
        new Color(0.75f, 0.45f, 1.00f), // Violeta //
    };
    public static readonly string[] PaletteNamesEs = { "Original", "Rojo", "Azul", "Verde", "Amarillo", "Violeta" };

    private GameObject _pickerRoot;
    private Image[] _swatchFrames;
    private Image _enemyImage;
    private int _appliedEnemyColor = -1;
    private Color _enemyOriginalColor = Color.white;

    #region    API estatica
        public static int IndexOf(int actor)
        {
            if (PhotonNetwork.CurrentRoom != null && PhotonNetwork.CurrentRoom.Players.TryGetValue(actor, out Player p)
                && p.CustomProperties.TryGetValue(PropKey, out object v) && v is int i)
                return Mathf.Clamp(i, 0, Palette.Length - 1);
            if (PhotonNetwork.LocalPlayer != null && actor == PhotonNetwork.LocalPlayer.ActorNumber)
                return Mathf.Clamp(PlayerPrefs.GetInt(PrefsKey, 0), 0, Palette.Length - 1);
            return 0;
        }
        public static Color ColorOf(int actor) => Palette[IndexOf(actor)];

        public static void SetLocalColor(int index)
        {
            index = Mathf.Clamp(index, 0, Palette.Length - 1);
            PlayerPrefs.SetInt(PrefsKey, index);
            if (PhotonNetwork.LocalPlayer != null)
                PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { { PropKey, index } });
        }
    #endregion API estatica

    #region    Red
        public override void OnJoinedRoom()
        {
            // Al entrar a una sala, publicar el color guardado //
                SetLocalColor(PlayerPrefs.GetInt(PrefsKey, 0));
        }
        public override void OnPlayerPropertiesUpdate(Player target, Hashtable changed)
        {
            if (changed.ContainsKey(PropKey)) _appliedEnemyColor = -1; // forzar re-tinte //
        }
    #endregion Red

    private void Update()
    {
        int scene = SceneManager.GetActiveScene().buildIndex;
        // Selector: solo en la sala de espera (escena de menu + dentro de una sala) //
            bool showPicker = scene == 0 && PhotonNetwork.InRoom;
            if (showPicker && _pickerRoot == null) EnsurePicker();
            if (_pickerRoot != null && _pickerRoot.activeSelf != showPicker) _pickerRoot.SetActive(showPicker);
            if (showPicker) RefreshPicker();
        // Tinte del rival en partida //
            if (scene == 1 && PhotonNetwork.InRoom) ApplyEnemyTint();
    }

    private void ApplyEnemyTint()
    {
        if (_enemyImage == null)
        {
            if (MasterManager.Instance == null || !(MasterManager.Instance.CharacterManager.EnemyPlayer is EnemyCharacter enemy)) return;
            _enemyImage = enemy.GetComponent<Image>();
            if (_enemyImage == null) return;
            _enemyOriginalColor = _enemyImage.color;
            _appliedEnemyColor = -1;
        }
        int enemyActor = DuelState.OpponentOf(DuelState.LocalActor);
        int idx = enemyActor != 0 ? IndexOf(enemyActor) : 0;
        if (idx == _appliedEnemyColor) return;
        _appliedEnemyColor = idx;
        // Tinte suave (multiplica el color original, sin tocar el material ni la transparencia) //
            Color c = Color.Lerp(Color.white, Palette[idx], 0.6f);
            _enemyImage.color = new Color(_enemyOriginalColor.r * c.r, _enemyOriginalColor.g * c.g, _enemyOriginalColor.b * c.b, _enemyOriginalColor.a);
    }

    #region    UI del selector
        // Instancia el prefab Resources/CowboyUI/ColorPicker y conecta los botones //
        private void EnsurePicker()
        {
            _pickerRoot = CowboyUI.Spawn(CowboyUI.ColorPicker);
            if (_pickerRoot == null) _pickerRoot = CowboyUI.Keep(BuildUI());
            UIRefs Refs = _pickerRoot.GetComponent<UIRefs>();
            TMPro.TMP_Text Title = Refs.Get<TMPro.TMP_Text>("Title");
            if (Title != null) Title.text = Loc.Get("HudColor", "Color");
            _swatchFrames = new Image[Palette.Length];
            for (int i = 0; i < Palette.Length; i++)
            {
                int index = i;
                Button Btn = Refs.Get<Button>("Swatch" + i);
                if (Btn == null) continue;
                Btn.onClick.AddListener(() => SetLocalColor(index));
                _swatchFrames[i] = Btn.GetComponent<Image>();
            }
        }

        // Arma la jerarquia del selector. La usa el generador de prefabs (y el respaldo) //
        public static GameObject BuildUI()
        {
            GameObject canvasGO = new GameObject(CowboyUI.ColorPicker, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            UIRefs Refs = canvasGO.AddComponent<UIRefs>();
            Canvas canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 29000;
            CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Columna a la IZQUIERDA de la pantalla, fuera del panel de la sala (no tapa los botones) //
            GameObject row = new GameObject("Column", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            row.transform.SetParent(canvasGO.transform, false);
            RectTransform rowRect = (RectTransform)row.transform;
            rowRect.anchorMin = rowRect.anchorMax = new Vector2(0f, 0.5f);
            rowRect.pivot = new Vector2(0f, 0.5f);
            rowRect.anchoredPosition = new Vector2(30f, 0f);
            rowRect.sizeDelta = new Vector2(90f, 70f * Palette.Length + 60f);
            row.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
            VerticalLayoutGroup layout = row.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(15, 15, 45, 15);
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            // Titulo //
                GameObject title = new GameObject("Title", typeof(RectTransform));
                title.transform.SetParent(row.transform, false);
                RectTransform tr = (RectTransform)title.transform;
                tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 1f);
                tr.pivot = new Vector2(0.5f, 1f);
                tr.anchoredPosition = new Vector2(0f, -8f);
                tr.sizeDelta = new Vector2(90f, 30f);
                title.AddComponent<LayoutElement>().ignoreLayout = true;
                TMPro.TextMeshProUGUI tt = title.AddComponent<TMPro.TextMeshProUGUI>();
                tt.text = "Color";
                tt.fontSize = 22;
                tt.alignment = TMPro.TextAlignmentOptions.Center;
                tt.color = Color.white;
                tt.raycastTarget = false;
                Refs.Set("Title", tt);
            // Un cuadrado por color //
                for (int i = 0; i < Palette.Length; i++)
                {
                    GameObject frame = new GameObject("Swatch" + i, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
                    frame.transform.SetParent(row.transform, false);
                    LayoutElement le = frame.GetComponent<LayoutElement>();
                    le.preferredWidth = 60f; le.preferredHeight = 60f;
                    Refs.Set("Swatch" + i, frame.GetComponent<Button>());

                    GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
                    fill.transform.SetParent(frame.transform, false);
                    RectTransform fr = (RectTransform)fill.transform;
                    fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one;
                    fr.offsetMin = new Vector2(6f, 6f); fr.offsetMax = new Vector2(-6f, -6f);
                    Image fillImg = fill.GetComponent<Image>();
                    fillImg.color = Palette[i];
                    fillImg.raycastTarget = false;
                }
            return canvasGO;
        }

        private void RefreshPicker()
        {
            int mine = IndexOf(DuelState.LocalActor);
            for (int i = 0; i < _swatchFrames.Length; i++)
                if (_swatchFrames[i] != null) _swatchFrames[i].color = i == mine ? Color.white : new Color(0.15f, 0.15f, 0.15f, 1f);
        }
    #endregion UI del selector
}
