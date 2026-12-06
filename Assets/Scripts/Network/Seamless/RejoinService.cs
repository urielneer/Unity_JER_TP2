using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// ============================================================================================ //
//  Volver a la partida despues de salir A PROPOSITO                                            //
// ============================================================================================ //
//  - Si salis en medio de un duelo, NetworkManager.LeaveGame usa LeaveRoom(true): Photon te    //
//    deja "inactivo" en la sala (PlayerTtl) y el rival ve la partida en pausa.                 //
//  - En el menu aparece el boton "Volver a la partida (Xs)". Hace RejoinRoom(nombre): volves  //
//    a la MISMA sala con el MISMO ActorNumber, y el GameManager retoma el duelo donde estaba.  //
//  - Si se acaba el tiempo (DuelConfig.ReconnectWait), el boton desaparece y el rival gana    //
//    por abandono.                                                                             //
//  (Si lo que pasa es un corte de internet, la reconexion es automatica: PhotonSeamlessReconnection) //
// ============================================================================================ //
public class RejoinService : MonoBehaviourPunCallbacks
{
    private static string _roomName;
    private static float _deadline;
    private static bool _joining;

    private GameObject _root;
    private Text _label;
    private Button _button;

    #region    API
        public static bool IsDuelInProgress()
        {
            if (!PhotonNetwork.InRoom || SceneManager.GetActiveScene().buildIndex != 1) return false;
            DuelPhase phase = DuelState.CurrentPhase;
            return phase == DuelPhase.Intro || phase == DuelPhase.Preparation || phase == DuelPhase.Action || phase == DuelPhase.Paused;
        }
        public static void Remember(string roomName, float seconds)
        {
            _roomName = roomName;
            _deadline = Time.realtimeSinceStartup + Mathf.Max(5f, seconds);
            _joining = false;
            Debug.Log($"[Rejoin] Podés volver a '{roomName}' durante {seconds:0}s");
        }
        public static void Forget()
        {
            _roomName = null;
            _joining = false;
        }
        public static float SecondsLeft => string.IsNullOrEmpty(_roomName) ? 0f : Mathf.Max(0f, _deadline - Time.realtimeSinceStartup);
    #endregion API

    private void Update()
    {
        bool show = SceneManager.GetActiveScene().buildIndex == 0 && !PhotonNetwork.InRoom && SecondsLeft > 0f;
        if (show && _root == null) EnsureUI();
        if (_root != null && _root.activeSelf != show) _root.SetActive(show);
        if (!show)
        {
            if (!string.IsNullOrEmpty(_roomName) && SecondsLeft <= 0f) Forget();
            return;
        }
        if (_button == null || _label == null) return;
        _button.interactable = PhotonNetwork.IsConnectedAndReady && !_joining;
        _label.text = _joining
            ? Loc.Get("RejoinVolviendo", "Volviendo a la partida...")
            : Loc.Get("RejoinBoton", "VOLVER A LA PARTIDA ({0}s)", Mathf.CeilToInt(SecondsLeft));
    }

    private void OnClick()
    {
        if (string.IsNullOrEmpty(_roomName) || !PhotonNetwork.IsConnectedAndReady) return;
        _joining = true;
        PhotonSeamlessReconnection.ClearManualLeave();
        Debug.Log("[Rejoin] RejoinRoom " + _roomName);
        if (!PhotonNetwork.RejoinRoom(_roomName)) _joining = false;
    }

    public override void OnJoinRoomFailed(short returnCode, string message)
    {
        if (!_joining) return;
        _joining = false;
        Debug.LogWarning($"[Rejoin] No se pudo volver: {message} ({returnCode})");
        Forget();
        if (MasterManager.Instance != null) MasterManager.Instance.NetworkManager.ShowError(Loc.Get("RejoinFallo", "No se pudo volver a la partida (ya terminó o venció el tiempo)."));
    }

    // Instancia el prefab Resources/CowboyUI/RejoinButton y conecta el boton //
    private void EnsureUI()
    {
        _root = CowboyUI.Spawn(CowboyUI.RejoinButton);
        if (_root == null) _root = CowboyUI.Keep(BuildUI());
        UIRefs Refs = _root.GetComponent<UIRefs>();
        _button = Refs.Get<Button>("Button");
        _label = Refs.Get<Text>("Label");
        if (_button != null) _button.onClick.AddListener(OnClick);
    }

    // Arma la jerarquia del boton. La usa el generador de prefabs (y el respaldo) //
    public static GameObject BuildUI()
    {
        Font font = null;
        try { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
        if (font == null) try { font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { }

        GameObject root = new GameObject(CowboyUI.RejoinButton, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        UIRefs Refs = root.AddComponent<UIRefs>();
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 29600;
        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject btn = new GameObject("Button", typeof(RectTransform), typeof(Image), typeof(Button));
        btn.transform.SetParent(root.transform, false);
        RectTransform r = (RectTransform)btn.transform;
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0f);
        r.pivot = new Vector2(0.5f, 0f);
        r.anchoredPosition = new Vector2(0f, 60f);
        r.sizeDelta = new Vector2(640f, 90f);
        btn.GetComponent<Image>().color = new Color(0.95f, 0.65f, 0.15f, 0.95f);
        Refs.Set("Button", btn.GetComponent<Button>());

        GameObject txt = new GameObject("Text", typeof(RectTransform), typeof(Text));
        txt.transform.SetParent(btn.transform, false);
        RectTransform tr = (RectTransform)txt.transform;
        tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = Vector2.zero; tr.offsetMax = Vector2.zero;
        Text label = txt.GetComponent<Text>();
        if (font != null) label.font = font;
        label.text = "VOLVER A LA PARTIDA";
        label.fontSize = 36;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = new Color(0.15f, 0.08f, 0f);
        label.raycastTarget = false;
        Refs.Set("Label", label);
        return root;
    }
}
