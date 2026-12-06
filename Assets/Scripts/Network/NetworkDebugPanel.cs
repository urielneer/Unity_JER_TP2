using Photon.Pun;
using UnityEngine;
using UnityEngine.InputSystem;

// ============================================================================================ //
//  Panel de red (F1) - pensado para la defensa del parcial                                     //
// ============================================================================================ //
//  - Muestra ping real, estado de conexion, quien es Master, fase y config de Live-Ops.        //
//  - Prende/apaga el Photon Lag Simulator y ajusta ping / jitter / perdida en vivo.            //
//  - Presets: "Buena red", "Mala red", "Horrible".                                             //
//  - "Simular corte" -> SimulateConnectionLoss: dispara el timeout real y la reconexion.       //
//  - "Recargar Live-Ops" vuelve a bajar Remote Config sin reiniciar el juego.                  //
//  Usa IMGUI a proposito: no necesita prefab ni canvas, y funciona igual en la Build.          //
// ============================================================================================ //
public class NetworkDebugPanel : MonoBehaviour
{
    private bool _visible;
    private Rect _window = new Rect(20, 60, 420, 560);
    private float _ping = 150, _jitter = 30, _loss = 0;
    private GUIStyle _label;
    private float _copied = -10f;
    private float _cutStart;

    // ---- Corte de conexion simulado ---- //
    public static bool SimulatedCutActive
    {
        get
        {
            var Peer = PhotonNetwork.NetworkingClient?.LoadBalancingPeer;
            return Peer != null && Peer.IsSimulationEnabled && Peer.NetworkSimulationSettings.IncomingLossPercentage >= 100 && Peer.NetworkSimulationSettings.OutgoingLossPercentage >= 100;
        }
    }
    // SimulateConnectionLoss deja la perdida en 100 % para siempre: si no se apaga, la reconexion //
    // tambien pierde todos los paquetes y nunca vuelve. Se llama apenas Photon detecta el corte. //
    public static void EndSimulatedCut()
    {
        if (!SimulatedCutActive) return;
        var Peer = PhotonNetwork.NetworkingClient.LoadBalancingPeer;
        Peer.NetworkSimulationSettings.IncomingLossPercentage = 0;
        Peer.NetworkSimulationSettings.OutgoingLossPercentage = 0;
        Peer.IsSimulationEnabled = false;
        if (NetworkLagSimulatorController.Instance != null) NetworkLagSimulatorController.Instance.Reapply(); // vuelve el Lag Simulator si estaba prendido //
        Debug.Log("[NetworkDebugPanel] Fin del corte simulado: la red vuelve a funcionar y arranca la reconexion");
    }

    // ---- Objeto propio: no depende de ningun manager. Si los managers se rompen, el panel sigue andando ---- //
    private static NetworkDebugPanel _self;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateStandalone()
    {
        if (_self != null) return;
        GameObject go = new GameObject("NetworkDebugPanel (diagnostico)");
        DontDestroyOnLoad(go);
        _self = go.AddComponent<NetworkDebugPanel>();
    }
    private void Awake()
    {
        if (_self != null && _self != this) { Destroy(this); return; }
        _self = this;
        Application.logMessageReceived += OnLog;
    }
    private void OnDestroy() { if (_self == this) Application.logMessageReceived -= OnLog; }

    // ---- Log en memoria (para copiarlo y pegarlo en el chat, sirve tambien en la Build) ---- //
    private static readonly System.Collections.Generic.List<string> _log = new System.Collections.Generic.List<string>();
    private static void OnLog(string msg, string stack, LogType type)
    {
        bool important = type == LogType.Error || type == LogType.Exception || type == LogType.Assert || type == LogType.Warning
                         || msg.StartsWith("[Menus]") || msg.StartsWith("[Network") || msg.StartsWith("[Rejoin") || msg.StartsWith("[Game Manager]") || msg.StartsWith("[Recuperacion]");
        if (!important) return;
        string line = $"{Time.realtimeSinceStartup:0.0}s [{type}] {msg}";
        if (type == LogType.Exception || type == LogType.Error)
        {
            string[] st = (stack ?? "").Split('\n');
            for (int i = 0; i < st.Length && i < 4; i++) if (st[i].Trim().Length > 0) line += "\n      " + st[i].Trim();
        }
        _log.Add(line);
        if (_log.Count > 80) _log.RemoveAt(0);
    }
    private string BuildReport()
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("=== Diagnostico Cowboy Project ===");
        sb.AppendLine($"Escena activa: {UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex} · Photon: {PhotonNetwork.NetworkClientState} · InRoom: {PhotonNetwork.InRoom} · Master: {PhotonNetwork.IsMasterClient}");
        sb.AppendLine(ManagersSummary());
        try { sb.AppendLine(SceneDetails()); } catch (System.Exception e) { sb.AppendLine("SceneDetails fallo: " + e.Message); }
        foreach (string l in _log) sb.AppendLine(l);
        return sb.ToString();
    }
    private static string ManagersSummary()
    {
        if (MasterManager.Instance == null) return "MasterManager: NULL (destruido)";
        if (MasterManager.Instance.GameManager == null) return "GameManager: NULL";
        try { return MasterManager.Instance.GameManager.MenuDiagnostics(); } catch (System.Exception e) { return "MenuDiagnostics fallo: " + e.Message; }
    }

    // Camaras, canvas y menus: lo necesario para saber por que no se ve nada //
    private static string SceneDetails()
    {
        var sb = new System.Text.StringBuilder();
        foreach (Camera c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            sb.AppendLine($"  Camara '{c.name}' escena={c.gameObject.scene.name} activa={c.isActiveAndEnabled} depth={c.depth} mask={c.cullingMask} far={c.farClipPlane}");
        if (MasterManager.Instance != null && MasterManager.Instance.MenuManager != null)
        {
            MenuManager mm = MasterManager.Instance.MenuManager;
            Canvas cv = mm.GetComponent<Canvas>();
            if (cv != null) sb.AppendLine($"  MenuCanvas '{cv.name}' enabled={cv.enabled} activo={cv.gameObject.activeInHierarchy} modo={cv.renderMode} cam={(cv.worldCamera != null ? cv.worldCamera.name + "@" + cv.worldCamera.gameObject.scene.name : "NULL")} plane={cv.planeDistance} layer={LayerMask.LayerToName(cv.gameObject.layer)} escala={cv.transform.lossyScale}");
            CanvasGroup g = mm.GetComponent<CanvasGroup>();
            if (g != null) sb.AppendLine($"  CanvasGroup alpha={g.alpha}");
            BaseMenuType cur = mm.CurrentMenu;
            foreach (BaseMenuType m in mm.GetComponentsInChildren<BaseMenuType>(true))
                if (m.gameObject.activeSelf || m == cur) sb.AppendLine($"  Menu '{m.MenuName}' activeSelf={m.gameObject.activeSelf} enJerarquia={m.gameObject.activeInHierarchy} actual={(m == cur)}");
            if (cur != null && cur.transform.root != mm.transform.root) sb.AppendLine($"  OJO: el menu actual pertenece a otro objeto raiz: {cur.transform.root.name}");
        }
        foreach (MasterManager m in Object.FindObjectsByType<MasterManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            sb.AppendLine($"  MasterManager '{m.name}' escena={m.gameObject.scene.name} activo={m.gameObject.activeInHierarchy} esInstance={(m == MasterManager.Instance)}");
        var es = UnityEngine.EventSystems.EventSystem.current;
        sb.Append($"  EventSystem={(es != null ? es.name + "@" + es.gameObject.scene.name : "NULL")}");
        return sb.ToString();
    }

    // ---- Recuperacion automatica de la pantalla azul ---- //
    private float _brokenTimer, _lastReload = -100f;
    private int _recreations;
    private void RecoveryTick()
    {
        int scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex;
        bool broken = false; string why = "";
        if (scene == 0)
        {
            if (!PhotonNetwork.IsConnectedAndReady) { _brokenTimer = 0f; return; } // todavia conectando: hay pantalla de carga //
            if (MasterManager.Instance == null || MasterManager.Instance.MenuManager == null) { broken = true; why = "no hay MasterManager/MenuManager"; }
            else
            {
                BaseMenuType cur = MasterManager.Instance.MenuManager.CurrentMenu;
                if (cur == null || !cur.gameObject.activeInHierarchy) { broken = true; why = "ningun menu visible"; }
            }
        }
        else if (scene == 1)
        {
            // En el nivel pero fuera de la sala y ya conectado de forma estable (no reconectando) //
            ClientStateStable(out bool stable);
            if (!PhotonNetwork.InRoom && stable) { broken = true; why = "en el nivel pero fuera de la sala"; }
            else if (PhotonNetwork.InRoom && MasterManager.Instance != null && MasterManager.Instance.MenuManager != null)
            {
                BaseMenuType cur = MasterManager.Instance.MenuManager.CurrentMenu;
                if (cur == null || !cur.gameObject.activeInHierarchy || GameManager.IsLobbyMenu(cur.MenuName)) { broken = true; why = "en partida sin HUD"; }
            }
        }
        _brokenTimer = broken ? _brokenTimer + Time.unscaledDeltaTime : 0f;
        if (_brokenTimer < 2.5f) return;
        _brokenTimer = 0f;
        if (Time.realtimeSinceStartup - _lastReload < 8f) return;
        _lastReload = Time.realtimeSinceStartup;
        Debug.LogWarning($"[Recuperacion] Pantalla sin menu ({why}). {ManagersSummary()}");
        try
        {
            if (MasterManager.Instance != null && (MasterManager.Instance.GameManager == null || MasterManager.Instance.NetworkManager == null || MasterManager.Instance.MenuManager == null))
            {
                // Recrear solo sirve si la escena trae una copia sana; nunca mas de 2 veces por sesion //
                if (++_recreations > 2) { Debug.LogError("[Recuperacion] Siguen faltando managers. Mandar este diagnostico."); return; }
                Debug.LogWarning("[Recuperacion] Faltan managers: se recrean recargando la escena del menu");
                if (PhotonNetwork.NetworkClientState == Photon.Realtime.ClientState.Joined) PhotonNetwork.LeaveRoom(false);
                Destroy(MasterManager.Instance.gameObject);
                UnityEngine.SceneManagement.SceneManager.LoadScene(0);
            }
            else if (scene == 1 && PhotonNetwork.InRoom && MasterManager.Instance != null && MasterManager.Instance.MenuManager != null)
                MasterManager.Instance.MenuManager.OpenMenu("HUD");
            else if (scene != 0) UnityEngine.SceneManagement.SceneManager.LoadScene(0);
            else if (MasterManager.Instance != null && MasterManager.Instance.MenuManager != null)
                MasterManager.Instance.MenuManager.OpenMenu(PhotonNetwork.InRoom ? "WaitingRoom" : "TitleMenu");
            else UnityEngine.SceneManagement.SceneManager.LoadScene(0);
        }
        catch (System.Exception e) { Debug.LogException(e); }
    }
    private static void ClientStateStable(out bool stable)
    {
        var st = PhotonNetwork.NetworkClientState;
        stable = st == Photon.Realtime.ClientState.ConnectedToMasterServer || st == Photon.Realtime.ClientState.JoinedLobby;
    }

    private void Toggle()
    {
        _visible = !_visible;
        CursorGuard.ForceVisible = _visible;
        if (_visible && Sim != null) { _ping = Sim.Ping; _jitter = Sim.Jitter; _loss = Sim.PacketLoss; }
        if (_visible) { Cursor.visible = true; Cursor.lockState = CursorLockMode.None; }
        else if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex == 1 && MasterManager.Instance != null && MasterManager.Instance.GameManager != null)
            MasterManager.Instance.GameManager.HideCursor();
    }

    private INetworkLagSimulatorService Sim
    {
        get
        {
            if (NetworkLagSimulatorController.Instance == null)
                gameObject.AddComponent<NetworkLagSimulatorController>();
            return NetworkLagSimulatorController.Instance;
        }
    }

    private void Update()
    {
        // F1, F8 o Ctrl+D (en muchas notebooks F1 es una tecla multimedia y necesita Fn) //
        Keyboard kb = Keyboard.current;
        if (kb != null && (kb.f1Key.wasPressedThisFrame || kb.f8Key.wasPressedThisFrame || (kb.ctrlKey.isPressed && kb.dKey.wasPressedThisFrame)))
            Toggle();
        try { RecoveryTick(); } catch (System.Exception e) { Debug.LogException(e); }
    }

    private void OnGUI()
    {
        // Boton siempre visible (por si F1 no anda) + ping //
            GUI.depth = -1000;
            if (GUI.Button(new Rect(8, Screen.height - 28, 90, 22), _visible ? "Cerrar" : "Diagnóstico")) Toggle();
            if (PhotonNetwork.IsConnected)
            {
                int ping = PhotonNetwork.GetPing();
                GUI.color = ping < 100 ? Color.green : ping < 200 ? Color.yellow : Color.red;
                GUI.Label(new Rect(104, Screen.height - 26, 400, 22), $"Ping {ping} ms{(Sim != null && Sim.IsEnabled ? "  [LAG SIM]" : "")}  ·  F1 / F8 / Ctrl+D");
                GUI.color = Color.white;
            }
        if (!_visible) return;
        if (_label == null) _label = new GUIStyle(GUI.skin.label) { richText = true, wordWrap = true };
        _window = GUI.Window(48151, _window, DrawWindow, "Red / Lag Simulator / Live-Ops");
    }

    private void DrawWindow(int id)
    {
        GUILayout.Label($"<b>Estado:</b> {PhotonNetwork.NetworkClientState}  ·  <b>Ping:</b> {PhotonNetwork.GetPing()} ms", _label);
        GUILayout.Label("<size=11>" + ManagersSummary() + "</size>", _label);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("COPIAR DIAGNÓSTICO")) { GUIUtility.systemCopyBuffer = BuildReport(); _copied = Time.realtimeSinceStartup; }
        if (GUILayout.Button("Volver al título")) { try { if (PhotonNetwork.InRoom && PhotonNetwork.NetworkClientState == Photon.Realtime.ClientState.Joined) PhotonNetwork.LeaveRoom(false); } catch { } UnityEngine.SceneManagement.SceneManager.LoadScene(0); }
        GUILayout.EndHorizontal();
        if (Time.realtimeSinceStartup - _copied < 3f) GUILayout.Label("<color=#80ff80>Copiado. Pegalo en el chat con Ctrl+V.</color>", _label);
        for (int i = Mathf.Max(0, _log.Count - 3); i < _log.Count; i++)
            if (_log[i].Contains("[Error]") || _log[i].Contains("[Exception]")) GUILayout.Label("<size=10><color=#ff8080>" + _log[i].Split('\n')[0] + "</color></size>", _label);
        if (PhotonNetwork.InRoom)
        {
            GUILayout.Label($"<b>Sala:</b> {PhotonNetwork.CurrentRoom.Name}  ·  <b>Master:</b> {PhotonNetwork.MasterClient?.NickName}{(PhotonNetwork.IsMasterClient ? " (vos)" : "")}", _label);
            GUILayout.Label($"<b>Fase:</b> {DuelState.CurrentPhase} #{DuelState.CurrentPhaseId}  ·  quedan {DuelState.PhaseTimeLeft:0.0}s", _label);
            if (MasterManager.Instance != null && MasterManager.Instance.CharacterManager != null)
            {
                if (MasterManager.Instance.CharacterManager.EnemyPlayer is EnemyCharacter enemy)
                    GUILayout.Label("<size=11>" + enemy.DebugState() + "</size>", _label);
                if (MasterManager.Instance.CharacterManager.OwnPlayer is PlayerCharacter own)
                    GUILayout.Label($"<size=11>Vos: pos={own.LocationIndex} escondido={own.IsHiding}</size>", _label);
            }
        }
        GUILayout.Space(6);

        // Lag Simulator //
            INetworkLagSimulatorService sim = Sim;
            bool enabled = GUILayout.Toggle(sim.IsEnabled, " Photon Lag Simulator activo");
            if (enabled != sim.IsEnabled) { if (enabled) sim.EnableSimulation(); else sim.DisableSimulation(); }
            GUILayout.Label($"Ping extra (RTT): {_ping:0} ms");
            _ping = GUILayout.HorizontalSlider(_ping, 0, 600);
            GUILayout.Label($"Jitter: {_jitter:0} ms");
            _jitter = GUILayout.HorizontalSlider(_jitter, 0, 200);
            GUILayout.Label($"Pérdida de paquetes: {_loss:0} %");
            _loss = GUILayout.HorizontalSlider(_loss, 0, 30);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Aplicar")) Apply(_ping, _jitter, _loss);
            if (GUILayout.Button("Buena"))    Apply(40, 5, 0);
            if (GUILayout.Button("Mala"))     Apply(250, 60, 3);
            if (GUILayout.Button("Horrible")) Apply(500, 150, 10);
            GUILayout.EndHorizontal();

        GUILayout.Space(6);
        GUI.enabled = PhotonNetwork.InRoom;
        if (GUILayout.Button("Simular corte de conexión (prueba de reconexión)"))
        {
            // Pierde el 100 % de los paquetes: Photon detecta el corte por timeout (~10 s) como si se //
            // hubiera caido internet, y ahi arranca la reconexion automatica //
            Debug.LogWarning("[NetworkDebugPanel] Simulando perdida de conexion");
            _cutStart = Time.realtimeSinceStartup;
            PhotonNetwork.NetworkingClient.SimulateConnectionLoss(true);
        }
        GUI.enabled = true;
        if (SimulatedCutActive)
            GUILayout.Label($"<color=#ffcc66>Corte simulado: Photon lo detecta por timeout en unos {Mathf.Max(0, 10 - (int)(Time.realtimeSinceStartup - _cutStart))} s y despues reconecta solo.</color>", _label);

        GUILayout.Space(6);
        GUILayout.Label("<b>Live-Ops:</b> " + LiveOpsManager.LastStatus, _label);
        foreach (string line in DuelConfig.Describe()) GUILayout.Label("<size=11>" + line + "</size>", _label);
        if (GUILayout.Button("Recargar Live-Ops (Remote Config)") && LiveOpsManager.Instance != null)
            _ = LiveOpsManager.Instance.FetchAsync();

        GUILayout.Label("<size=11>Estadísticas locales: " + PlayerStats.Summary + "</size>", _label);
        GUI.DragWindow();
    }

    private void Apply(float ping, float jitter, float loss)
    {
        _ping = ping; _jitter = jitter; _loss = loss;
        Sim.SetSimulatedPing(Mathf.RoundToInt(ping), Mathf.RoundToInt(jitter));
        Sim.SetPacketLoss(loss);
        Sim.EnableSimulation();
    }
}
