using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

#region    "using" Script Clarification
    using Hashtable = ExitGames.Client.Photon.Hashtable;
#endregion "using" Script Clarification

// ============================================================================================ //
//  GAME MANAGER - Loop del duelo (Master-autoritativo)                                         //
// ============================================================================================ //
//  Quien decide que:                                                                           //
//   - El MASTER CLIENT es el arbitro: avanza las fases, valida cada accion y resuelve los      //
//     disparos. Ningun cliente se saca vida a si mismo ni al otro por su cuenta.               //
//   - Los CLIENTES predicen localmente lo visual (animacion de disparo, moverse) para que se   //
//     sienta instantaneo, y mandan una "solicitud" al Master con el tiempo de red del evento.  //
//                                                                                              //
//  Sincronizacion:                                                                             //
//   - Estado persistente (fase, vidas, balas, bocinas, power-up, ganador) => Room Properties.  //
//     Llega solo a quien reconecta y lo hereda un nuevo Master si el actual se cae.            //
//   - Eventos puntuales (resultado de un disparo, bocinazo, recarga) => RPCs.                  //
//   - Reloj => PhotonNetwork.Time. Cada fase guarda su tiempo de inicio; todos calculan el     //
//     tiempo restante con el mismo reloj, asi la cuenta regresiva es igual en las 2 pantallas. //
//                                                                                              //
//  Lag compensation (ver LagCompensation.cs):                                                  //
//   - Cada disparo viaja con su PhotonNetwork.Time y el ping del tirador.                       //
//   - El Master "rebobina" la posicion del blanco ~ping/2 para juzgar lo que el tirador VIO.   //
//   - Los disparos se resuelven tras un buffer corto ordenados por tiempo: si los dos           //
//     disparan casi juntos, gana el que disparo PRIMERO (evento sincronizado).                 //
// ============================================================================================ //
public class GameManager : BaseManager<GameManager>
{
    #region    Variables
        [Header(" Manager Settings")]
            [SerializeField] private float _respawnCooldown;
            float IO_Flt_RespawnCooldown;
            public float RespawnCooldown => IO_Flt_RespawnCooldown;
        [Header(" UI Settings (opcional)")]
            [SerializeField] private TextMeshProUGUI _timerText;
            [SerializeField] private Image _image;
        [Header(" Power-Up (opcional: si queda vacio se busca en la escena)")]
            [SerializeField] private PowerUp _powerUp;
            [SerializeField] private Transform[] _powerUpSlots;

        // Compatibilidad con codigo viejo //
            public bool Bool_CanShoot => DuelState.CurrentPhase == DuelPhase.Action;

        #region    Estado local (todos los clientes)
            private int R_Int_LastPhaseId = -1;
            private DuelPhase R_E_LastPhase = DuelPhase.Waiting;
            private int R_Int_UsedActionPhaseId = -1;
            private bool R_Bool_InGameSent = false;
            public bool UsedActionThisPhase => R_Int_UsedActionPhaseId == DuelState.CurrentPhaseId;
        #endregion Estado local

        #region    Estado del Master (solo vale en el Master Client)
            private class PendingShot
            {
                public int Shooter;
                public double Time;
                public int Kind;     // 0 nada / 1 rival / 2 power-up //
                public int PowerUpId;
                public int SeenIndex;
                public int PingMs;
            }
            // Copia de trabajo de lo que el Master escribio. SetCustomProperties es asincronico //
            // (el valor local se actualiza cuando vuelve del servidor), asi que el Master lee primero de aca //
            private readonly Dictionary<object, object> M_Dic_Cache = new Dictionary<object, object>();
            private readonly Dictionary<int, LocationHistory> M_Dic_History = new Dictionary<int, LocationHistory>();
            private readonly Dictionary<int, int> M_Dic_ActionUsedInPhase = new Dictionary<int, int>();
            private readonly Dictionary<int, double> M_Dic_HitTime = new Dictionary<int, double>();
            private readonly List<PendingShot> M_Lst_Pending = new List<PendingShot>();
            private int M_Int_ActionPhaseId = -1;
            private double M_Dbl_ActionStart, M_Dbl_ActionEnd;
            private bool M_Bool_WeatherRequested = false;
        #endregion Estado del Master

        private const int StartLocation = 2; // Arriba al medio (ver PlayerCharacter) //
    #endregion Variables

    #region    Methods
        #region    Unity Methods
            protected override void Awake()
            {
                // Singleton Operations //
                    base.Awake();
                    if (_instance != this) return;
                // Variables //
                    IO_Flt_RespawnCooldown = _respawnCooldown;
                // Servicios que se arman por codigo (no necesitan Inspector) //
                    EnsureService<NetworkDebugPanel>();
                    EnsureService<LiveOpsManager>();
                    EnsureService<WeatherService>();
                    EnsureService<VoiceChatController>();
                    _ = DuelHUD.Instance;
            }
            private void EnsureService<T>() where T : Component
            {
                if (FindFirstObjectByType<T>() == null) gameObject.AddComponent<T>();
            }
            private void Update()
            {
                if (SceneManager.GetActiveScene().buildIndex != 1) return;
                if (!PhotonNetwork.InRoom) return;
                LocalTick();
                if (PhotonNetwork.IsMasterClient) MasterTick();
            }
        #endregion Unity Methods

        #region    Override Methods
            #pragma warning disable CS1998
            public async override void OnStartUp()
            #pragma warning restore CS1998
            {
                // Resume Base //
                    base.OnStartUp();
                // Scene dependant Behaviour //
                    switch (SceneManager.GetActiveScene().buildIndex)
                    {
                        case 0:
                            SetLocalInGame(false);
                        break;
                        case 1: // Level //
                            MasterManager.Instance.MenuManager.OpenMenu("HUD");
                            R_Int_LastPhaseId = -1;
                            SetLocalInGame(true);
                            if (PhotonNetwork.InRoom) DuelConfig.ApplyFromRoom(PhotonNetwork.CurrentRoom.CustomProperties);
                        break;
                    }
            }
            public override void OnFixedUpdate(float Flt_FixedDT)
            {
                // Resume Base //
                    base.OnFixedUpdate(Flt_FixedDT);
                // Scene dependant Behaviour //
                    if (SceneManager.GetActiveScene().buildIndex == 0)
                        MasterManager.Instance.InputManager.DisableInputPlayerActions();
            }
        #endregion Override Methods

        #region    ===== CLIENTE: lo que corre en todas las maquinas =====
            #region    Tick local
                private void LocalTick()
                {
                    // Avisar que cargamos la escena (por si el primer intento fue antes de entrar a la sala) //
                        if (!R_Bool_InGameSent) SetLocalInGame(true);
                    // Detectar cambio de fase //
                        int Int_PhaseId = DuelState.CurrentPhaseId;
                        if (Int_PhaseId != R_Int_LastPhaseId)
                        {
                            DuelPhase E_New = DuelState.CurrentPhase;
                            OnPhaseChanged(R_E_LastPhase, E_New, R_Int_LastPhaseId == -1);
                            R_E_LastPhase = E_New;
                            R_Int_LastPhaseId = Int_PhaseId;
                        }
                    // Seguro contra trabas del jugador local //
                        if (OwnPlayer != null) OwnPlayer.Watchdog(Time.deltaTime);
                        if (EnemyPlayer != null) EnemyPlayer.Watchdog(Time.deltaTime);
                    // Timer del prefab HUD (si esta cableado) //
                        if (_timerText != null) _timerText.text = Mathf.CeilToInt(DuelState.PhaseTimeLeft).ToString("D2");
                }

                private void OnPhaseChanged(DuelPhase E_Old, DuelPhase E_New, bool Bool_FirstRead)
                {
                    PlayerCharacter Ctm_PC_Own = OwnPlayer;
                    if (Ctm_PC_Own != null) Ctm_PC_Own.SetShootoutTime(E_New == DuelPhase.Action);
                    DuelHUD Ctm_DH_Hud = DuelHUD.Instance;
                    switch (E_New)
                    {
                        case DuelPhase.Intro:
                            // Partida nueva (primera o revancha): resetear personajes y pantallas //
                                GameResultScreen.Hide();
                                ResetCharactersForNewMatch();
                                Ctm_DH_Hud.Toast(Loc.Get("HudToastDuelo", "¡A duelo!"), 1.5f);
                                MasterManager.Instance.InputManager.EnableInputPlayerActions();
                        break;
                        case DuelPhase.Preparation:
                            if (!Bool_FirstRead) Ctm_DH_Hud.Toast(Loc.Get("HudToastPrep", "¡Movete!"), 0.9f);
                        break;
                        case DuelPhase.Action:
                            if (!Bool_FirstRead) Ctm_DH_Hud.Toast(Loc.Get("HudToastAccion", "¡FUEGO!"), 0.9f);
                        break;
                        case DuelPhase.Paused:
                            Ctm_DH_Hud.Toast(Loc.Get("HudToastPausa", "Partida en pausa"), 1.5f);
                        break;
                        case DuelPhase.Ended:
                            ShowEndScreen();
                        break;
                    }
                }

                private void ShowEndScreen()
                {
                    int Int_Winner = DuelState.Get(DuelState.Winner, 0);
                    int Int_Reason = DuelState.Get(DuelState.WinReason, 0);
                    bool Bool_IWon = Int_Winner == DuelState.LocalActor;
                    string Str_Reason = Int_Reason == 1
                        ? (Bool_IWon ? Loc.Get("FinAbandonoGanaste", "{0} abandonó el duelo.", DuelState.NickOf(DuelState.OpponentOf(Int_Winner)))
                                     : Loc.Get("FinAbandonoPerdiste", "Abandonaste el duelo."))
                        : (Bool_IWon ? Loc.Get("FinGanaste", "Le ganaste a {0}. ¡El pueblo es tuyo!", DuelState.NickOf(DuelState.OpponentOf(Int_Winner)))
                                     : Loc.Get("FinPerdiste", "{0} fue más rápido.", DuelState.NickOf(Int_Winner)));
                    double Dbl_RestartAt = DuelState.Get(DuelState.RestartAt, 0d);
                    float Flt_Restart = (float)System.Math.Max(1d, Dbl_RestartAt - PhotonNetwork.Time);
                    GameResultScreen.Show(Bool_IWon, Str_Reason, Flt_Restart);
                    // Guardar estadisticas locales //
                        PlayerStats.RegisterMatch(Bool_IWon);
                }

                private void ResetCharactersForNewMatch()
                {
                    R_Int_UsedActionPhaseId = -1;
                    if (OwnPlayer != null) OwnPlayer.ResetForNewMatch();
                    if (EnemyPlayer != null) EnemyPlayer.ResetForNewMatch();
                    if (_powerUp == null) _powerUp = FindFirstObjectByType<PowerUp>(FindObjectsInactive.Include);
                    if (_powerUp != null) _powerUp.Hide();
                }

                private void SetLocalInGame(bool Bool_Value)
                {
                    if (!PhotonNetwork.InRoom || PhotonNetwork.LocalPlayer == null) { R_Bool_InGameSent = false; return; }
                    PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { { DuelState.PlayerInGame, Bool_Value } });
                    R_Bool_InGameSent = Bool_Value;
                }
            #endregion Tick local

            #region    Reglas consultadas por el jugador local (prediccion)
                private PlayerCharacter OwnPlayer => MasterManager.Instance != null && MasterManager.Instance.CharacterManager != null ? MasterManager.Instance.CharacterManager.OwnPlayer as PlayerCharacter : null;
                private EnemyCharacter EnemyPlayer => MasterManager.Instance != null && MasterManager.Instance.CharacterManager != null ? MasterManager.Instance.CharacterManager.EnemyPlayer as EnemyCharacter : null;
                private bool Connected => PhotonNetwork.InRoom && !PhotonSeamlessReconnection.IsReconnecting;

                public bool CanMove()
                {
                    return Connected && DuelState.CurrentPhase == DuelPhase.Preparation && !DuelState.IsStunned(DuelState.LocalActor);
                }
                public bool CanAct()
                {
                    return Connected && DuelState.CurrentPhase == DuelPhase.Action && !UsedActionThisPhase && !DuelState.IsStunned(DuelState.LocalActor);
                }
                public bool CanHorn()
                {
                    DuelPhase E_Phase = DuelState.CurrentPhase;
                    if (!Connected || DuelState.IsStunned(DuelState.LocalActor)) return false;
                    if (DuelState.Get(DuelState.Horn(DuelState.LocalActor), 0) <= 0) return false;
                    if (E_Phase == DuelPhase.Preparation) return true;
                    return E_Phase == DuelPhase.Action && !UsedActionThisPhase;
                }
                public int LocalAmmo => DuelState.Get(DuelState.Ammo(DuelState.LocalActor), 0);
                public void MarkActionUsed()
                {
                    if (DuelState.CurrentPhase == DuelPhase.Action) R_Int_UsedActionPhaseId = DuelState.CurrentPhaseId;
                }
            #endregion Reglas consultadas por el jugador local

            #region    Solicitudes al Master
                // Disparo: lo llama Bullet cuando ya sabe a que le pego en MI pantalla //
                public void SubmitShot(int Int_PhaseId, double Dbl_ShotTime, int Int_Kind, int Int_PowerUpId, int Int_SeenIndex)
                {
                    if (!PhotonNetwork.InRoom) return;
                    photonView.RPC(nameof(RPC_ShotClaim), RpcTarget.MasterClient,
                                   Int_PhaseId, Dbl_ShotTime, Int_Kind, Int_PowerUpId, Int_SeenIndex, PhotonNetwork.GetPing());
                }
                public void RequestReload()
                {
                    MarkActionUsed();
                    photonView.RPC(nameof(RPC_ReloadRequest), RpcTarget.MasterClient, DuelState.CurrentPhaseId, PhotonNetwork.Time);
                }
                public void RequestHorn()
                {
                    MarkActionUsed();
                    photonView.RPC(nameof(RPC_HornRequest), RpcTarget.MasterClient, DuelState.CurrentPhaseId, PhotonNetwork.Time);
                }
                // Cada vez que me muevo, el Master guarda donde estoy y cuando (para rebobinar) //
                public void ReportLocation(int Int_OwnIndex)
                {
                    if (!PhotonNetwork.InRoom) return;
                    photonView.RPC(nameof(RPC_LocationReport), RpcTarget.MasterClient, Int_OwnIndex, PhotonNetwork.Time);
                }
            #endregion Solicitudes al Master

            #region    Resultados que manda el Master (RPC a todos)
                [PunRPC]
                private void RPC_ShotResolved(int Int_Shooter, int Int_Victim, int Int_Result, int Int_PowerUpType)
                {
                    int Int_Me = DuelState.LocalActor;
                    ShotResult E_Result = (ShotResult)Int_Result;
                    DuelHUD Ctm_DH_Hud = DuelHUD.Instance;
                    switch (E_Result)
                    {
                        case ShotResult.Hit:
                            if (Int_Victim == Int_Me)
                            {
                                if (OwnPlayer != null) OwnPlayer.ApplyConfirmedDamage();
                                Ctm_DH_Hud.FlashDamage();
                                Ctm_DH_Hud.Toast(Loc.Get("HudTePegaron", "¡Te dieron!"));
                            }
                            else if (Int_Shooter == Int_Me)
                            {
                                if (EnemyPlayer != null) EnemyPlayer.ShowConfirmedDamage();
                                Ctm_DH_Hud.Toast(Loc.Get("HudLePegaste", "¡Le diste!"));
                            }
                        break;
                        case ShotResult.TargetHidden:
                            if (Int_Shooter == Int_Me) Ctm_DH_Hud.Toast(Loc.Get("HudSeCubrio", "Se cubrió antes"));
                            else if (Int_Victim == Int_Me) Ctm_DH_Hud.Toast(Loc.Get("HudTeCubriste", "¡Te cubriste a tiempo!"));
                        break;
                        case ShotResult.ShooterWasHit:
                            if (Int_Shooter == Int_Me) Ctm_DH_Hud.Toast(Loc.Get("HudTeGanaron", "¡Te ganaron de mano!"));
                        break;
                        case ShotResult.PowerUpTaken:
                            if (Int_Shooter == Int_Me) Ctm_DH_Hud.Toast(Int_PowerUpType == 1 ? Loc.Get("HudPUVida", "+1 Vida") : Loc.Get("HudPURecarga", "¡Recarga completa!"));
                            else if (EnemyPlayer != null) EnemyPlayer.ShowAction(Int_PowerUpType == 1 ? EnemyCharacter.ActionHeal : EnemyCharacter.ActionFullReload);
                        break;
                        case ShotResult.PowerUpLost:
                            if (Int_Shooter == Int_Me) Ctm_DH_Hud.Toast(Loc.Get("HudPUPerdido", "El rival lo agarró primero"));
                        break;
                        case ShotResult.Miss:
                            if (Int_Shooter == Int_Me) Ctm_DH_Hud.Toast(Loc.Get("HudFallaste", "Fallaste"), 0.8f);
                        break;
                    }
                }

                [PunRPC]
                private void RPC_ActionRejected(int Int_Reason)
                {
                    DuelHUD.Instance.Toast(Int_Reason == 1 ? Loc.Get("HudSinBalas", "¡Sin balas! Recargá") : Loc.Get("HudRechazado", "Acción fuera de tiempo"), 1f);
                    // Si el Master rechazo una recarga/bocina, devolvemos la prediccion //
                        if (OwnPlayer != null) OwnPlayer.CancelPredictedAction();
                }

                [PunRPC]
                private void RPC_ActionEvent(int Int_Actor, int Int_Action)
                {
                    if (Int_Actor == DuelState.LocalActor)
                    {
                        if (Int_Action == EnemyCharacter.ActionReload) DuelHUD.Instance.Toast(Loc.Get("HudRecargaste", "Recargaste"), 0.8f);
                        return;
                    }
                    if (EnemyPlayer != null) EnemyPlayer.ShowAction(Int_Action);
                }

                [PunRPC]
                private void RPC_HornResolved(int Int_User, int Int_Target, double Dbl_StunUntil)
                {
                    int Int_Me = DuelState.LocalActor;
                    if (Int_Target == Int_Me)
                    {
                        // Me paralizaron: si estaba escondido, el susto me hace salir //
                            if (OwnPlayer != null) OwnPlayer.ApplyStun(Dbl_StunUntil);
                            DuelHUD.Instance.Toast(Loc.Get("HudBocinaRecibida", "¡BOCINAZO! Quedaste aturdido"), 1.4f);
                            if (EnemyPlayer != null) EnemyPlayer.ShowAction(EnemyCharacter.ActionWindhorn);
                    }
                    else if (Int_User == Int_Me)
                    {
                        DuelHUD.Instance.Toast(Loc.Get("HudBocinaUsada", "¡Bocinazo!"), 1f);
                        if (EnemyPlayer != null) EnemyPlayer.ShowAction(EnemyCharacter.ActionStun);
                    }
                }

                // Pedido de resincronizacion: cada uno re-envia su posicion actual //
                [PunRPC]
                private void RPC_Resync()
                {
                    if (OwnPlayer != null) OwnPlayer.BroadcastLocation();
                }
            #endregion Resultados

            #region    Callbacks de red locales
                public override void OnRoomPropertiesUpdate(Hashtable Hsh_Changed)
                {
                    DuelConfig.ApplyFromRoom(Hsh_Changed);
                    // Power-up: mostrar / ocultar //
                        if (Hsh_Changed.ContainsKey(DuelState.PowerUpType) || Hsh_Changed.ContainsKey(DuelState.PowerUpId))
                            RefreshPowerUp();
                }

                private void RefreshPowerUp()
                {
                    if (_powerUp == null) _powerUp = FindFirstObjectByType<PowerUp>(FindObjectsInactive.Include);
                    if (_powerUp == null) return;
                    int Int_Type = DuelState.Get(DuelState.PowerUpType, 0);
                    if (Int_Type == 0 || !DuelConfig.PowerUpsEnabled) { _powerUp.Hide(); return; }
                    int Int_Slot = DuelState.Get(DuelState.PowerUpSlot, 0);
                    // Las posiciones se definen desde la vista del jugador A; el B las ve espejadas //
                        bool Bool_IsA = DuelState.Get(DuelState.PlayerA, 0) == DuelState.LocalActor;
                        Transform Tfm_Slot = null;
                        if (_powerUpSlots != null && _powerUpSlots.Length > 0)
                        {
                            int Int_Index = Mathf.Clamp(Bool_IsA ? Int_Slot : _powerUpSlots.Length - 1 - Int_Slot, 0, _powerUpSlots.Length - 1);
                            Tfm_Slot = _powerUpSlots[Int_Index];
                        }
                    _powerUp.Show(Int_Type, DuelState.Get(DuelState.PowerUpId, 0), Tfm_Slot);
                }

                // Volvi a la sala despues de un corte //
                public void OnLocalRejoined()
                {
                    Debug.Log("[Game Manager] Reingreso: releyendo estado de la sala");
                    R_Int_LastPhaseId = -1; // fuerza OnPhaseChanged con el estado actual //
                    DuelConfig.ApplyFromRoom(PhotonNetwork.CurrentRoom.CustomProperties);
                    SetLocalInGame(true);
                    RefreshPowerUp();
                    photonView.RPC(nameof(RPC_Resync), RpcTarget.All);
                }

                public override void OnMasterClientSwitched(Player PUNPl_NewMaster)
                {
                    Debug.Log("[Game Manager] Nuevo Master: " + PUNPl_NewMaster.NickName);
                    if (!PhotonNetwork.IsMasterClient) return;
                    // Somos el nuevo arbitro: el estado esta en la sala, solo reconstruimos lo de memoria //
                        M_Dic_Cache.Clear();
                        M_Lst_Pending.Clear();
                        M_Dic_ActionUsedInPhase.Clear();
                        M_Dic_HitTime.Clear();
                        ResetHistories();
                        if (DuelState.CurrentPhase == DuelPhase.Action)
                        {
                            M_Int_ActionPhaseId = DuelState.CurrentPhaseId;
                            M_Dbl_ActionStart = DuelState.Get(DuelState.PhaseStart, 0d);
                            M_Dbl_ActionEnd = M_Dbl_ActionStart + DuelState.Get(DuelState.PhaseDuration, 0f);
                        }
                        photonView.RPC(nameof(RPC_Resync), RpcTarget.All);
                }
            #endregion Callbacks de red locales
        #endregion CLIENTE

        #region    ===== MASTER: arbitro =====
            #region    Lectura / escritura con cache
                private T MGet<T>(string Str_Key, T Def)
                {
                    if (M_Dic_Cache.TryGetValue(Str_Key, out object Obj_Value) && Obj_Value is T Typed) return Typed;
                    return DuelState.Get(Str_Key, Def);
                }
                private void MSet(Hashtable Hsh_Values)
                {
                    foreach (System.Collections.DictionaryEntry Ent in Hsh_Values) M_Dic_Cache[Ent.Key] = Ent.Value;
                    PhotonNetwork.CurrentRoom.SetCustomProperties(Hsh_Values);
                }
                private DuelPhase MPhase => (DuelPhase)MGet(DuelState.Phase, 0);
            #endregion Lectura / escritura con cache

            #region    Tick
                private void MasterTick()
                {
                    double Dbl_Now = PhotonNetwork.Time;
                    DuelPhase E_Phase = MPhase;
                    switch (E_Phase)
                    {
                        case DuelPhase.Waiting:
                            if (BothPlayersReady()) StartMatch();
                        break;
                        case DuelPhase.Intro:
                        case DuelPhase.Preparation:
                        case DuelPhase.Action:
                            if (CheckDisconnections()) break;
                            if (Dbl_Now >= MGet(DuelState.PhaseStart, 0d) + MGet(DuelState.PhaseDuration, 0f)) AdvancePhase(E_Phase);
                        break;
                        case DuelPhase.Paused:
                            TickPaused(Dbl_Now);
                        break;
                        case DuelPhase.Ended:
                            double Dbl_Restart = MGet(DuelState.RestartAt, 0d);
                            if (Dbl_Restart > 0d && Dbl_Now >= Dbl_Restart)
                            {
                                if (BothPlayersReady()) StartMatch();
                                // El rival se fue: no hay revancha posible, volver al menu //
                                else if (PhotonNetwork.CurrentRoom.PlayerCount < 2 && Dbl_Now >= Dbl_Restart + 2d)
                                {
                                    MSet(new Hashtable { { DuelState.RestartAt, 0d } });
                                    MasterManager.Instance.NetworkManager.LeaveGame();
                                }
                            }
                        break;
                    }
                    ProcessPendingShots(Dbl_Now);
                }

                private bool BothPlayersReady()
                {
                    if (PhotonNetwork.CurrentRoom == null || PhotonNetwork.CurrentRoom.PlayerCount < 2) return false;
                    int Int_Ready = 0;
                    foreach (Player PUNPl in PhotonNetwork.CurrentRoom.Players.Values)
                    {
                        if (PUNPl.IsInactive) return false;
                        if (PUNPl.CustomProperties.TryGetValue(DuelState.PlayerInGame, out object Obj) && Obj is bool B && B) Int_Ready++;
                    }
                    return Int_Ready >= 2;
                }
            #endregion Tick

            #region    Fases
                private void StartMatch()
                {
                    // Los dos jugadores, ordenados (A = el de menor ActorNumber) //
                        List<int> Lst_Actors = new List<int>();
                        foreach (Player PUNPl in PhotonNetwork.CurrentRoom.Players.Values) Lst_Actors.Add(PUNPl.ActorNumber);
                        Lst_Actors.Sort();
                        int Int_A = Lst_Actors[0], Int_B = Lst_Actors[1];
                    // Configuracion compartida (Live-Ops) //
                        MSet(DuelConfig.ToRoomProps());
                    // Estado inicial //
                        Hashtable Hsh_Init = new Hashtable
                        {
                            { DuelState.PlayerA, Int_A }, { DuelState.PlayerB, Int_B },
                            { DuelState.Round, 1 }, { DuelState.Winner, 0 }, { DuelState.WinReason, 0 },
                            { DuelState.RestartAt, 0d }, { DuelState.PowerUpType, 0 }, { DuelState.PowerUpId, 0 },
                        };
                        foreach (int Int_Actor in Lst_Actors)
                        {
                            Hsh_Init[DuelState.Hp(Int_Actor)] = DuelConfig.MaxHealth;
                            Hsh_Init[DuelState.Ammo(Int_Actor)] = DuelConfig.MaxAmmo;
                            Hsh_Init[DuelState.Horn(Int_Actor)] = DuelConfig.HornCharges;
                            Hsh_Init[DuelState.StunUntil(Int_Actor)] = 0d;
                        }
                        MSet(Hsh_Init);
                    // Memoria del arbitro //
                        M_Dic_ActionUsedInPhase.Clear();
                        M_Dic_HitTime.Clear();
                        M_Lst_Pending.Clear();
                        ResetHistories();
                    // Clima: una vez por sala, se comparte con los dos //
                        if (!M_Bool_WeatherRequested && DuelConfig.WeatherEnabled)
                        {
                            M_Bool_WeatherRequested = true;
                            WeatherService.Instance?.FetchAndPublish();
                        }
                    Debug.Log($"[Game Manager] Duelo: {DuelState.NickOf(Int_A)} vs {DuelState.NickOf(Int_B)}");
                    SetPhase(DuelPhase.Intro, DuelConfig.IntroSeconds);
                }

                private void AdvancePhase(DuelPhase E_From)
                {
                    switch (E_From)
                    {
                        case DuelPhase.Intro:
                            SetPhase(DuelPhase.Preparation, DuelConfig.PrepSeconds);
                        break;
                        case DuelPhase.Preparation:
                            SetPhase(DuelPhase.Action, DuelConfig.ActionSeconds);
                        break;
                        case DuelPhase.Action:
                            MSet(new Hashtable { { DuelState.Round, MGet(DuelState.Round, 1) + 1 } });
                            SetPhase(DuelPhase.Preparation, DuelConfig.PrepSeconds);
                        break;
                    }
                }

                private void SetPhase(DuelPhase E_Phase, float Flt_Duration, Hashtable Hsh_Extra = null)
                {
                    double Dbl_Now = PhotonNetwork.Time;
                    int Int_Id = MGet(DuelState.PhaseId, 0) + 1;
                    Hashtable Hsh_Phase = new Hashtable
                    {
                        { DuelState.Phase, (int)E_Phase },
                        { DuelState.PhaseId, Int_Id },
                        { DuelState.PhaseStart, Dbl_Now },
                        { DuelState.PhaseDuration, Flt_Duration },
                    };
                    // Power-up: solo existe durante la fase de accion //
                        if (E_Phase == DuelPhase.Action)
                        {
                            M_Int_ActionPhaseId = Int_Id;
                            M_Dbl_ActionStart = Dbl_Now;
                            M_Dbl_ActionEnd = Dbl_Now + Flt_Duration;
                            M_Dic_HitTime.Clear();
                            if (DuelConfig.PowerUpsEnabled && Random.value < DuelConfig.PowerUpChance)
                            {
                                Hsh_Phase[DuelState.PowerUpType] = Random.Range(1, 3);         // 1 vida / 2 recarga //
                                Hsh_Phase[DuelState.PowerUpSlot] = Random.Range(0, 3);
                                Hsh_Phase[DuelState.PowerUpId]   = MGet(DuelState.PowerUpId, 0) + 1;
                            }
                        }
                        else if (MGet(DuelState.PowerUpType, 0) != 0)
                            Hsh_Phase[DuelState.PowerUpType] = 0;
                    if (Hsh_Extra != null) foreach (System.Collections.DictionaryEntry Ent in Hsh_Extra) Hsh_Phase[Ent.Key] = Ent.Value;
                    MSet(Hsh_Phase);
                }

                private void EndMatch(int Int_Winner, int Int_Reason)
                {
                    Debug.Log($"[Game Manager] Fin: gano {DuelState.NickOf(Int_Winner)} (motivo {Int_Reason})");
                    M_Lst_Pending.Clear();
                    SetPhase(DuelPhase.Ended, DuelConfig.RestartDelay, new Hashtable
                    {
                        { DuelState.Winner, Int_Winner },
                        { DuelState.WinReason, Int_Reason },
                        { DuelState.RestartAt, PhotonNetwork.Time + DuelConfig.RestartDelay },
                    });
                }
            #endregion Fases

            #region    Desconexiones (pausa / abandono)
                // Devuelve true si cambio la fase //
                private bool CheckDisconnections()
                {
                    int Int_A = MGet(DuelState.PlayerA, 0), Int_B = MGet(DuelState.PlayerB, 0);
                    foreach (int Int_Actor in new[] { Int_A, Int_B })
                    {
                        if (Int_Actor == 0) continue;
                        if (!PhotonNetwork.CurrentRoom.Players.TryGetValue(Int_Actor, out Player PUNPl))
                        {
                            // Se fue del todo (salio a proposito o vencio su PlayerTtl) //
                                EndMatch(Int_Actor == Int_A ? Int_B : Int_A, 1);
                                return true;
                        }
                        if (PUNPl.IsInactive)
                        {
                            Pause(Int_Actor);
                            return true;
                        }
                    }
                    return false;
                }

                private void Pause(int Int_Actor)
                {
                    DuelPhase E_Current = MPhase;
                    float Flt_Left = (float)System.Math.Max(0d, MGet(DuelState.PhaseStart, 0d) + MGet(DuelState.PhaseDuration, 0f) - PhotonNetwork.Time);
                    Debug.Log($"[Game Manager] Pausa: {DuelState.NickOf(Int_Actor)} se desconecto. Esperando {DuelConfig.ReconnectWait}s");
                    M_Lst_Pending.Clear();
                    SetPhase(DuelPhase.Paused, DuelConfig.ReconnectWait, new Hashtable
                    {
                        { DuelState.PausedPhase, (int)E_Current },
                        { DuelState.PausedLeft, Flt_Left },
                        { DuelState.PausedActor, Int_Actor },
                        { DuelState.PausedUntil, PhotonNetwork.Time + DuelConfig.ReconnectWait },
                    });
                }

                private void TickPaused(double Dbl_Now)
                {
                    int Int_Who = MGet(DuelState.PausedActor, 0);
                    bool Bool_Present = PhotonNetwork.CurrentRoom.Players.TryGetValue(Int_Who, out Player PUNPl);
                    int Int_Other = Int_Who == MGet(DuelState.PlayerA, 0) ? MGet(DuelState.PlayerB, 0) : MGet(DuelState.PlayerA, 0);
                    if (!Bool_Present || Dbl_Now >= MGet(DuelState.PausedUntil, 0d))
                    {
                        EndMatch(Int_Other, 1);
                        return;
                    }
                    if (!PUNPl.IsInactive)
                    {
                        // Volvio: retomar la fase donde estaba (minimo 1.5 s para que se ubique) //
                            DuelPhase E_Back = (DuelPhase)MGet(DuelState.PausedPhase, (int)DuelPhase.Preparation);
                            if (E_Back == DuelPhase.Paused || E_Back == DuelPhase.Waiting || E_Back == DuelPhase.Ended) E_Back = DuelPhase.Preparation;
                            float Flt_Left = Mathf.Max(1.5f, MGet(DuelState.PausedLeft, 0f));
                            Debug.Log($"[Game Manager] {DuelState.NickOf(Int_Who)} volvio. Reanudando {E_Back} ({Flt_Left:0.0}s)");
                            // Quien ya habia usado su accion en la fase pausada, la sigue teniendo usada //
                                int Int_OldAction = M_Int_ActionPhaseId;
                                SetPhase(E_Back, Flt_Left);
                                if (E_Back == DuelPhase.Action)
                                {
                                    List<int> Lst_Used = new List<int>();
                                    foreach (KeyValuePair<int, int> Kvp in M_Dic_ActionUsedInPhase) if (Kvp.Value == Int_OldAction) Lst_Used.Add(Kvp.Key);
                                    foreach (int Int_Actor in Lst_Used) M_Dic_ActionUsedInPhase[Int_Actor] = M_Int_ActionPhaseId;
                                }
                            photonView.RPC(nameof(RPC_Resync), RpcTarget.All);
                    }
                }
            #endregion Desconexiones

            #region    Historial de posiciones
                private void ResetHistories()
                {
                    M_Dic_History.Clear();
                    double Dbl_Now = PhotonNetwork.Time;
                    foreach (Player PUNPl in PhotonNetwork.CurrentRoom.Players.Values)
                    {
                        LocationHistory Ctm_LH = new LocationHistory();
                        Ctm_LH.Reset(StartLocation, Dbl_Now - 5d);
                        M_Dic_History[PUNPl.ActorNumber] = Ctm_LH;
                    }
                }
                private LocationHistory HistoryOf(int Int_Actor)
                {
                    if (!M_Dic_History.TryGetValue(Int_Actor, out LocationHistory Ctm_LH))
                    {
                        Ctm_LH = new LocationHistory();
                        Ctm_LH.Reset(StartLocation, PhotonNetwork.Time - 5d);
                        M_Dic_History[Int_Actor] = Ctm_LH;
                    }
                    return Ctm_LH;
                }

                [PunRPC]
                private void RPC_LocationReport(int Int_Index, double Dbl_Time, PhotonMessageInfo PUNMI_Info)
                {
                    if (!PhotonNetwork.IsMasterClient) return;
                    // No confiar a ciegas en el tiempo del cliente: no puede ser del futuro //
                        double Dbl_Time2 = System.Math.Min(Dbl_Time, PhotonNetwork.Time);
                    HistoryOf(PUNMI_Info.Sender.ActorNumber).Record(Int_Index, Dbl_Time2);
                }
            #endregion Historial de posiciones

            #region    Validacion de acciones
                private bool ValidateActionWindow(int Int_Actor, int Int_PhaseId, double Dbl_Time, out int Int_Reason)
                {
                    Int_Reason = 0;
                    double Dbl_Now = PhotonNetwork.Time;
                    if (Int_PhaseId != M_Int_ActionPhaseId) return false;                                   // otra fase //
                    if (MPhase != DuelPhase.Action && Dbl_Now > M_Dbl_ActionEnd + 1.0) return false;       // llego demasiado tarde //
                    if (Dbl_Time < M_Dbl_ActionStart - DuelConfig.ActionGrace) return false;               // antes de tiempo //
                    if (Dbl_Time > M_Dbl_ActionEnd + DuelConfig.ActionGrace) return false;                 // despues de tiempo //
                    if (Dbl_Now - Dbl_Time > 1.0) return false;                                            // timestamp viejo (trampa / lag extremo) //
                    if (M_Dic_ActionUsedInPhase.TryGetValue(Int_Actor, out int Int_Used) && Int_Used == Int_PhaseId) return false; // ya actuo //
                    if (WasStunnedAt(Int_Actor, Dbl_Time)) return false;                                   // estaba aturdido //
                    return true;
                }

                // El stun dura DuelConfig.StunSeconds: solo cuenta si el momento cae ADENTRO del stun //
                // (un disparo hecho justo antes de que te aturdan es valido aunque llegue despues) //
                private bool WasStunnedAt(int Int_Actor, double Dbl_Time)
                {
                    double Dbl_Until = MGet(DuelState.StunUntil(Int_Actor), 0d);
                    return Dbl_Time < Dbl_Until && Dbl_Time >= Dbl_Until - DuelConfig.StunSeconds;
                }

                [PunRPC]
                private void RPC_ShotClaim(int Int_PhaseId, double Dbl_ShotTime, int Int_Kind, int Int_PowerUpId, int Int_SeenIndex, int Int_PingMs, PhotonMessageInfo PUNMI_Info)
                {
                    if (!PhotonNetwork.IsMasterClient) return;
                    int Int_Shooter = PUNMI_Info.Sender.ActorNumber;
                    Dbl_ShotTime = System.Math.Min(Dbl_ShotTime, PhotonNetwork.Time);
                    if (!ValidateActionWindow(Int_Shooter, Int_PhaseId, Dbl_ShotTime, out _))
                    {
                        Debug.LogWarning($"[Duel][Master] Disparo RECHAZADO de {DuelState.NickOf(Int_Shooter)}: fase enviada {Int_PhaseId} / fase de accion {M_Int_ActionPhaseId}, t={Dbl_ShotTime:0.000} ventana [{M_Dbl_ActionStart:0.000}-{M_Dbl_ActionEnd:0.000}] ahora={PhotonNetwork.Time:0.000}");
                        photonView.RPC(nameof(RPC_ActionRejected), PUNMI_Info.Sender, 0);
                        return;
                    }
                    int Int_Ammo = MGet(DuelState.Ammo(Int_Shooter), 0);
                    if (Int_Ammo <= 0)
                    {
                        photonView.RPC(nameof(RPC_ActionRejected), PUNMI_Info.Sender, 1);
                        return;
                    }
                    M_Dic_ActionUsedInPhase[Int_Shooter] = Int_PhaseId;
                    MSet(new Hashtable { { DuelState.Ammo(Int_Shooter), Int_Ammo - 1 } });
                    M_Lst_Pending.Add(new PendingShot
                    {
                        Shooter = Int_Shooter, Time = Dbl_ShotTime, Kind = Int_Kind,
                        PowerUpId = Int_PowerUpId, SeenIndex = Int_SeenIndex, PingMs = Int_PingMs
                    });
                }

                [PunRPC]
                private void RPC_ReloadRequest(int Int_PhaseId, double Dbl_Time, PhotonMessageInfo PUNMI_Info)
                {
                    if (!PhotonNetwork.IsMasterClient) return;
                    int Int_Actor = PUNMI_Info.Sender.ActorNumber;
                    if (!ValidateActionWindow(Int_Actor, Int_PhaseId, System.Math.Min(Dbl_Time, PhotonNetwork.Time), out _))
                    {
                        photonView.RPC(nameof(RPC_ActionRejected), PUNMI_Info.Sender, 0);
                        return;
                    }
                    M_Dic_ActionUsedInPhase[Int_Actor] = Int_PhaseId;
                    MSet(new Hashtable { { DuelState.Ammo(Int_Actor), DuelConfig.MaxAmmo } });
                    photonView.RPC(nameof(RPC_ActionEvent), RpcTarget.All, Int_Actor, EnemyCharacter.ActionReload);
                }

                [PunRPC]
                private void RPC_HornRequest(int Int_PhaseId, double Dbl_Time, PhotonMessageInfo PUNMI_Info)
                {
                    if (!PhotonNetwork.IsMasterClient) return;
                    int Int_Actor = PUNMI_Info.Sender.ActorNumber;
                    int Int_Target = Int_Actor == MGet(DuelState.PlayerA, 0) ? MGet(DuelState.PlayerB, 0) : MGet(DuelState.PlayerA, 0);
                    double Dbl_T = System.Math.Min(Dbl_Time, PhotonNetwork.Time);
                    DuelPhase E_Phase = MPhase;
                    bool Bool_Valid = MGet(DuelState.Horn(Int_Actor), 0) > 0 && !WasStunnedAt(Int_Actor, Dbl_T);
                    // En Accion cuenta como la accion de la fase; en Preparacion es libre (limitada por cargas) //
                        if (Bool_Valid && E_Phase == DuelPhase.Action) Bool_Valid = ValidateActionWindow(Int_Actor, Int_PhaseId, Dbl_T, out _);
                        else if (Bool_Valid && E_Phase != DuelPhase.Preparation) Bool_Valid = false;
                    if (!Bool_Valid)
                    {
                        photonView.RPC(nameof(RPC_ActionRejected), PUNMI_Info.Sender, 0);
                        return;
                    }
                    if (E_Phase == DuelPhase.Action) M_Dic_ActionUsedInPhase[Int_Actor] = Int_PhaseId;
                    double Dbl_StunUntil = PhotonNetwork.Time + DuelConfig.StunSeconds;
                    MSet(new Hashtable
                    {
                        { DuelState.Horn(Int_Actor), MGet(DuelState.Horn(Int_Actor), 0) - 1 },
                        { DuelState.StunUntil(Int_Target), Dbl_StunUntil },
                    });
                    photonView.RPC(nameof(RPC_HornResolved), RpcTarget.All, Int_Actor, Int_Target, Dbl_StunUntil);
                }
            #endregion Validacion de acciones

            #region    Resolucion de disparos (quien disparo primero + rebobinado)
                private void ProcessPendingShots(double Dbl_Now)
                {
                    if (M_Lst_Pending.Count == 0) return;
                    // Ordenar por el momento REAL del disparo, no por orden de llegada //
                        M_Lst_Pending.Sort((x, y) => x.Time.CompareTo(y.Time));
                    while (M_Lst_Pending.Count > 0 && Dbl_Now >= M_Lst_Pending[0].Time + DuelConfig.ResolveBuffer)
                    {
                        PendingShot Ctm_PS = M_Lst_Pending[0];
                        M_Lst_Pending.RemoveAt(0);
                        ResolveShot(Ctm_PS);
                        if (MPhase == DuelPhase.Ended) { M_Lst_Pending.Clear(); return; }
                    }
                }

                private void ResolveShot(PendingShot Ctm_PS)
                {
                    int Int_Shooter = Ctm_PS.Shooter;
                    int Int_Victim = Int_Shooter == MGet(DuelState.PlayerA, 0) ? MGet(DuelState.PlayerB, 0) : MGet(DuelState.PlayerA, 0);
                    ShotResult E_Result;
                    int Int_PowerUpType = 0;

                    // 1) Quien disparo primero: si al tirador le pegaron ANTES de su disparo, su bala no sale //
                        if (M_Dic_HitTime.TryGetValue(Int_Shooter, out double Dbl_HitAt) && Dbl_HitAt <= Ctm_PS.Time)
                            E_Result = ShotResult.ShooterWasHit;
                    // 2) Disparo al rival: rebobinar la posicion del blanco //
                        else if (Ctm_PS.Kind == 1)
                        {
                            double Dbl_Rewind = System.Math.Min(DuelConfig.MaxRewind, Ctm_PS.PingMs / 2000.0 + 0.05);
                            double Dbl_SeenAt = Ctm_PS.Time - Dbl_Rewind;
                            bool Bool_Exposed = HistoryOf(Int_Victim).WasExposedBetween(Dbl_SeenAt, Ctm_PS.Time);
                            if (!Bool_Exposed) E_Result = ShotResult.TargetHidden;
                            else
                            {
                                int Int_Hp = MGet(DuelState.Hp(Int_Victim), DuelConfig.MaxHealth) - 1;
                                M_Dic_HitTime[Int_Victim] = Ctm_PS.Time;
                                MSet(new Hashtable { { DuelState.Hp(Int_Victim), Mathf.Max(0, Int_Hp) } });
                                E_Result = ShotResult.Hit;
                                Debug.Log($"[Duel][Master] Disparo de {DuelState.NickOf(Int_Shooter)} -> HIT. Vida de {DuelState.NickOf(Int_Victim)}: {Int_Hp}");
                                photonView.RPC(nameof(RPC_ShotResolved), RpcTarget.All, Int_Shooter, Int_Victim, (int)E_Result, 0);
                                if (Int_Hp <= 0) EndMatch(Int_Shooter, 0);
                                return;
                            }
                        }
                    // 3) Disparo al power-up: concurrencia - el primero (por tiempo) se lo queda //
                        else if (Ctm_PS.Kind == 2)
                        {
                            int Int_Type = MGet(DuelState.PowerUpType, 0);
                            if (Int_Type != 0 && Ctm_PS.PowerUpId == MGet(DuelState.PowerUpId, 0))
                            {
                                Hashtable Hsh_Grant = new Hashtable { { DuelState.PowerUpType, 0 } };
                                if (Int_Type == 1) Hsh_Grant[DuelState.Hp(Int_Shooter)] = Mathf.Min(DuelConfig.MaxHealth, MGet(DuelState.Hp(Int_Shooter), 0) + 1);
                                else               Hsh_Grant[DuelState.Ammo(Int_Shooter)] = DuelConfig.MaxAmmo;
                                MSet(Hsh_Grant);
                                Int_PowerUpType = Int_Type;
                                E_Result = ShotResult.PowerUpTaken;
                            }
                            else E_Result = ShotResult.PowerUpLost;
                        }
                        else E_Result = ShotResult.Miss;

                    Debug.Log($"[Duel][Master] Disparo de {DuelState.NickOf(Int_Shooter)} (tipo {Ctm_PS.Kind}) -> {E_Result}");
                    photonView.RPC(nameof(RPC_ShotResolved), RpcTarget.All, Int_Shooter, Int_Victim, (int)E_Result, Int_PowerUpType);
                }
            #endregion Resolucion de disparos
        #endregion MASTER

        #region    Networking (menues - sin cambios)
            public void LeftRoom()
            {
                // Variables //
                    MenuTypeHUD Ctm_MTH_Reference = (MasterManager.Instance.MenuManager.GetMenuReference("HUD")).gameObject.GetComponent<MenuTypeHUD>();
                    MenuTypeScoreBoard Ctm_MTSB_Reference = (MasterManager.Instance.MenuManager.GetMenuReference("Scoreboard")).gameObject.GetComponent<MenuTypeScoreBoard>();
                    MenuTypeWaitingRoom Ctm_MTWR_Reference = (MasterManager.Instance.MenuManager.GetMenuReference("WaitingRoom")).gameObject.GetComponent<MenuTypeWaitingRoom>();
                // Menu Manager Communication //
                    Ctm_MTWR_Reference.LeftRoom(PhotonNetwork.LocalPlayer.NickName);
                    Ctm_MTH_Reference.LeftRoom();
                    Ctm_MTSB_Reference.LeftRoom();
            }
            public void JoinRoom()
            {
                // Variables //
                    MenuTypeHUD Ctm_MTH_Reference = (MasterManager.Instance.MenuManager.GetMenuReference("HUD")).gameObject.GetComponent<MenuTypeHUD>();
                    MenuTypeScoreBoard Ctm_MTSB_Reference = (MasterManager.Instance.MenuManager.GetMenuReference("Scoreboard")).gameObject.GetComponent<MenuTypeScoreBoard>();
                    MenuTypeWaitingRoom Ctm_MTWR_Reference = (MasterManager.Instance.MenuManager.GetMenuReference("WaitingRoom")).gameObject.GetComponent<MenuTypeWaitingRoom>();
                // Menu Manager Communication //
                    Ctm_MTWR_Reference.JoinRoom();
                    Ctm_MTH_Reference.JoinRoom();
                    Ctm_MTSB_Reference.JoinRoom();
            }
            public void GameStart()
            {
                // Input Manager Communication //
                    MasterManager.Instance.InputManager.OnStartUp();
                // Variables //
                    MenuTypeHUD Ctm_MTH_Reference = (MasterManager.Instance.MenuManager.GetMenuReference("HUD")).gameObject.GetComponent<MenuTypeHUD>();
                    MenuTypeScoreBoard Ctm_MTSB_Reference = (MasterManager.Instance.MenuManager.GetMenuReference("Scoreboard")).gameObject.GetComponent<MenuTypeScoreBoard>();
                // Menu Manager Communication //
                    Ctm_MTH_Reference.GameStart();
                    Ctm_MTSB_Reference.GameStart();
                    OnStartUp();
                MasterManager.Instance.InputManager.EnableInputPlayerActions();
                Debug.Log("[Game Manager] Status: 'Game Started'");
            }
            public void GameEnd()
            {
                // Variables //
                    MenuTypeHUD Ctm_MTH_Reference = (MasterManager.Instance.MenuManager.GetMenuReference("HUD")).gameObject.GetComponent<MenuTypeHUD>();
                    MenuTypeScoreBoard Ctm_MTSB_Reference = (MasterManager.Instance.MenuManager.GetMenuReference("Scoreboard")).gameObject.GetComponent<MenuTypeScoreBoard>();
                // Menu Manager Communication //
                    Ctm_MTH_Reference.GameEnd();
                    Ctm_MTSB_Reference.GameEnd();
                MasterManager.Instance.InputManager.DisableInputPlayerActions();
                Debug.Log("[Game Manager] Status: 'Game Over'");
            }
            public void ShowCursor()
            {
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
            }
            public void HideCursor()
            {
                Cursor.visible = false;
                Cursor.lockState = CursorLockMode.None;
            }
        #endregion Networking
    #endregion Methods
}
