using Photon.Pun;
using Photon.Voice.PUN;
using Photon.Voice.Unity;
using UnityEngine;
using UnityEngine.InputSystem;

// ============================================================================================ //
//  Photon Voice - chat de voz "push to talk" (mantener V)                                      //
// ============================================================================================ //
//  - Se arma todo por codigo: PunVoiceClient + Recorder (microfono) + un "molde" de Speaker    //
//    que Photon clona por cada voz remota. No hace falta cablear nada en el Inspector.         //
//  - PunVoiceClient sigue automaticamente a PUN: cuando entramos a una sala de juego, entra a  //
//    la sala de voz con el mismo nombre (+ sufijo). Al salir, sale.                             //
//  - Necesita el "App Id Voice" en PhotonServerSettings (es otra app en el dashboard de Photon) //
//    Si esta vacio, la voz se desactiva sola y el juego sigue normal.                          //
// ============================================================================================ //
public class VoiceChatController : MonoBehaviour, IVoiceChatService
{
    public static VoiceChatController Instance { get; private set; }

    [SerializeField] private Key _pushToTalkKey = Key.V;

    private Recorder _recorder;
    private PunVoiceClient _voiceClient;
    private GameObject _speakerTemplate;
    private bool _available;
    private bool _transmitting;
    private bool _pending;

    public bool IsAvailable => _available;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;

        string appIdVoice = PhotonNetwork.PhotonServerSettings != null ? PhotonNetwork.PhotonServerSettings.AppSettings.AppIdVoice : null;
        if (string.IsNullOrEmpty(appIdVoice))
        {
            Debug.LogWarning("[Voice] PhotonServerSettings -> App Id Voice vacio. Chat de voz desactivado.");
            return;
        }

        // Objeto de voz persistente //
            GameObject root = new GameObject("VoiceChat");
            DontDestroyOnLoad(root);
            _recorder = root.AddComponent<Recorder>();
            _recorder.TransmitEnabled = false;     // push to talk //
            _recorder.RecordWhenJoined = true;
            _recorder.VoiceDetection = false;
        // Molde de Speaker (AudioSource 2D) que Photon clona por cada jugador que habla //
            _speakerTemplate = new GameObject("SpeakerTemplate");
            _speakerTemplate.transform.SetParent(root.transform, false);
            AudioSource source = _speakerTemplate.AddComponent<AudioSource>();
            source.spatialBlend = 0f;
            source.playOnAwake = false;
            _speakerTemplate.AddComponent<Speaker>();
        // Cliente de voz: usar uno existente si alguien lo puso en la escena //
            _voiceClient = FindFirstObjectByType<PunVoiceClient>();
            if (_voiceClient == null) _voiceClient = root.AddComponent<PunVoiceClient>();
            _voiceClient.SpeakerPrefab = _speakerTemplate;
        _pending = true;
        _available = true;
    }

    private void Update()
    {
        if (!_available) return;
        // El Recorder se registra un frame despues (PunVoiceClient tiene que haber hecho su Start) //
            if (_pending && _voiceClient != null)
            {
                _voiceClient.PrimaryRecorder = _recorder;
                _voiceClient.AddRecorder(_recorder);
                _pending = false;
            }
        bool wantTalk = PhotonNetwork.InRoom && Keyboard.current != null && Keyboard.current[_pushToTalkKey].isPressed;
        if (wantTalk != _transmitting) SetTransmitEnabled(wantTalk);
    }

    public void SetTransmitEnabled(bool isEnabled)
    {
        _transmitting = isEnabled;
        if (_recorder != null) _recorder.TransmitEnabled = isEnabled;
    }

    public bool IsTransmitting() => _recorder != null && _recorder.TransmitEnabled;

    private void OnGUI()
    {
        if (!PhotonNetwork.InRoom) return;
        string text = !_available ? "Voz: sin App Id"
                    : _transmitting ? "<color=#7CFC00>[MIC] Hablando...</color>"
                    : "Mantené V para hablar";
        GUI.Label(new Rect(Screen.width - 260, Screen.height - 24, 250, 22), text, new GUIStyle(GUI.skin.label) { richText = true, alignment = TextAnchor.MiddleRight });
    }
}
