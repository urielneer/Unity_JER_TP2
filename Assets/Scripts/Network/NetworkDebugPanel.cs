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
    private Rect _window = new Rect(20, 140, 380, 470);
    private float _ping = 150, _jitter = 30, _loss = 0;
    private GUIStyle _label;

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
        if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame)
        {
            _visible = !_visible;
            if (_visible && Sim != null) { _ping = Sim.Ping; _jitter = Sim.Jitter; _loss = Sim.PacketLoss; }
            if (MasterManager.Instance != null)
            {
                if (_visible) MasterManager.Instance.GameManager.ShowCursor();
                else if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex == 1) MasterManager.Instance.GameManager.HideCursor();
            }
        }
    }

    private void OnGUI()
    {
        // Indicador chico siempre visible: ping (verde / amarillo / rojo) //
            if (PhotonNetwork.IsConnected)
            {
                int ping = PhotonNetwork.GetPing();
                GUI.color = ping < 100 ? Color.green : ping < 200 ? Color.yellow : Color.red;
                GUI.Label(new Rect(10, Screen.height - 24, 400, 22), $"Ping {ping} ms{(Sim != null && Sim.IsEnabled ? "  [LAG SIM]" : "")}  ·  F1: red");
                GUI.color = Color.white;
            }
        if (!_visible) return;
        if (_label == null) _label = new GUIStyle(GUI.skin.label) { richText = true, wordWrap = true };
        _window = GUI.Window(48151, _window, DrawWindow, "Red / Lag Simulator / Live-Ops");
    }

    private void DrawWindow(int id)
    {
        GUILayout.Label($"<b>Estado:</b> {PhotonNetwork.NetworkClientState}  ·  <b>Ping:</b> {PhotonNetwork.GetPing()} ms", _label);
        if (PhotonNetwork.InRoom)
        {
            GUILayout.Label($"<b>Sala:</b> {PhotonNetwork.CurrentRoom.Name}  ·  <b>Master:</b> {PhotonNetwork.MasterClient?.NickName}{(PhotonNetwork.IsMasterClient ? " (vos)" : "")}", _label);
            GUILayout.Label($"<b>Fase:</b> {DuelState.CurrentPhase} #{DuelState.CurrentPhaseId}  ·  quedan {DuelState.PhaseTimeLeft:0.0}s", _label);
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
            Debug.LogWarning("[NetworkDebugPanel] Simulando perdida de conexion");
            PhotonNetwork.NetworkingClient.SimulateConnectionLoss(true);
        }
        GUI.enabled = true;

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
