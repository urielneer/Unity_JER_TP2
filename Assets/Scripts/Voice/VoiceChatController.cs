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

    [Header(" Efecto: rival escondido")]
    [Tooltip("Frecuencia de corte cuando el que habla esta escondido (suena 'apagado', detras del heno)")]
    [SerializeField] private float _hiddenCutoff = 900f;
    [SerializeField] private float _hiddenVolume = 0.55f;
    [SerializeField] private float _effectSpeed = 8f;
    private float _currentCutoff = 22000f;
    private float _currentVolume = 1f;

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
        ApplyHiddenEffect();
        bool wantTalk = PhotonNetwork.InRoom && Keyboard.current != null && Keyboard.current[_pushToTalkKey].isPressed;
        if (wantTalk != _transmitting) SetTransmitEnabled(wantTalk);
    }

    // Si el rival esta escondido, su voz suena filtrada (pasa-bajos) y mas baja. //
    // Si YO estoy escondido, tambien escucho todo un poco apagado. //
    // La posicion del rival ya esta sincronizada por RPC (EnemyCharacter.LocationIndex), //
    // asi que el efecto no necesita mensajes de red extra. //
    private void ApplyHiddenEffect()
    {
        bool enemyHidden = false, meHidden = false;
        if (MasterManager.Instance != null && MasterManager.Instance.CharacterManager != null)
        {
            if (MasterManager.Instance.CharacterManager.EnemyPlayer is EnemyCharacter enemy) enemyHidden = enemy.LocationIndex == LocationHistory.HiddenIndex;
            if (MasterManager.Instance.CharacterManager.OwnPlayer is PlayerCharacter own) meHidden = own.LocationIndex == LocationHistory.HiddenIndex;
        }
        float targetCutoff = enemyHidden ? _hiddenCutoff : meHidden ? _hiddenCutoff * 2.5f : 22000f;
        float targetVolume = enemyHidden ? _hiddenVolume : 1f;
        _currentCutoff = Mathf.Lerp(_currentCutoff, targetCutoff, Time.deltaTime * _effectSpeed);
        _currentVolume = Mathf.Lerp(_currentVolume, targetVolume, Time.deltaTime * _effectSpeed);
        if (_voiceClient == null) return;
        // Los Speakers que crea Photon por cada voz remota cuelgan del objeto de voz //
            foreach (Speaker speaker in _voiceClient.GetComponentsInChildren<Speaker>(true))
            {
                if (speaker.gameObject == _speakerTemplate) continue;
                AudioLowPassFilter filter = speaker.GetComponent<AudioLowPassFilter>();
                if (filter == null) filter = speaker.gameObject.AddComponent<AudioLowPassFilter>();
                filter.cutoffFrequency = _currentCutoff;
                AudioSource source = speaker.GetComponent<AudioSource>();
                if (source != null) source.volume = _currentVolume;
            }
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
        if (_available && _currentCutoff < 5000f) text += "  <color=#c8a060>(voz apagada: escondido)</color>";
        GUI.Label(new Rect(Screen.width - 260, Screen.height - 24, 250, 22), text, new GUIStyle(GUI.skin.label) { richText = true, alignment = TextAnchor.MiddleRight });
    }
}
