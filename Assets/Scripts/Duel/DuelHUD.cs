using System.Collections;
using Photon.Pun;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// HUD del duelo. Es el prefab Resources/CowboyUI/DuelHUD (lo genera el menu Cowboy Project ->  //
// Generar prefabs de UI y se puede editar en Unity). Muestra: fase + cuenta regresiva sincronizada, vidas, //
// balas y bocinas de cada jugador con su nickname, avisos ("¡Aturdido!", "Fallaste"...), //
// y el estado de reconexion / pausa. //
public class DuelHUD : MonoBehaviour
{
    #region    Instancia
        private static DuelHUD _instance;
        public static DuelHUD Instance
        {
            get
            {
                if (_instance != null) return _instance;
                // Prefab de UI (Resources/CowboyUI/DuelHUD) //
                    GameObject root = CowboyUI.Spawn(CowboyUI.DuelHUD);
                    if (root != null) _instance = root.GetComponent<DuelHUD>();
                // Respaldo si todavia no se generaron los prefabs //
                    if (_instance == null)
                    {
                        if (root != null) Destroy(root);
                        _instance = CowboyUI.Keep(BuildPrefabRoot()).GetComponent<DuelHUD>();
                    }
                return _instance;
            }
        }
        // Arma la jerarquia del HUD. La usa el generador de prefabs (y el respaldo) //
        public static GameObject BuildPrefabRoot()
        {
            GameObject root = new GameObject(CowboyUI.DuelHUD);
            root.AddComponent<DuelHUD>().Build();
            return root;
        }
        public static bool Exists => _instance != null;
    #endregion Instancia

    #region    Referencias UI (guardadas en el prefab)
        [SerializeField] private Canvas _canvas;
        [SerializeField] private GameObject _gameplayRoot;
        [SerializeField] private TMP_Text _phaseLabel;
        [SerializeField] private TMP_Text _timerLabel;
        [SerializeField] private TMP_Text _myLabel;
        [SerializeField] private TMP_Text _enemyLabel;
        [SerializeField] private TMP_Text _toastLabel;
        [SerializeField] private TMP_Text _hintLabel;
        [SerializeField] private TMP_Text _weatherLabel;
        [SerializeField] private TMP_Text _scoreLabel;
        [SerializeField] private TMP_Text _bannerLabel;
        [SerializeField] private Image _bannerBack;
        [SerializeField] private WeatherFX _weatherFX;
        public WeatherFX Weather => _weatherFX;
        [SerializeField] private Image _overlay;
        [SerializeField] private GameObject _reconnectPanel;
        [SerializeField] private TMP_Text _reconnectLabel;
        private Coroutine _toastRoutine;
        private Coroutine _flashRoutine;
    #endregion Referencias UI

    private static readonly Color ColPrep   = new Color(0.95f, 0.80f, 0.35f);
    private static readonly Color ColAction = new Color(1.00f, 0.38f, 0.30f);
    private static readonly Color ColInfo   = new Color(0.92f, 0.92f, 0.90f);

    #region    API
        public void SetVisible(bool visible)
        {
            if (_gameplayRoot != null) _gameplayRoot.SetActive(visible);
        }

        public void Toast(string text, float seconds = 1.6f)
        {
            if (_toastRoutine != null) StopCoroutine(_toastRoutine);
            _toastRoutine = StartCoroutine(ToastRoutine(text, seconds));
        }

        public void FlashDamage()
        {
            if (_flashRoutine != null) StopCoroutine(_flashRoutine);
            _flashRoutine = StartCoroutine(FlashRoutine());
        }

        public void SetWeather(string text)
        {
            if (_weatherLabel != null) _weatherLabel.text = text ?? "";
        }

        // Llamado desde PhotonSeamlessReconnection //
        public static void ShowReconnecting(bool show, int attempt, int max)
        {
            if (!show && !Exists) return;
            DuelHUD hud = Instance;
            hud._reconnectPanel.SetActive(show);
            if (show)
                hud._reconnectLabel.text = attempt <= 0
                    ? Loc.Get("HudReconectando", "Se corto la conexion...\nReconectando")
                    : Loc.Get("HudReconectandoIntento", "Se corto la conexion...\nReconectando (intento {0}/{1})", attempt, max);
        }
    #endregion API

    #region    Refresco por frame
        // Contorno negro de los textos: se pone al arrancar (en el prefab quedaria como material suelto) //
        private void Start()
        {
            foreach (TMP_Text t in GetComponentsInChildren<TMP_Text>(true))
            {
                t.outlineWidth = 0.2f;
                t.outlineColor = new Color32(0, 0, 0, 200);
            }
        }

        private void Update()
        {
            RefreshBanner();
            if (SceneManager.GetActiveScene().buildIndex != 1 || !PhotonNetwork.InRoom)
            {
                if (_gameplayRoot.activeSelf) _gameplayRoot.SetActive(false);
                return;
            }
            if (!_gameplayRoot.activeSelf) _gameplayRoot.SetActive(true);
            Refresh();
        }

        private void Refresh()
        {
            DuelPhase phase = DuelState.CurrentPhase;
            int me = DuelState.LocalActor;
            int enemy = DuelState.OpponentOf(me);
            float left = DuelState.PhaseTimeLeft;

            // Fase y reloj //
                switch (phase)
                {
                    case DuelPhase.Waiting:
                        SetPhase(Loc.Get("HudEsperando", "Esperando al rival..."), "", ColInfo);
                        break;
                    case DuelPhase.Intro:
                        SetPhase(Loc.Get("HudDuelo", "¡A duelo!"), Mathf.CeilToInt(left).ToString(), ColPrep);
                        break;
                    case DuelPhase.Preparation:
                        SetPhase(Loc.Get("HudPreparacion", "PREPARACIÓN - Ronda {0}", DuelState.CurrentRound), left.ToString("0.0"), ColPrep);
                        break;
                    case DuelPhase.Action:
                        SetPhase(Loc.Get("HudAccion", "¡DESENFUNDÁ!"), left.ToString("0.0"), ColAction);
                        break;
                    case DuelPhase.Paused:
                        int who = DuelState.Get(DuelState.PausedActor, 0);
                        double until = DuelState.Get(DuelState.PausedUntil, 0d);
                        float wait = (float)System.Math.Max(0d, until - PhotonNetwork.Time);
                        SetPhase(Loc.Get("HudPausa", "PAUSA - {0} se desconectó", DuelState.NickOf(who)),
                                 Loc.Get("HudPausaEspera", "esperando {0}s", Mathf.CeilToInt(wait)), ColInfo);
                        break;
                    case DuelPhase.Ended:
                        SetPhase(Loc.Get("HudFin", "Fin del duelo"), "", ColInfo);
                        break;
                }

            // Jugadores //
                _myLabel.text = PlayerLine(me, true);
                _enemyLabel.text = enemy != 0 ? PlayerLine(enemy, false) : "";
            // Marcador de la sala (revanchas) //
                _scoreLabel.text = enemy != 0
                    ? Loc.Get("HudMarcador", "Marcador  {0} {1} - {2} {3}", DuelState.NickOf(me), DuelState.Get(DuelState.Score(me), 0), DuelState.Get(DuelState.Score(enemy), 0), DuelState.NickOf(enemy))
                    : "";

            // Ayuda contextual: DESACTIVADA. Los controles ya estan en el recuadro gris de la derecha //
            // (y el aturdido se ve en la linea de cada jugador). El label queda oculto abajo al centro //
                if (_hintLabel != null && _hintLabel.gameObject.activeSelf) _hintLabel.gameObject.SetActive(false);
        }

        private string PlayerLine(int actor, bool mine)
        {
            int hp = DuelState.Get(DuelState.Hp(actor), DuelConfig.MaxHealth);
            int ammo = DuelState.Get(DuelState.Ammo(actor), DuelConfig.MaxAmmo);
            int horn = DuelState.Get(DuelState.Horn(actor), DuelConfig.HornCharges);
            // Barras con caracteres ASCII: la fuente por defecto de TMP no siempre trae el corazon //
            string hearts = Loc.Get("HudVida", "Vida") + " [" + new string('#', Mathf.Max(0, hp)) + new string('-', Mathf.Max(0, DuelConfig.MaxHealth - hp)) + "]";
            string who = mine ? Loc.Get("HudVos", "VOS") : Loc.Get("HudRival", "RIVAL");
            string stun = DuelState.IsStunned(actor) ? "  <color=#9fd3ff>[" + Loc.Get("HudStun", "aturdido") + "]</color>" : "";
            bool inactive = PhotonNetwork.CurrentRoom != null && PhotonNetwork.CurrentRoom.Players.TryGetValue(actor, out Photon.Realtime.Player p) && p.IsInactive;
            string off = inactive ? "  <color=#ff8080>[" + Loc.Get("HudDesconectado", "desconectado") + "]</color>" : "";
            string nickColor = ColorUtility.ToHtmlStringRGB(CharacterColorService.ColorOf(actor));
            return $"<b>{who}: <color=#{nickColor}>{DuelState.NickOf(actor)}</color></b>{stun}{off}\n<color=#ff6b6b>{hearts}</color>   " +
                   Loc.Get("HudBalas", "Balas {0}/{1}", ammo, DuelConfig.MaxAmmo) + "   " +
                   Loc.Get("HudBocinas", "Bocina x{0}", horn);
        }

        // Banner de evento de Live-Ops: visible en menus y en partida //
        private void RefreshBanner()
        {
            bool show = LiveOpsManager.EventEnabled && !string.IsNullOrEmpty(LiveOpsManager.EventText);
            if (_bannerBack.gameObject.activeSelf != show) _bannerBack.gameObject.SetActive(show);
            if (!show) return;
            _bannerLabel.text = LiveOpsManager.EventText;
            Color c = LiveOpsManager.EventColor;
            _bannerBack.color = new Color(c.r * 0.35f, c.g * 0.35f, c.b * 0.35f, 0.85f);
            _bannerLabel.color = Color.Lerp(c, Color.white, 0.25f + 0.25f * Mathf.Sin(Time.unscaledTime * 3f));
        }

        private void SetPhase(string text, string timer, Color color)
        {
            _phaseLabel.text = text;
            _phaseLabel.color = color;
            _timerLabel.text = timer;
            _timerLabel.color = color;
        }
    #endregion Refresco por frame

    #region    Rutinas
        private IEnumerator ToastRoutine(string text, float seconds)
        {
            _toastLabel.text = text;
            _toastLabel.gameObject.SetActive(true);
            yield return new WaitForSecondsRealtime(seconds);
            _toastLabel.gameObject.SetActive(false);
            _toastRoutine = null;
        }

        private IEnumerator FlashRoutine()
        {
            float t = 0f;
            while (t < 0.35f)
            {
                t += Time.unscaledDeltaTime;
                _overlay.color = new Color(0.8f, 0f, 0f, Mathf.Lerp(0.45f, 0f, t / 0.35f));
                yield return null;
            }
            _overlay.color = Color.clear;
            _flashRoutine = null;
        }
    #endregion Rutinas

    #region    Construccion
        private void Build()
        {
            GameObject canvasGO = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGO.transform.SetParent(transform, false);
            _canvas = canvasGO.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 30000; // Arriba del HUD del prefab, abajo de GameResultScreen //
            CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _overlay = CreateImage(canvasGO.transform, "DamageFlash");
            Stretch(_overlay.rectTransform);
            _overlay.color = Color.clear;

            _gameplayRoot = new GameObject("Gameplay", typeof(RectTransform));
            _gameplayRoot.transform.SetParent(canvasGO.transform, false);
            Stretch((RectTransform)_gameplayRoot.transform);

            // Lluvia / nieve (lo maneja Climate segun la API del clima) - va primero para quedar detras //
                GameObject fxGO = new GameObject("WeatherFX", typeof(RectTransform));
                fxGO.transform.SetParent(_gameplayRoot.transform, false);
                Stretch((RectTransform)fxGO.transform);
                _weatherFX = fxGO.AddComponent<WeatherFX>();

            _phaseLabel   = CreateLabel(_gameplayRoot.transform, "Phase", 46, TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(1200f, 60f));
            _timerLabel   = CreateLabel(_gameplayRoot.transform, "Timer", 72, TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(0f, -95f), new Vector2(600f, 90f));
            _myLabel      = CreateLabel(_gameplayRoot.transform, "Me", 30, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(40f, -30f), new Vector2(700f, 110f), new Vector2(0f, 1f));
            _enemyLabel   = CreateLabel(_gameplayRoot.transform, "Enemy", 30, TextAlignmentOptions.TopRight, new Vector2(1f, 1f), new Vector2(-40f, -30f), new Vector2(700f, 110f), new Vector2(1f, 1f));
            _toastLabel   = CreateLabel(_gameplayRoot.transform, "Toast", 54, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0f, 160f), new Vector2(1400f, 80f));
            _hintLabel    = CreateLabel(_gameplayRoot.transform, "Hint", 26, TextAlignmentOptions.Center, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(1600f, 40f), new Vector2(0.5f, 0f));
            // Clima de la API: arriba a la derecha, debajo de los datos del rival //
            _weatherLabel = CreateLabel(_gameplayRoot.transform, "Weather", 24, TextAlignmentOptions.TopRight, new Vector2(1f, 1f), new Vector2(-40f, -145f), new Vector2(900f, 36f), new Vector2(1f, 1f));
            _scoreLabel   = CreateLabel(_gameplayRoot.transform, "Score", 28, TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(1200f, 40f));
            _toastLabel.fontStyle = FontStyles.Bold;

            // Banner de evento (Live-Ops) //
                _bannerBack = CreateImage(canvasGO.transform, "EventBanner");
                RectTransform bRect = _bannerBack.rectTransform;
                bRect.anchorMin = new Vector2(0.5f, 0f); bRect.anchorMax = new Vector2(0.5f, 0f);
                bRect.pivot = new Vector2(0.5f, 0f);
                bRect.anchoredPosition = new Vector2(0f, 90f);
                bRect.sizeDelta = new Vector2(1100f, 56f);
                _bannerLabel = CreateLabel(_bannerBack.transform, "Text", 32, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1080f, 56f), new Vector2(0.5f, 0.5f));
                _bannerLabel.fontStyle = FontStyles.Bold;
                _bannerBack.gameObject.SetActive(false);
            _toastLabel.gameObject.SetActive(false);

            // Panel de reconexion (por encima de todo) //
                _reconnectPanel = new GameObject("Reconnect", typeof(RectTransform));
                _reconnectPanel.transform.SetParent(canvasGO.transform, false);
                Stretch((RectTransform)_reconnectPanel.transform);
                Image back = CreateImage(_reconnectPanel.transform, "Back");
                Stretch(back.rectTransform);
                back.color = new Color(0f, 0f, 0f, 0.75f);
                _reconnectLabel = CreateLabel(_reconnectPanel.transform, "Text", 48, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1400f, 200f));
                _reconnectPanel.SetActive(false);

            _gameplayRoot.SetActive(false);
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static Image CreateImage(Transform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.raycastTarget = false;
            return img;
        }

        private static TMP_Text CreateLabel(Transform parent, string name, int size, TextAlignmentOptions align, Vector2 anchor, Vector2 pos, Vector2 sizeDelta, Vector2? pivot = null)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            TMP_FontAsset font = null;
            try { font = TMP_Settings.defaultFontAsset; } catch { }
            if (font == null) font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            if (font != null) tmp.font = font;
            tmp.fontSize = size;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            tmp.richText = true;
            tmp.color = ColInfo;
            RectTransform rect = tmp.rectTransform;
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot ?? new Vector2(0.5f, 1f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = sizeDelta;
            return tmp;
        }
    #endregion Construccion
}
