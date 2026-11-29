using System;
using Photon.Pun;
using Unity.Burst.Intrinsics;
using UnityEngine;
using UnityEngine.UIElements;
using static CustomExtension.ArrayExtensions;


#region    "using" Script Clarification
using Hashtable = ExitGames.Client.Photon.Hashtable;
#endregion "using" Script Clarification

public class PlayerCharacter : BasePlayer, IPunObservable
{
    #region    Variables
        #region    Controls 
            [Header(" Character Settings")]
                    [SerializeField] private Animator _animator;
                    private Animator I_Anim_Character;
            [Space(10)]
            [Header(" Movement Settings")]
                // Input //
                    [SerializeField] private float _movementSpeed;
                    private float I_Flt_MovementSpeed;
                // Runtime //
                    private int R_Int_LocationIndex = 2;
                    private Vector2 R_Vec2_StashedLocation;
                    private bool R_Bool_IsHiding;
                    private bool R_Bool_IsRelocating; 
                    private bool R_Bool_HasReachedLocation; 
                    [SerializeField] private float _movementCoyoteTime;
                    float I_Flt_MovementCoyoteTime;
                    float R_Flt_MovementCoyoteCounter;
                    private bool R_Bool_WasMovementCTEnabled; 
                // Hashtable Keys //
                    private const string IsHiding_KEY = "IsHiding";
                    private const string IsDamaged_KEY = "IsDamaged";
                    private const string IsShooting_KEY = "IsShooting";
                    private const string Location_KEY = "Location";
            [Space(10)]
            [Header(" Combat Settings")]
                // Runtime //
                    [SerializeField] private Aim _aim;
                    Aim I_Aim_Own;
                    private bool O_Bool_CanShoot;
                    public bool CanShoot => O_Bool_CanShoot;
                    private bool R_Bool_IsShooting;
                    private bool R_Bool_IsReloading;
                    private bool R_Bool_IsHealing; 

                    private bool R_Bool_IsShootOutTime;
                    private float R_Flt_ShootingTimer;
            [Space(10)]
            [Header(" Duelo (red)")]
                // Ultima posicion NO escondida: si me aturden escondido, salgo ahi //
                    private int R_Int_LastVisibleIndex = 2;
                    private double R_Dbl_StunUntil = 0d;
                    private int R_Int_LastReportedIndex = -1;
                    public int LocationIndex => R_Int_LocationIndex;
                    public const string LocationPropKey = "loc";
                    public bool IsHiding => R_Bool_IsHiding;
                    private GameManager GM => MasterManager.Instance != null ? MasterManager.Instance.GameManager : null;
            [Space(10)]
            [Header(" State Settings")]
                // Runtime //
                    private bool R_Bool_WasDamaged;
                    private bool R_Bool_IsStunned;
                    private bool R_Bool_WasKilled;
        #endregion Controls 
    #endregion Variables
    #region    Methods
        #region    Unity Methods
            void IPunObservable.OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
            {
                if (stream.IsWriting) 
                {
//                        stream.SendNext(IO_Str_OwnerNickname);
//                        stream.SendNext(IO_Int_ID);
//                        stream.SendNext(IO_Flt_Health);
//                        stream.SendNext(R_E_PT_ClientType);
//                        stream.SendNext(O_Bool_IsMoving);
                }
                else
                {
//                    IO_Str_OwnerNickname = (string) stream.ReceiveNext();
//                    IO_Int_ID = (int) stream.ReceiveNext();
//                    IO_Flt_Health = (float) stream.ReceiveNext();
//                    R_E_PT_ClientType = (PlayerType) stream.ReceiveNext();
//                    O_Bool_IsMoving = (bool) stream.ReceiveNext();
                }
            }
            protected override void Awake()
            {
                base.Awake();
                OnStartUp();
            }
        #endregion Unity Methods
        #region    Override Methods
            #pragma warning disable CS1998
            public async void OnStartUp()
            #pragma warning restore CS1998
            {
                // Variables //
                    R_Int_LocationIndex = 2;

                    I_Flt_MovementSpeed =_movementSpeed; 
                    I_Flt_MovementCoyoteTime = _movementCoyoteTime;
                    I_Anim_Character = _animator;
                    // La pausa APAGA el HUD (que contiene a los personajes). Sin esto, al volver el Animator //
                    // arrancaba de cero en la posicion inicial y el personaje quedaba trabado hasta la otra fase //
                        if (I_Anim_Character != null) I_Anim_Character.keepAnimatorStateOnDisable = true;
                    I_Aim_Own = _aim;
        
                    R_Bool_IsHiding = false;
                    R_Bool_IsRelocating = false; 
                    R_Bool_HasReachedLocation = true; 
                    R_Bool_WasMovementCTEnabled = false; 

                    
                    O_Bool_CanShoot = true;
                    R_Bool_IsShooting = false;
                    R_Bool_IsReloading = false;
                    R_Bool_IsHealing = false; 
                    R_Bool_IsShootOutTime = true;
//                    R_Bool_IsShootOutTime = false;
            
                    R_Bool_WasDamaged = false;
                    R_Bool_IsStunned = false;
                    R_Bool_WasKilled = false;
                // Children StartUp //
                    I_Aim_Own.OnStartUp();
            }
            #pragma warning disable CS1998
            public async void OnUpdate(float Flt_DT)
            #pragma warning restore CS1998
            {
                #region    Duelo
                    // Aturdido: lo decide el Master (StunUntil en la sala) + el aviso por RPC (lo que llegue primero) //
                        double Dbl_Stun = System.Math.Max(R_Dbl_StunUntil, DuelState.Get(DuelState.StunUntil(DuelState.LocalActor), 0d));
                        R_Bool_IsStunned = PhotonNetwork.InRoom && PhotonNetwork.Time < Dbl_Stun;
                #endregion Duelo
                #region    Movement
                    // Reduce "Coyote" Counter //
                        if (R_Bool_WasMovementCTEnabled)
                            R_Flt_MovementCoyoteCounter -= Flt_DT;
                    // Execute "Coyote" Stashed Movement //
                        if (R_Bool_WasMovementCTEnabled && (R_Flt_MovementCoyoteCounter > 0) && R_Bool_HasReachedLocation)
                             OnStartedMoving(R_Vec2_StashedLocation);
                        else
                            if (R_Flt_MovementCoyoteCounter < 0)
                                R_Bool_WasMovementCTEnabled = false;
                #endregion Movement
            }
        #endregion Override Methods
        #region    Custom Methods
            #region    Bool-Resseters
                public void ResetCanshootFlag()
                {
                    O_Bool_CanShoot = true;
                }
            #endregion Bool-Resseters
            #region    Network Methods
                #region    Regular
                #endregion Regular
                #region    RPC
                    [PunRPC]
                    private void RPC_NotifyMovementUpdate(Hashtable Hsh_Input)
                    {
                        ((EnemyCharacter) (MasterManager.Instance.CharacterManager.EnemyPlayer)).NotifyMovementUpdate((Vector2) Hsh_Input[Location_KEY]);
                    }
                    [PunRPC]
                    private void RPC_NotifyShootUpdate(int Int_Input)
                    {
                        ((EnemyCharacter) (MasterManager.Instance.CharacterManager.EnemyPlayer)).ForceShootAnimation(R_Int_LocationIndex);
                    }
                    [PunRPC]
                    private void RPC_ForceLocationUpdate(Vector2 Vec2_Input)
                    {
                        ((EnemyCharacter) (MasterManager.Instance.CharacterManager.EnemyPlayer)).ForceUpdateLocation(Vec2_Input);
                    }
                #endregion RPC
            #endregion Network Methods
            #region    Mirror Methods
                #region    Combat
                    public void NotifyDamageUpdate(Hashtable Hsh_Input)
                    {
                        // Clear Values //
                            R_Vec2_StashedLocation = new Vector2();
                            R_Bool_WasMovementCTEnabled = false;
                            R_Flt_MovementCoyoteCounter = 0;
                            R_Bool_HasReachedLocation = true;
                            R_Bool_IsRelocating = false;
                        // Overwrite Values //
                            R_Bool_IsHiding = (bool) Hsh_Input[IsHiding_KEY];
                            R_Bool_WasDamaged = (bool)Hsh_Input[IsDamaged_KEY];
                            R_Bool_IsShooting = (bool)Hsh_Input[IsShooting_KEY];
                        // Reposition & Animate //
                            I_Anim_Character.SetBool("IsHidden", R_Bool_IsHiding);
                            I_Anim_Character.SetBool("IsDamaged", R_Bool_WasDamaged);
                            I_Anim_Character.SetBool("IsShooting", R_Bool_IsShooting);
                            I_Anim_Character.SetInteger("Location", R_Int_LocationIndex);
            
                            I_Anim_Character.speed = 0f;

                            I_Anim_Character.Update(0f);

                            I_Anim_Character.speed = 1f;
                    }
                    public void NotifyShootingUpdate()
                    {
                        R_Bool_HasReachedLocation = true;
                        R_Bool_IsHiding = false;
                        R_Bool_IsShooting = false;
                        string Str_Temp = CurrentClipName();
                        R_Int_LocationIndex = LocationFromClip(Str_Temp, R_Int_LocationIndex);
                        ReportLocationIfChanged();
                        R_Vec2_StashedLocation = new Vector2();

                        I_Anim_Character.SetBool("IsHidden", R_Bool_IsHiding);
                        I_Anim_Character.SetBool("IsDamaged", R_Bool_WasDamaged);
                        I_Anim_Character.SetBool("IsShooting", R_Bool_IsShooting);
                        I_Anim_Character.SetInteger("Location", R_Int_LocationIndex);  
                    }
                    public void NotifyWindhornUpdate(Vector2 Vec2_Input)
                    {
                        OnStartedMoving(Vec2_Input);  
                    }
                #endregion Combat
            #endregion Mirror Methods
        #endregion Custom Methods
        #region    Duelo - API usada por GameManager
            public void SetShootoutTime(bool Bool_Value)
            {
                R_Bool_IsShootOutTime = Bool_Value;
                // Cada cambio de fase arranca "limpio": ningun estado de la fase anterior puede trabar al jugador //
                    ClearActionLocks();
            }
            // Seguro contra trabas. Lo llama GameManager desde su propio Update (no depende de la cadena de //
            // OnUpdate de los managers). El fin del disparo dependia de que el RIVAL terminara su animacion //
            // (ida y vuelta por red): con lag, o si ese aviso se perdia, el jugador quedaba trabado para siempre. //
            public void Watchdog(float Flt_DT)
            {
                if (R_Bool_IsShooting || R_Bool_WasDamaged || R_Bool_IsReloading || !O_Bool_CanShoot)
                {
                    R_Flt_ShootingTimer += Flt_DT;
                    if (R_Flt_ShootingTimer > 1.5f) ClearActionLocks();
                }
                else R_Flt_ShootingTimer = 0f;
            }
            public void ClearActionLocks()
            {
                R_Flt_ShootingTimer = 0f;
                R_Bool_IsShooting = false;
                R_Bool_IsReloading = false;
                R_Bool_WasDamaged = false;
                O_Bool_CanShoot = true;
                R_Bool_HasReachedLocation = true;
                R_Bool_WasMovementCTEnabled = false;
                R_Flt_MovementCoyoteCounter = 0;
                R_Vec2_StashedLocation = new Vector2();
                if (I_Anim_Character != null)
                {
                    I_Anim_Character.SetBool("IsShooting", false);
                    I_Anim_Character.SetBool("IsDamaged", false);
                }
            }
            // Volver de la pausa: el Animator pudo haberse reiniciado mientras el HUD estaba apagado. //
            // Se lo lleva directo al estado "quieto" de la posicion real y se destraba al jugador //
            public void RestoreAfterPause()
            {
                ClearActionLocks();
                R_Bool_IsRelocating = false;
                R_Bool_IsHiding = (R_Int_LocationIndex == 5);
                if (I_Anim_Character == null) return;
                I_Anim_Character.SetInteger("Location", R_Int_LocationIndex);
                I_Anim_Character.SetBool("IsHidden", R_Bool_IsHiding);
                string Str_State = R_Int_LocationIndex switch { 0 => "Idle_LL", 1 => "Idle_TL", 2 => "Idle_TM", 3 => "Idle_TR", 4 => "Idle_LR", _ => "Idle_Hidden" };
                int Int_Hash = Animator.StringToHash(Str_State);
                if (I_Anim_Character.HasState(0, Int_Hash)) I_Anim_Character.Play(Int_Hash, 0, 0f);
                I_Anim_Character.Update(0f);
            }
            // Antes: GetCurrentAnimatorClipInfo(0)[0] tiraba excepcion si el animator estaba en transicion //
            // Antes: cualquier clip que no terminara en LL/TL/TM/TR/LR (por ejemplo "Damage" o "NullEffect") //
            // se tomaba como posicion 5 = ESCONDIDO. El jugador quedaba "escondido" para el Master y los //
            // disparos del rival daban "se cubrio antes". Ahora solo cuenta como escondido "Idle_Hidden" //
            // (o los clips Hide_*), y si el clip no dice nada de la posicion, se mantiene la anterior. //
            private static int LocationFromClip(string Str_Clip, int Int_Current)
            {
                if (string.IsNullOrEmpty(Str_Clip)) return Int_Current;
                if (Str_Clip.Contains("Hidden") || Str_Clip.StartsWith("Hide_")) return 5;
                string Str_Suffix = Str_Clip.Substring(Math.Max(0, Str_Clip.Length - 2));
                switch (Str_Suffix)
                {
                    case "LL": return 0;
                    case "TL": return 1;
                    case "TM": return 2;
                    case "TR": return 3;
                    case "LR": return 4;
                    default:   return Int_Current;
                }
            }
            private string CurrentClipName()
            {
                if (I_Anim_Character == null) return "";
                AnimatorClipInfo[] Arr_Info = I_Anim_Character.GetCurrentAnimatorClipInfo(0);
                if (Arr_Info == null || Arr_Info.Length == 0 || Arr_Info[0].clip == null) return R_Int_LocationIndex switch { 0 => "LL", 1 => "TL", 2 => "TM", 3 => "TR", 4 => "LR", _ => "HH" };
                return Arr_Info[0].clip.name;
            }
            // El Master confirmo que me pegaron //
            public void ApplyConfirmedDamage()
            {
                NotifyDamageUpdate(new Hashtable
                {
                    { IsHiding_KEY, false },
                    { IsDamaged_KEY, true },
                    { IsShooting_KEY, false },
                });
            }
            // Bocinazo del rival: quedo aturdido y, si estaba escondido, salgo del escondite //
            public void ApplyStun(double Dbl_Until)
            {
                R_Dbl_StunUntil = System.Math.Max(R_Dbl_StunUntil, Dbl_Until);
                if (R_Int_LocationIndex == 5 || R_Bool_IsHiding)
                    OnStartedMoving(OwnVector(R_Int_LastVisibleIndex), true);
                R_Bool_IsStunned = true;
            }
            public void CancelPredictedAction()
            {
                O_Bool_CanShoot = true;
            }
            // Mandar mi posicion actual (resincronizacion tras reconexion / cambio de Master) //
            public void BroadcastLocation()
            {
                GetComponent<PhotonView>().RPC(nameof(RPC_ForceLocationUpdate), RpcTarget.Others, MirroredVector(R_Int_LocationIndex));
                R_Int_LastReportedIndex = -1;
                ReportLocationIfChanged();
            }
            public void ResetForNewMatch()
            {
                if (I_Anim_Character != null)
                {
                    I_Anim_Character.Rebind();
                    I_Anim_Character.Update(0f);
                }
                OnStartUp();
                R_Int_LastVisibleIndex = 2;
                R_Dbl_StunUntil = 0d;
                R_Int_LastReportedIndex = -1;
                ReportLocationIfChanged();
            }
            private void ReportLocationIfChanged()
            {
                if (R_Int_LocationIndex != 5) R_Int_LastVisibleIndex = R_Int_LocationIndex;
                if (R_Int_LocationIndex == R_Int_LastReportedIndex) return;
                R_Int_LastReportedIndex = R_Int_LocationIndex;
                if (GM != null) GM.ReportLocation(R_Int_LocationIndex);
                // Estado ABSOLUTO de mi posicion para el rival (Player Property). El RPC de movimiento //
                // replica el INPUT; esto es la "verdad" contra la que el rival se corrige si se desfasa //
                    if (PhotonNetwork.InRoom && PhotonNetwork.LocalPlayer != null)
                        PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { { LocationPropKey, R_Int_LocationIndex } });
            }
            // Vector de input para cada posicion (mi vista) //
            private static Vector2 OwnVector(int Int_Index)
            {
                switch (Int_Index)
                {
                    case 0:  return new Vector2(-1.00f, +0.00f);
                    case 1:  return new Vector2(-0.71f, +0.71f);
                    case 2:  return new Vector2(+0.00f, +1.00f);
                    case 3:  return new Vector2(+0.71f, +0.71f);
                    case 4:  return new Vector2(+1.00f, +0.00f);
                    default: return new Vector2(+0.00f, -1.00f);
                }
            }
            // Vector de mi posicion como la ve el rival (espejado) //
            private static Vector2 MirroredVector(int Int_Index)
            {
                return OwnVector(LocationHistory.Mirror(Int_Index));
            }
        #endregion Duelo - API usada por GameManager
        #region Listener Methods
            #region    Callee Methods
                #region   OnStarted
                    public void OnStartedMoving(Vector2 Vec2_Input) { OnStartedMoving(Vec2_Input, false); }
                    public void OnStartedMoving(Vector2 Vec2_Input, bool Bool_Forced)
                    {
                        // Valdidation //
                            #region    Should Proceed [?]
                                // Solo se puede mover en la fase de Preparacion (reloj de red compartido) //
                                if (!Bool_Forced && (GM == null || !GM.CanMove())) return;
                                if 
                                (
                                    (!Bool_Forced && R_Bool_IsStunned) || // Stop If Afected By A Windhorn //
                                    R_Bool_WasKilled      || // Stop If Dead //
                                    R_Bool_WasDamaged     || // Stop If Damaged //
                                    R_Bool_IsReloading    || // Stop If Reloading //
                                    R_Bool_IsShooting        // Stop If Shooting //
                                )
                                return;
                            #endregion Should Proceed [?] 
                        // Logic //
                            if (R_Bool_HasReachedLocation)
                            {
                                // Get New Location //
                                    int Int_PotentialLocation = (Vec2_Input.x, Vec2_Input.y) switch 
                                                                {
                                                                    (-1.00f, +0.00f) => 0,   // Bottom Left Corner  //
                                                                    (-0.71f, +0.71f) => 1,   // Top Left Corner     //
                                                                    (+0.00f, +1.00f) => 2,   // Top Middle Corner   //
                                                                    (+0.71f, +0.71f) => 3,   // Top Right Corner    //
                                                                    (+1.00f, +0.00f) => 4,   // Bottom Right Corner //
                                                                    _                => 5,   // Bottom (Hide)       //
                                                                };
                                // Is Moving to a direfent location ? //
                                    if (R_Int_LocationIndex != Int_PotentialLocation)
                                    {
                                        // Set New Location //
                                            R_Int_LocationIndex = Int_PotentialLocation;
                                            R_Vec2_StashedLocation = new Vector2();
                                            R_Bool_WasMovementCTEnabled = false;
                                            R_Flt_MovementCoyoteCounter = 0;
                                        // Is Not ONLY Hiding ? //
                                            R_Bool_IsRelocating = (R_Int_LocationIndex != 5) ? 
                                                                    true: 
                                                                    false;
                                        // Change Position //
                                            R_Bool_HasReachedLocation = false;
                                            if (R_Bool_IsHiding)
                                                R_Bool_IsHiding = false;
                                            else
                                                R_Bool_IsHiding = true;
                                        // Animation Update? //
                                            AnimatorStateInfo ASI_StateInfo = _animator.GetCurrentAnimatorStateInfo(0);
                                            I_Anim_Character.SetBool("IsHidden", R_Bool_IsHiding);
                                            I_Anim_Character.SetBool("IsDamaged", R_Bool_WasDamaged);
                                            I_Anim_Character.SetBool("IsShooting", R_Bool_IsShooting);
                                            I_Anim_Character.SetInteger("Location", R_Int_LocationIndex);
            
                                            I_Anim_Character.speed = 0f;

                                            I_Anim_Character.Update(0f);

                                            I_Anim_Character.speed = 1f;
                                        // Notify Opponent //
                                            Hashtable Hsh_Keys = new Hashtable
                                            {
                                                { 
                                                    Location_KEY, 
                                                    (Vector2) 
                                                    (
                                                        (Int_PotentialLocation) switch
                                                        {
                                                            4 => new Vector2 (-1.00f, +0.00f),   // Bottom Left Corner  //
                                                            3 => new Vector2 (-0.71f, +0.71f),   // Top Left Corner     //
                                                            2 => new Vector2 (+0.00f, +1.00f),   // Top Middle Corner   //
                                                            1 => new Vector2 (+0.71f, +0.71f),   // Top Right Corner    //
                                                            0 => new Vector2 (+1.00f, +0.00f),   // Bottom Right Corner //
                                                            _ => new Vector2 (+0.00f, -1.00f),   // Bottom (Hide)       //
                                                        } 
                                                    )
                                                },
                                            }; 
                                            GetComponent<PhotonView>().RPC(nameof(RPC_NotifyMovementUpdate),RpcTarget.Others, Hsh_Keys);
                                        // Avisar al Master (historial para lag compensation) //
                                            ReportLocationIfChanged();
                                    }
                            }
                            else
                            {   
                                // Coyote Relocation //
                                    int Int_Temp = (Vec2_Input.x, Vec2_Input.y) switch 
                                                   {
                                                        (-1.00f, +0.00f) => 0,   // Bottom Left Corner  //
                                                        (-0.71f, +0.71f) => 1,   // Top Left Corner     //
                                                        (+0.00f, +1.00f) => 2,   // Top Middle Corner   //
                                                        (+0.71f, +0.71f) => 3,   // Top Right Corner    //
                                                        (+1.00f, +0.00f) => 4,   // Bottom Right Corner //
                                                        _                => 5,   // Bottom (Hide)       //
                                                   };
                                    if (Int_Temp != R_Int_LocationIndex)
                                    {
                                        R_Bool_WasMovementCTEnabled = true;
                                        R_Flt_MovementCoyoteCounter = I_Flt_MovementCoyoteTime;
                                        R_Vec2_StashedLocation = Vec2_Input;
                                    }
                            }
                    }
                    public void OnStartedShooting() 
                    {   
                        // Valdidation //
                            #region    Should Proceed [?]
                                if (GM == null || !GM.CanAct()) return; // Fase de Accion + accion sin usar + no aturdido //
                                if 
                                (
                                    R_Bool_IsHiding        || // Stop If Hiding //
                                    R_Bool_WasKilled       || // Stop If Dead //
                                    R_Bool_WasDamaged      || // Stop If Damaged //
                                    R_Bool_IsStunned   || // Stop If Afected By A Windhorn //
                                    R_Bool_IsReloading     || // Stop If Reloading //
                                    !O_Bool_CanShoot          // Stop If Not Allowed To Shoot //
                                )
                                return;
                                // Sin balas: avisar y no gastar la accion //
                                if (GM.LocalAmmo <= 0)
                                {
                                    DuelHUD.Instance.Toast(Loc.Get("HudSinBalas", "¡Sin balas! Recargá"), 1f);
                                    return;
                                }
                            #endregion Should Proceed [?] 
                        // Logic //
                            // El tiempo de red del disparo se toma ACA, en el momento del click //
                                double Dbl_ShotTime = PhotonNetwork.Time;
                                GM.MarkActionUsed();
                            R_Bool_HasReachedLocation = true;
                            R_Bool_IsHiding = false;
                            R_Bool_IsShooting = true;
                            string Str_Temp = CurrentClipName();
                            R_Int_LocationIndex = LocationFromClip(Str_Temp, R_Int_LocationIndex);
                            ReportLocationIfChanged();
                            R_Vec2_StashedLocation = new Vector2();

                            I_Anim_Character.SetBool("IsHidden", R_Bool_IsHiding);
                            I_Anim_Character.SetBool("IsDamaged", R_Bool_WasDamaged);
                            I_Anim_Character.SetBool("IsShooting", R_Bool_IsShooting);
                            I_Anim_Character.SetInteger("Location", R_Int_LocationIndex); 
                            I_Aim_Own.SpawnBullet(Dbl_ShotTime);
                            O_Bool_CanShoot = false;
                            GetComponent<PhotonView>().RPC(nameof(RPC_NotifyShootUpdate),RpcTarget.Others, R_Int_LocationIndex);
                            ReportLocationIfChanged();
                    }
                    public void OnStartedReloading() 
                    {
                        // Valdidation //
                            #region    Should Proceed [?]
                                if (GM == null || !GM.CanAct()) return;
                                if 
                                (
                                    R_Bool_WasKilled       || // Stop If Dead //
                                    R_Bool_WasDamaged      || // Stop If Damaged //
                                    R_Bool_IsStunned   || // Stop If Afected By A Windhorn //
                                    R_Bool_IsShooting         // Stop If Shooting //
                                )
                                return;
                                if (GM.LocalAmmo >= DuelConfig.MaxAmmo)
                                {
                                    DuelHUD.Instance.Toast(Loc.Get("HudCargado", "Ya tenés el tambor lleno"), 0.8f);
                                    return;
                                }
                            #endregion Should Proceed [?]
                        //  Logic //
                            GM.RequestReload();

                    }
                    public void OnStartedWindhorn() 
                    {
                        // Valdidation //
                            #region    Should Proceed [?]
                                // Antes se ignoraba en silencio: ahora se avisa POR QUE no salio la bocina //
                                if (GM == null) return;
                                string Str_Why = GM.HornBlockReason();
                                if (Str_Why == null && (R_Bool_IsShootOutTime && R_Bool_IsHiding)) Str_Why = Loc.Get("HudBocinaEscondido", "No podés tocar la bocina escondido en la fase de acción");
                                if (Str_Why == null && (R_Bool_WasKilled || R_Bool_WasDamaged)) Str_Why = Loc.Get("HudBocinaOcupado", "Esperá a recuperarte");
                                if (Str_Why != null)
                                {
                                    DuelHUD.Instance.Toast(Str_Why, 1.2f);
                                    return;
                                }
                            #endregion Should Proceed [?]
                        // Logic //
                            GM.RequestHorn();

                    }
                #endregion OnStarted
                #region    OnStopped
                    public void OnStoppedMoving(Vector2 Vec2_Input) 
                    {

                    }
                #endregion OnStopped
            #endregion Callee Methods
        #endregion Listener Methods
        #region    Coroutines Methods
        #endregion Coroutines Methods
    #endregion Methods    
    #region    Animation
        public void OwnHideStart()
        {

        }
        public void OwnHideOver()
        {
            if (R_Bool_IsRelocating)
            {
                R_Bool_IsRelocating = false;
                R_Bool_IsHiding = false;

                I_Anim_Character.SetBool("IsHidden", R_Bool_IsHiding);
                I_Anim_Character.SetBool("IsDamaged", R_Bool_WasDamaged);
                I_Anim_Character.SetBool("IsShooting", R_Bool_IsShooting);
                I_Anim_Character.SetInteger("Location", R_Int_LocationIndex);

                I_Anim_Character.speed = 0f;

                I_Anim_Character.Update(0f);

                I_Anim_Character.speed = 1f;
            }
            else
            {
                if (!R_Bool_HasReachedLocation && (R_Int_LocationIndex == 5))
                    R_Bool_HasReachedLocation = true;
            }
        }
        public void OwnShowStart()
        {

        }
        public void OwnShowOver()
        {
            if (!R_Bool_HasReachedLocation)
                 R_Bool_HasReachedLocation = true;
        }
        public void OwnDamageOver()
        {
            R_Bool_HasReachedLocation = true;
            R_Bool_IsHiding = false;
            R_Bool_WasDamaged = false;
            string Str_Temp = CurrentClipName();
            R_Int_LocationIndex = LocationFromClip(Str_Temp, R_Int_LocationIndex);
            ReportLocationIfChanged();
            R_Vec2_StashedLocation = new Vector2();

            I_Anim_Character.SetBool("IsHidden", R_Bool_IsHiding);
            I_Anim_Character.SetBool("IsDamaged", R_Bool_WasDamaged);
            I_Anim_Character.SetBool("IsShooting", R_Bool_IsShooting);
            I_Anim_Character.SetInteger("Location", R_Int_LocationIndex);
        }
        public void OwnShootOver()
        {
        }
    #endregion Animation
}
