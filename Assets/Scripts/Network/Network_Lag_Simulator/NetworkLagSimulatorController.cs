using UnityEngine;
using Photon.Pun;

// Photon Lag Simulator: le pide al peer de bajo nivel de Photon que agregue latencia, //
// jitter y perdida de paquetes a TODO lo que entra y sale. Se controla en vivo desde //
// el panel de red (F1) para mostrar en la defensa como se comporta el juego con mala red. //
public class NetworkLagSimulatorController : MonoBehaviour, INetworkLagSimulatorService
{
    public static NetworkLagSimulatorController Instance { get; private set; }

    [Header("Configuración de Red Simulada")]
    [SerializeField] private bool _enableSimulation = false;
    [SerializeField] private int _simulatedPing = 150;
    [SerializeField] private int _simulatedJitter = 30;
    [SerializeField] private int _packetLossPercentage = 0;

    public bool IsEnabled => _enableSimulation;
    public int Ping => _simulatedPing;
    public int Jitter => _simulatedJitter;
    public int PacketLoss => _packetLossPercentage;

    private void Awake()
    {
        if (Instance == null) Instance = this;
    }

    private void Start()
    {
        ApplySimulationState();
    }

    public void SetSimulatedPing(int latencyMs, int jitterMs)
    {
        _simulatedPing = Mathf.Max(0, latencyMs);
        _simulatedJitter = Mathf.Max(0, jitterMs);
        ApplySimulationState();
    }

    public void SetPacketLoss(float lossPercentage)
    {
        _packetLossPercentage = Mathf.Clamp(Mathf.RoundToInt(lossPercentage), 0, 100);
        ApplySimulationState();
    }

    public void EnableSimulation()
    {
        _enableSimulation = true;
        ApplySimulationState();
    }

    public void DisableSimulation()
    {
        _enableSimulation = false;
        ApplySimulationState();
    }

    // Vuelve a aplicar la configuracion del simulador (despues de un corte simulado) //
    public void Reapply() => ApplySimulationState();

    private void ApplySimulationState()
    {
        if (PhotonNetwork.NetworkingClient == null || PhotonNetwork.NetworkingClient.LoadBalancingPeer == null) return;
        var peer = PhotonNetwork.NetworkingClient.LoadBalancingPeer;

        // Activamos o desactivamos la simulación en el peer de bajo nivel de Photon //
        peer.IsSimulationEnabled = _enableSimulation;
        if (!_enableSimulation)
        {
            Debug.Log("[LagSimulator] Simulación DESACTIVADA. Red limpia.");
            return;
        }
        // El lag configurado es por tramo: ida + vuelta ~= 2x //
        peer.NetworkSimulationSettings.IncomingLag = _simulatedPing / 2;
        peer.NetworkSimulationSettings.OutgoingLag = _simulatedPing / 2;
        peer.NetworkSimulationSettings.IncomingJitter = _simulatedJitter / 2;
        peer.NetworkSimulationSettings.OutgoingJitter = _simulatedJitter / 2;
        peer.NetworkSimulationSettings.IncomingLossPercentage = _packetLossPercentage;
        peer.NetworkSimulationSettings.OutgoingLossPercentage = _packetLossPercentage;
        Debug.Log($"[LagSimulator] Simulación ACTIVA -> RTT extra: {_simulatedPing}ms | Jitter: {_simulatedJitter}ms | Pérdida: {_packetLossPercentage}%");
    }
}
