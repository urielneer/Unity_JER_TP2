using System;
using System.Collections;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

// 1. Interfaz para desacoplar el servicio de red (Interface Segregation / Dependency Inversion)
public interface INetworkReconnectionService
{
    event Action OnReconnectionSuccess;
    event Action OnReconnectionFailed;
    void AttemptReconnect();
}

// 2. Implementacion concreta para Photon - Reconexion "seamless"
//
//  Como funciona:
//   - La sala se crea con PlayerTtl > 0 (ver NetworkManager.CreateRoom). Si un jugador se cae,
//     Photon lo deja "inactivo" en la sala en vez de sacarlo.
//   - Al detectar la desconexion (OnDisconnected) intentamos ReconnectAndRejoin(), que reusa el
//     token de la sesion y vuelve a entrar a la MISMA sala con el MISMO ActorNumber.
//   - Si falla, reintentamos con espera creciente hasta agotar los intentos.
//   - Como todo el estado del duelo vive en las Room Custom Properties, al reingresar el
//     GameManager simplemente lo vuelve a leer y el jugador sigue donde estaba.
//   - Mientras tanto, el otro jugador ve la partida en pausa (GameManager.OnPlayerLeftRoom).
public class PhotonSeamlessReconnection : MonoBehaviourPunCallbacks, INetworkReconnectionService
{
    #region    Config
        // Tiempo que Photon guarda el lugar del jugador desconectado (ms) //
        public const int PlayerTtlMs = 30000;
        // Intentos y espera entre intentos //
        [SerializeField] private int _maxAttempts = 8;
        [SerializeField] private float _firstRetryDelay = 0.5f;
        [SerializeField] private float _maxRetryDelay = 4f;
    #endregion Config

    #region    Estado
        public static PhotonSeamlessReconnection Instance { get; private set; }
        public static bool IsReconnecting { get; private set; }
        public static bool IsManualLeave { get; private set; }

        public event Action OnReconnectionSuccess;
        public event Action OnReconnectionFailed;
        public event Action<int, int> OnReconnectionAttempt; // intento, maximo //

        private string _cachedRoomName;
        private Coroutine _retryRoutine;
        private int _attempt;
        private int _masterRetries;
    #endregion Estado

    #region    API estatica
        public static void EnsureExists(GameObject host)
        {
            if (Instance != null) return;
            Instance = FindFirstObjectByType<PhotonSeamlessReconnection>();
            if (Instance == null && host != null) Instance = host.AddComponent<PhotonSeamlessReconnection>();
        }
        public static void MarkManualLeave()  { IsManualLeave = true; IsReconnecting = false; if (Instance != null) Instance.StopRetrying(); }
        public static void ClearManualLeave() { IsManualLeave = false; }
    #endregion API estatica

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }

    public void SetTargetRoom(string roomName)
    {
        _cachedRoomName = roomName;
        IsManualLeave = false;
    }

    public void MarkAsManualDisconnect() => MarkManualLeave();

    #region    Callbacks Photon
        public override void OnDisconnected(DisconnectCause cause)
        {
            // Si el corte fue el simulado del panel F1, primero "volver a enchufar el cable" //
                NetworkDebugPanel.EndSimulatedCut();
            // Salida voluntaria o cierre de la app: no reconectar //
                if (IsManualLeave || cause == DisconnectCause.DisconnectByClientLogic || cause == DisconnectCause.ApplicationQuit)
                {
                    IsReconnecting = false;
                    return;
                }
            // Errores de configuracion (App Id vacio, auth, region...): reintentar no sirve de nada //
                if (!IsTransient(cause))
                {
                    IsReconnecting = false;
                    StopRetrying();
                    DuelHUD.ShowReconnecting(false, 0, 0);
                    Debug.LogError($"[Reconnection] Desconexion por configuracion ({cause}): no se reintenta. Revisar PhotonServerSettings (App Id Realtime).");
                    return;
                }
            // Si no estabamos en una sala, alcanza con volver al Master (con limite de intentos) //
                if (string.IsNullOrEmpty(_cachedRoomName))
                {
                    if (++_masterRetries > _maxAttempts) { Debug.LogError("[Reconnection] No se pudo volver a conectar al Master."); return; }
                    Debug.LogWarning($"[Reconnection] Desconexion fuera de sala ({cause}). Reconectando al Master...");
                    StartCoroutine(ReconnectToMasterRoutine());
                    return;
                }
            Debug.LogWarning($"[Reconnection] Desconexion detectada: {cause}. Intentando reconexion fluida...");
            if (!IsReconnecting)
            {
                IsReconnecting = true;
                _attempt = 0;
                DuelHUD.ShowReconnecting(true, 0, _maxAttempts);
            }
            ScheduleRetry();
        }

        public override void OnConnectedToMaster()
        {
            _masterRetries = 0;
            if (!IsReconnecting) return;
            // ReconnectAndRejoin no se pudo usar: reingresar a mano //
                Debug.Log("[Reconnection] Reconectado al Master. Reingresando a la sala " + _cachedRoomName);
                PhotonNetwork.RejoinRoom(_cachedRoomName);
        }

        public override void OnJoinedRoom()
        {
            if (!IsReconnecting) return;
            Debug.Log("[Reconnection] Reconexion a la sala exitosa. ActorNumber: " + PhotonNetwork.LocalPlayer.ActorNumber);
            IsReconnecting = false;
            StopRetrying();
            DuelHUD.ShowReconnecting(false, 0, 0);
            OnReconnectionSuccess?.Invoke();
            // El GameManager vuelve a leer el estado desde las Room Properties //
                if (MasterManager.Instance != null && MasterManager.Instance.GameManager != null)
                    MasterManager.Instance.GameManager.OnLocalRejoined();
        }

        public override void OnJoinRoomFailed(short returnCode, string message)
        {
            if (!IsReconnecting) return;
            Debug.LogError($"[Reconnection] Fallo el reingreso a la sala: {message} ({returnCode})");
            // La sala ya no existe (vencio el PlayerTtl o se cerro): no tiene sentido seguir //
                if (returnCode == ErrorCode.GameDoesNotExist)
                {
                    GiveUp("La partida ya no existe.");
                    return;
                }
            ScheduleRetry();
        }
    #endregion Callbacks Photon

    #region    Reintentos
        // Solo vale la pena reintentar cortes "de red", no errores de configuracion //
        private static bool IsTransient(DisconnectCause cause)
        {
            switch (cause)
            {
                case DisconnectCause.ClientTimeout:
                case DisconnectCause.ServerTimeout:
                case DisconnectCause.Exception:
                case DisconnectCause.ExceptionOnConnect:
                case DisconnectCause.DisconnectByServerReasonUnknown:
                case DisconnectCause.DnsExceptionOnConnect:
                case DisconnectCause.DisconnectByServerLogic:
                    return true;
                default:
                    return false;
            }
        }

        public void AttemptReconnect()
        {
            if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom) return;
            // Camino rapido: reusa token y vuelve a la misma sala //
                if (PhotonNetwork.ReconnectAndRejoin()) return;
            // Camino lento: reconectar al Master y despues RejoinRoom en OnConnectedToMaster //
                if (!PhotonNetwork.Reconnect())
                    PhotonNetwork.ConnectUsingSettings();
        }

        private void ScheduleRetry()
        {
            if (_retryRoutine != null) return;
            _retryRoutine = StartCoroutine(RetryRoutine());
        }

        private IEnumerator RetryRoutine()
        {
            float delay = _firstRetryDelay;
            while (IsReconnecting)
            {
                if (_attempt >= _maxAttempts)
                {
                    _retryRoutine = null;
                    GiveUp("No se pudo recuperar la conexion.");
                    yield break;
                }
                yield return new WaitForSecondsRealtime(delay);
                if (!IsReconnecting) break;
                // Esperar a que el peer termine de desconectar antes de reintentar //
                    if (PhotonNetwork.NetworkingClient.LoadBalancingPeer.PeerState != ExitGames.Client.Photon.PeerStateValue.Disconnected)
                        continue;
                _attempt++;
                Debug.Log($"[Reconnection] Intento {_attempt}/{_maxAttempts}");
                DuelHUD.ShowReconnecting(true, _attempt, _maxAttempts);
                OnReconnectionAttempt?.Invoke(_attempt, _maxAttempts);
                AttemptReconnect();
                delay = Mathf.Min(delay * 2f, _maxRetryDelay);
            }
            _retryRoutine = null;
        }

        private IEnumerator ReconnectToMasterRoutine()
        {
            yield return new WaitForSecondsRealtime(1f);
            if (!PhotonNetwork.IsConnected && !IsManualLeave) PhotonNetwork.ConnectUsingSettings();
        }

        private void StopRetrying()
        {
            if (_retryRoutine != null) { StopCoroutine(_retryRoutine); _retryRoutine = null; }
        }

        private void GiveUp(string reason)
        {
            IsReconnecting = false;
            StopRetrying();
            DuelHUD.ShowReconnecting(false, 0, 0);
            OnReconnectionFailed?.Invoke();
            _cachedRoomName = null;
            if (MasterManager.Instance != null && MasterManager.Instance.NetworkManager != null)
                MasterManager.Instance.NetworkManager.ForceReturnToTitle(reason);
            // Volver a conectar al Master para poder jugar otra partida //
                ClearManualLeave();
                if (!PhotonNetwork.IsConnected) PhotonNetwork.ConnectUsingSettings();
        }
    #endregion Reintentos
}
