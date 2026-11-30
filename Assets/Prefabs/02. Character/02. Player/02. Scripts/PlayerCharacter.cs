using System;
using Photon.Pun;
using Unity.Burst.Intrinsics;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;
using static CustomExtension.ArrayExtensions;


#region    "using" Script Clarification
using Hashtable = ExitGames.Client.Photon.Hashtable;
#endregion "using" Script Clarification

public class PlayerCharacter : BasePlayer, IPunObservable
{
    #region    Variables
        #region    Controls 
                string Time_KEY = "Time_KEY";
                string Ticks_KEY = "Ticks_KEY";
                string UserID_KEY = "UserID_KEY";
                string ActionIndex_KEY = "ActionIndex_KEY";
            [Header(" Character Settings")]
                [SerializeField] private Animator _animator;
                private Animator I_Anim_Character;
            [Space(10)]
            [Header(" GUI Settings")]
                [SerializeField] private GUIBar_Health _healthBar;
                private GUIBar_Health I_GBH_Health;
                public GUIBar_Health HealthBar => I_GBH_Health;
                [SerializeField] private GUIBar_Windhorn _windhornBar;
                private GUIBar_Windhorn I_GBW_Windhorn;
                public GUIBar_Windhorn WindhornBar => I_GBW_Windhorn;
            [Space(10)]
            [Header(" Movement Settings")]
                // Input //
                    [SerializeField] private float _movementSpeed;
                    private float I_Flt_MovementSpeed;
                // Runtime //
                    private int O_Int_LocationIndex = 2;
                    public int LocationIndex => O_Int_LocationIndex;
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
                    [SerializeField] private int _bulletCount;
                    private int I_Int_BulletCount;
                    [SerializeField] private Aim _aim;
                    Aim I_Aim_Own;
                    private bool O_Bool_CanShoot;
                    public bool CanShoot => O_Bool_CanShoot;
                    private bool R_Bool_IsShooting;
                    private bool R_Bool_IsReloading;
                    private bool O_Bool_IsHealing;
                    public bool IsHealing => O_Bool_IsHealing;
                    private bool O_Bool_IsDamaged;
                    public bool IsDamaged => O_Bool_IsDamaged;
                    private bool R_Bool_IsWindhorning;
                    private bool R_Bool_IsFullReloading;
                    private bool R_Bool_AreActionsBlocked;

            [Header(" State Settings")]
                // Runtime //
                    public bool IsStunned => O_Bool_IsStunned;
                    private bool R_Bool_WasKilled;
                // Output //
                    private bool O_Bool_IsStunned;
            [Space(10)]
            [Header(" GUI Settings")]
                // Input //
                    [SerializeField] private UnityEngine.UI.Image _cillinder;
                    private UnityEngine.UI.Image I_Image_Cillinder;
                    [SerializeField] private Sprite[] _bullets;
                    private Sprite[] I_SpriteA1_Bullets;
                    [SerializeField] private UnityEngine.UI.Image _position;
                    private UnityEngine.UI.Image I_Image_Position;
                    [SerializeField] private Sprite[] _positionIndicators;
                    private Sprite[] I_SpriteA1_PositionIndicators;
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
                    I_GBH_Health = _healthBar;
                    I_GBW_Windhorn = _windhornBar;

                    I_Int_BulletCount = _bulletCount;
                    I_SpriteA1_Bullets = _bullets;
                    I_Image_Cillinder = _cillinder;
                    I_Image_Cillinder.sprite = I_SpriteA1_Bullets[I_Int_BulletCount];
        
                    O_Int_LocationIndex = 2;
                    I_SpriteA1_PositionIndicators = _positionIndicators;
                    I_Image_Position = _position;
                    I_Image_Position.sprite = I_SpriteA1_PositionIndicators[O_Int_LocationIndex];

                    I_Flt_MovementSpeed =_movementSpeed; 
                    I_Flt_MovementCoyoteTime = _movementCoyoteTime;
                    I_Anim_Character = _animator;
                    I_Aim_Own = _aim;
        
                    R_Bool_IsHiding = false;
                    R_Bool_IsRelocating = false; 
                    R_Bool_HasReachedLocation = true; 
                    R_Bool_WasMovementCTEnabled = false; 
        
                    O_Bool_IsDamaged = false;
                    R_Bool_IsWindhorning = false;
                    R_Bool_IsFullReloading = false;
                    
                    O_Bool_CanShoot = true;
                    R_Bool_IsShooting = false;
                    R_Bool_IsReloading = false;
                    O_Bool_IsHealing = false; 
            
                    O_Bool_IsDamaged = false;
                    O_Bool_IsStunned = false;
                    R_Bool_WasKilled = false;

                    R_Bool_AreActionsBlocked = false;
                // Children StartUp //
                    I_Aim_Own.OnStartUp();
            }
            #pragma warning disable CS1998
            public async override void OnUpdate(float Flt_DT)
            #pragma warning restore CS1998
            {
                base.OnUpdate(Flt_DT);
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
            #region    Position
                public void ForceRepositioning(int Int_PotentialLocation)
                {
                    // Set New Location //
                        O_Int_LocationIndex = Int_PotentialLocation;
                        R_Vec2_StashedLocation = new Vector2();
                        R_Bool_WasMovementCTEnabled = false;
                        R_Flt_MovementCoyoteCounter = 0;
                    // Is Not ONLY Hiding ? //
                        R_Bool_IsRelocating = (O_Int_LocationIndex != 5) ? 
                                                true: 
                                                false;
                    // Change Position //
                        R_Bool_HasReachedLocation = false;
                        if (R_Bool_IsHiding)
                            R_Bool_IsHiding = false;
                        else
                            R_Bool_IsHiding = true;
                    // Animation Update? //
                        UpdateAnimator();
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
                        I_Image_Position.sprite = I_SpriteA1_PositionIndicators[O_Int_LocationIndex];
                        GetComponent<PhotonView>().RPC(nameof(RPC_NotifyMovementStart),RpcTarget.Others, Hsh_Keys);
                }
            #endregion Position
            #region    Bool-Resseters
                public void ResetCanshootFlag()
                {
                    O_Bool_CanShoot = true;
                }
                public void ResetAllFlags()
                {
                    ResetAnimBooleans(null, -1); // -1: None / 0: IsHidden? / 1: IsDamaged? / 2: IsShooting? / 3: IsReloading? / 4: IsWindhorning? / 5: IsStunned? / 6: Healing PU / 7: FullReload PU //
                    ForciblyResetLocation();
                }
                public void ResetActionBlock()
                {
                    R_Bool_AreActionsBlocked = false;
                }
            #endregion Bool-Resseters
            #region    Network Methods
                #region    Send Notification
                    [PunRPC]
                    private void RPC_NotifyMovementStart(Hashtable Hsh_Input)
                    {
                        // Mirror Animation //
                            ((EnemyCharacter) (MasterManager.Instance.CharacterManager.EnemyPlayer)).NotifyMovementUpdate((Vector2) Hsh_Input[Location_KEY]);
                    }
                    [PunRPC]
                    private void RPC_NotifyShootStart(int Int_Input)
                    {
                        // Mirror Animation //
                            ((EnemyCharacter) (MasterManager.Instance.CharacterManager.EnemyPlayer)).ForceShootAnimation(O_Int_LocationIndex);
                    }
                    [PunRPC]
                    private void RPC_NotifyReloadStart(int Int_Input)
                    {
                        // Mirror Animation //
                            ((EnemyCharacter) (MasterManager.Instance.CharacterManager.EnemyPlayer)).ForceReloadAnimation(O_Int_LocationIndex);
                    }
                    [PunRPC]
                    private void RPC_NotifyWindhornStart(int Int_Input)
                    {
                        // Stun Enemy //
                            // Clear Values //
                                R_Vec2_StashedLocation = new Vector2();
                                R_Bool_WasMovementCTEnabled = false;
                                R_Flt_MovementCoyoteCounter = 0;
                                R_Bool_IsRelocating = false;
                                ResetAnimBooleans(true, -1); // -1: None / 0: IsHidden? / 1: IsDamaged? / 2: IsShooting? / 3: IsReloading? / 4: IsWindhorning? / 5: IsStunned? / 6: Healing PU / 7: FullReload PU //
                            // Position //
                                int Int_Temp = ((EnemyCharacter)(MasterManager.Instance.CharacterManager.EnemyPlayer)).LocationIndex;
                                O_Int_LocationIndex = (Int_Temp != 5) ?
                                                      Int_Temp :
                                                      2;
                            // Animation //
                                ResetAnimBooleans(null, 5); // -1: None / 0: IsHidden? / 1: IsDamaged? / 2: IsShooting? / 3: IsReloading? / 4: IsWindhorning? / 5: IsStunned? / 6: Healing PU / 7: FullReload PU //
                                ForciblyResetLocation();
                                UpdateAnimator();
                            // Notify //
                                GetComponent<PhotonView>().RPC(nameof(RPC_NotifyStunStart),RpcTarget.Others, O_Int_LocationIndex);
                        // Mirror Animation //
                            ((EnemyCharacter) (MasterManager.Instance.CharacterManager.EnemyPlayer)).ForceWindhornAnimation(O_Int_LocationIndex);
                    }
                    [PunRPC]
                    private void RPC_NotifyStunStart(int Int_Input)
                    {
                        // Mirror Animation //
                            ((EnemyCharacter) (MasterManager.Instance.CharacterManager.EnemyPlayer)).ForceStunAnimation(O_Int_LocationIndex);
                    }
                    [PunRPC]
                    private void RPC_NotifyHealStart(int Int_Input)
                    {
                        // Mirror Animation //
                            ((EnemyCharacter) (MasterManager.Instance.CharacterManager.EnemyPlayer)).ForceHealAnimation(O_Int_LocationIndex);
                    }
                    [PunRPC]
                    private void RPC_NotifyFullReloadStart(int Int_Input)
                    {
                        // Mirror Animation //
                            ((EnemyCharacter) (MasterManager.Instance.CharacterManager.EnemyPlayer)).ForceFullReloadAnimation(O_Int_LocationIndex);
                    }
                    [PunRPC]
                    private void RPC_ForceLocationStart(Vector2 Vec2_Input)
                    {
                        // Mirror Animation //
                            ((EnemyCharacter) (MasterManager.Instance.CharacterManager.EnemyPlayer)).ForceUpdateLocation(Vec2_Input);
                    }
                #endregion Send Notification
            #endregion Network Methods
            #region    Mirror Methods
                #region    Recieve Notification
                    #region    Start
                        public void NotifyStunShowStart(int Int_Input)
                        {
                            // Clear Values //
                                R_Vec2_StashedLocation = new Vector2();
                                R_Bool_WasMovementCTEnabled = false;
                                R_Flt_MovementCoyoteCounter = 0;
                                R_Bool_IsRelocating = false;
                            // Update Anim Values //
                                ResetAnimBooleans(true, 5); // -1: None / 0: IsHidden? / 1: IsDamaged? / 2: IsShooting? / 3: IsReloading? / 4: IsWindhorning? / 5: IsStunned? / 6: Healing PU / 7: FullReload PU //
                                ForciblyResetLocation();
                            // Force Move //
                                R_Vec2_StashedLocation = new Vector2();
                                ForceRepositioning(Int_Input);
                            // Overwrite Values //
                                R_Bool_IsHiding = false;
                            // Animator //
                                UpdateAnimator();
                        }
                        public void NotifyHealStart()
                        {
                            // Heal //
                                I_GBH_Health.Increase();
                        }
                    #endregion Start
                    #region    End
                        public void NotifyDamageEnd(Hashtable Hsh_Input)
                        {
                            // Clear Values //
                                R_Vec2_StashedLocation = new Vector2();
                                R_Bool_WasMovementCTEnabled = false;
                                R_Flt_MovementCoyoteCounter = 0;
                                R_Bool_IsRelocating = false;
                            // Update Anim Values //
                                ResetAnimBooleans(true, -1); // -1: None / 0: IsHidden? / 1: IsDamaged? / 2: IsShooting? / 3: IsReloading? / 4: IsWindhorning? / 5: IsStunned? / 6: Healing PU / 7: FullReload PU //
                                ForciblyResetLocation();
                            // Overwrite Values //
                                R_Bool_IsHiding = (bool) Hsh_Input[IsHiding_KEY];
                                R_Bool_IsShooting = (bool)Hsh_Input[IsShooting_KEY];
                            // Hurt //
                               ((PlayerCharacter) (MasterManager.Instance.CharacterManager.OwnPlayer)).HealthBar.Reduce();
                            // Animator //
                                UpdateAnimator();
                        }
                        public void NotifyShootingEnd()
                        {
                            ResetAnimBooleans(true, -1); // -1: None / 0: IsHidden? / 1: IsDamaged? / 2: IsShooting? / 3: IsReloading? / 4: IsWindhorning? / 5: IsStunned? / 6: Healing PU / 7: FullReload PU //
                            ForciblyResetLocation();
                            UpdateAnimator();
                        }
                        public void NotifyWindhornEnd()
                        {
                            ResetAnimBooleans(true, -1); // -1: None / 0: IsHidden? / 1: IsDamaged? / 2: IsShooting? / 3: IsReloading? / 4: IsWindhorning? / 5: IsStunned? / 6: Healing PU / 7: FullReload PU //
                            ForciblyResetLocation();
                            UpdateAnimator();
                        }
                        public void NotifyStunEnd()
                        {
                            ResetAnimBooleans(true, -1); // -1: None / 0: IsHidden? / 1: IsDamaged? / 2: IsShooting? / 3: IsReloading? / 4: IsWindhorning? / 5: IsStunned? / 6: Healing PU / 7: FullReload PU //
                            ForciblyResetLocation();
                            UpdateAnimator();
                        }
                        public void NotifyReloadingEnd(int Int_Input)
                        {
                            I_Int_BulletCount = (I_Int_BulletCount + Int_Input <= 6) ?
                                                    I_Int_BulletCount + Int_Input : 
                                                    6;
                            I_Image_Cillinder.sprite = I_SpriteA1_Bullets[I_Int_BulletCount];
                            ResetAnimBooleans(true, -1); // -1: None / 0: IsHidden? / 1: IsDamaged? / 2: IsShooting? / 3: IsReloading? / 4: IsWindhorning? / 5: IsStunned? / 6: Healing PU / 7: FullReload PU //
                            ForciblyResetLocation();
                            UpdateAnimator();
                        }        
                        public void NotifyHealEnd()
                        {
                            ResetAnimBooleans(true, -1); // -1: None / 0: IsHidden? / 1: IsDamaged? / 2: IsShooting? / 3: IsReloading? / 4: IsWindhorning? / 5: IsStunned? / 6: Healing PU / 7: FullReload PU //
                            ForciblyResetLocation();
                            UpdateAnimator();
                        }        
                    #endregion End
                #endregion Combat
            #endregion Mirror Methods
        #endregion Custom Methods
        #region Listener Methods
            public void OnPowerUpHit(int Int_Index)
            {
                switch (Int_Index)
                {
                    case 0:
                        ResetAnimBooleans(true, 6); // -1: None / 0: IsHidden? / 1: IsDamaged? / 2: IsShooting? / 3: IsReloading? / 4: IsWindhorning? / 5: IsStunned? / 6: Healing PU / 7: FullReload PU //
                        ForciblyResetLocation();
                        UpdateAnimator();
                        GetComponent<PhotonView>().RPC(nameof(RPC_NotifyHealStart),RpcTarget.Others, O_Int_LocationIndex);
                    return;
                    case 1:
                        ResetAnimBooleans(true, 7); // -1: None / 0: IsHidden? / 1: IsDamaged? / 2: IsShooting? / 3: IsReloading? / 4: IsWindhorning? / 5: IsStunned? / 6: Healing PU / 7: FullReload PU //
                        ForciblyResetLocation();
                        UpdateAnimator();
                        GetComponent<PhotonView>().RPC(nameof(RPC_NotifyFullReloadStart),RpcTarget.Others, O_Int_LocationIndex);
                    return;
                }
            }
        #endregion Custom Methods
        #region Listener Methods
            #region    Callee Methods
                public void OnStartedMoving(Vector2 Vec2_Input)
                {
                    // Valdidation //
Debug.Log
(
"Move?:\n"+
MasterManager.Instance.BulletManager.IsShootOutTime+" || // Stop If Shootout Time //\n"+
R_Bool_WasKilled      +" || // Stop If Dead //\n"+
O_Bool_IsDamaged      +" || // Stop If Damaged //\n"+
O_Bool_IsStunned      +" || // Stop If Afected By A Windhorn //\n"+
R_Bool_IsReloading    +" || // Stop If Reloading //\n"+
R_Bool_IsShooting     +"    // Stop If Shooting //\n"
);
                        #region    Should Proceed [?]
                            if 
                            (
                                MasterManager.Instance.BulletManager.IsShootOutTime || // Stop If Shootout Time //
                                R_Bool_WasKilled      || // Stop If Dead //
                                O_Bool_IsDamaged      || // Stop If Damaged //
                                O_Bool_IsStunned      || // Stop If Afected By A Windhorn //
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
                            // Is Moving to a diferent location ? //
                                if (O_Int_LocationIndex != Int_PotentialLocation)
                                {
                                    ForceRepositioning(Int_PotentialLocation);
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
                                if (Int_Temp != O_Int_LocationIndex)
                                {
                                    R_Bool_WasMovementCTEnabled = true;
                                    R_Flt_MovementCoyoteCounter = I_Flt_MovementCoyoteTime;
                                    R_Vec2_StashedLocation = Vec2_Input;
                                }
                        }
                }
                public void OnStartedShooting() 
                {   
Debug.Log
(
"Shoot?:\n"+
!MasterManager.Instance.BulletManager.IsShootOutTime + " || // Stop If Outside Of Shootout Time //\n"+
R_Bool_IsHiding       + " || // Stop If Hiding //\n" +
R_Bool_WasKilled      + " || // Stop If Dead //\n"+
O_Bool_IsDamaged      + " || // Stop If Damaged //\n"+
O_Bool_IsStunned      + " || // Stop If Afected By A Windhorn //\n"+
R_Bool_IsReloading    + " || // Stop If Reloading //\n"+
R_Bool_IsShooting     + " || // Stop If Shooting //\n"+
!O_Bool_CanShoot      + " || // Stop If Not Allowed To Shoot //\n"+
(I_Int_BulletCount < 1) + "    // Stop If Cillinder Is Empty //"
);
                    // Valdidation //
                        #region    Should Proceed [?]
                            if 
                            (
                                R_Bool_AreActionsBlocked
                            )
                            return;
                            if 
                            (
                                !MasterManager.Instance.BulletManager.IsShootOutTime || // Stop If Outside Of Shootout Time //
                                R_Bool_IsHiding        || // Stop If Hiding //
                                R_Bool_WasKilled       || // Stop If Dead //
                                O_Bool_IsDamaged       || // Stop If Damaged //
                                O_Bool_IsStunned       || // Stop If Afected By A Windhorn //
                                R_Bool_IsReloading     || // Stop If Reloading //
                                R_Bool_IsShooting      || // Stop If Shooting //
                                !O_Bool_CanShoot       || // Stop If Not Allowed To Shoot //
                                I_Int_BulletCount < 1     // Stop If Cillinder Is Empty //
                            )
                            return;
                        #endregion Should Proceed [?] 
                    // Logic //
                        R_Bool_AreActionsBlocked = true;
                    // Animation //
                        ResetAnimBooleans(true, 2); // -1: None / 0: IsHidden? / 1: IsDamaged? / 2: IsShooting? / 3: IsReloading? / 4: IsWindhorning? / 5: IsStunned? / 6: Healing PU / 7: FullReload PU //
                        ForciblyResetLocation();
                        UpdateAnimator();
                    // Spawn Bullet //
                        I_Aim_Own.SpawnBullet();
                        O_Bool_CanShoot = false;
                    // Reduce Bullets //
                        I_Int_BulletCount--;
                        I_Image_Cillinder.sprite = I_SpriteA1_Bullets[I_Int_BulletCount];
                    // Trigger Mirror Animation //
                        GetComponent<PhotonView>().RPC(nameof(RPC_NotifyShootStart),RpcTarget.Others, O_Int_LocationIndex);
                }
                
                public void OnStartedReloading() 
                {
Debug.Log
(
"Reload?:\n"+
!MasterManager.Instance.BulletManager.IsShootOutTime + " || // Stop If Outside Of Shootout Time //\n"+
R_Bool_IsHiding      + " || // Stop If Hiding //\n" +
R_Bool_WasKilled      +" || // Stop If Dead //\n"+
O_Bool_IsDamaged      +" || // Stop If Damaged //\n"+
O_Bool_IsStunned      +" || // Stop If Afected By A Windhorn //\n"+
R_Bool_IsReloading    +" || // Stop If Reloading //\n"+
R_Bool_IsShooting     + " || // Stop If Shooting //\n"+
(I_Int_BulletCount > 5) + "    // Stop If Cillinder Is Full //"
);
                    // Valdidation //
                        #region    Should Proceed [?]
                            if 
                            (
                                R_Bool_AreActionsBlocked
                            )
                            return;
                            if 
                            (
                                !MasterManager.Instance.BulletManager.IsShootOutTime || // Stop If Outside Of Shootout Time //
                                R_Bool_WasKilled       || // Stop If Dead //
                                O_Bool_IsDamaged       || // Stop If Damaged //
                                O_Bool_IsStunned       || // Stop If Afected By A Windhorn //
                                R_Bool_IsShooting      || // Stop If Shooting //
                                I_Int_BulletCount > 5     // Stop If Cillinder Is Full //
                            )
                            return;
                        #endregion Should Proceed [?]
                    //  Logic //
                        R_Bool_AreActionsBlocked = true;
                    // Animation //
                        ResetAnimBooleans(true, 3); // -1: None / 0: IsHidden? / 1: IsDamaged? / 2: IsShooting? / 3: IsReloading? / 4: IsWindhorning? / 5: IsStunned? / 6: Healing PU / 7: FullReload PU //
                        ForciblyResetLocation();
                        UpdateAnimator();
                    // Trigger Mirror Animation //
                        GetComponent<PhotonView>().RPC(nameof(RPC_NotifyReloadStart),RpcTarget.Others, O_Int_LocationIndex);
                }
                public void OnStartedWindhorn() 
                {
Debug.Log
(
"Windhorn?:\n"+
I_GBW_Windhorn.Current != I_GBW_Windhorn.Max + " || // Stop I Windhornbar is empty //\n" +
R_Bool_IsHiding      + " || // Stop If Hiding //\n" +
R_Bool_WasKilled      +" || // Stop If Dead //\n"+
O_Bool_IsDamaged      +" || // Stop If Damaged //\n"+
O_Bool_IsStunned      +" || // Stop If Afected By A Windhorn //\n"+
R_Bool_IsShooting     + " || // Stop If Shooting //\n"+
R_Bool_IsReloading    +" || // Stop If Reloading //\n"
);
                    // Valdidation //
                        #region    Should Proceed [?]
                            if
                            (
                                I_GBW_Windhorn.Current != I_GBW_Windhorn.Max || // Stop I Windhornbar is empty //
                                R_Bool_IsHiding                              || // Stop If Hiding //
                                R_Bool_WasKilled                             || // Stop If Dead //
                                O_Bool_IsDamaged                             || // Stop If Damaged //
                                O_Bool_IsStunned                             || // Stop If Afected By A Windhorn //
                                R_Bool_IsShooting                            || // Stop If Shooting //
                                R_Bool_IsReloading                              // Stop If Reloading //
                            )
                            return;
                        #endregion Should Proceed [?]
                    // Logic //
                        // Animation //
                            ResetAnimBooleans(true, 4); // -1: None / 0: IsHidden? / 1: IsDamaged? / 2: IsShooting? / 3: IsReloading? / 4: IsWindhorning? / 5: IsStunned? / 6: Healing PU / 7: FullReload PU //
                            ForciblyResetLocation();
                            UpdateAnimator();
                        // Trigger Mirror Animation //
                            GetComponent<PhotonView>().RPC(nameof(RPC_NotifyWindhornStart),RpcTarget.Others, O_Int_LocationIndex);
                        // Bar //  
                            I_GBW_Windhorn.Reduce();
                }
            #endregion Callee Methods
        #endregion Listener Methods
    #endregion Methods    
    #region    Animation
        #region    Events
            #region    Start
                public void OwnHideStart()
                {

                }
                public void OwnShowStart()
                {

                }
            #endregion Start
            #region    End
                public void OwnHideOver()
                {
                    if (R_Bool_IsRelocating)
                    {
                        R_Bool_IsRelocating = false;
                        ResetAnimBooleans(true, -1); // -1: None / 0: IsHidden? / 1: IsDamaged? / 2: IsShooting? / 3: IsReloading? / 4: IsWindhorning? / 5: IsStunned? / 6: Healing PU / 7: FullReload PU //
                        UpdateAnimator();
                    }
                    else
                    {
                        if (!R_Bool_HasReachedLocation && (O_Int_LocationIndex == 5))
                            R_Bool_HasReachedLocation = true;
                    }
                }
                public void OwnShowOver()
                {
                    if (!R_Bool_HasReachedLocation)
                         R_Bool_HasReachedLocation = true;
                }
                public void OwnDamageOver()
                {
                    ResetAnimBooleans(true, -1); // -1: None / 0: IsHidden? / 1: IsDamaged? / 2: IsShooting? / 3: IsReloading? / 4: IsWindhorning? / 5: IsStunned? / 6: Healing PU / 7: FullReload PU //
                    ForciblyResetLocation();
                    UpdateAnimator();
                }
                public void OwnShootOver()
                {
                    ResetAnimBooleans(true, -1); // -1: None / 0: IsHidden? / 1: IsDamaged? / 2: IsShooting? / 3: IsReloading? / 4: IsWindhorning? / 5: IsStunned? / 6: Healing PU / 7: FullReload PU //
                    ForciblyResetLocation();
                    UpdateAnimator();
                }
            #endregion End
        #endregion Events
        #region    Reusables
            public void ResetAnimBooleans(bool? B_Input, int Int_Input) // -1: None / 0: IsHidden? / 1: IsDamaged? / 2: IsShooting? / 3: IsReloading? / 4: IsWindhorning? / 5: IsStunned? / 6: Healing PU / 7: FullReload PU //
            {
                if (B_Input != null)
                    R_Bool_HasReachedLocation = (bool) B_Input;
                // Position? //
                    R_Bool_IsHiding        = (Int_Input == 0) ? 
                                             true : false;
                // State? //
                    O_Bool_IsDamaged       = (Int_Input == 1) ?
                                             true : false;
                    O_Bool_IsStunned       = (Int_Input == 5) ?
                                             true : false;
                // Actions? //
                    R_Bool_IsShooting      = (Int_Input == 2) ?
                                             true : false;
                    R_Bool_IsReloading     = (Int_Input == 3) ?
                                             true : false;
                    R_Bool_IsWindhorning   = (Int_Input == 4) ?
                                             true : false;
                // Power Ups? //
                    O_Bool_IsHealing       = (Int_Input == 6) ?
                                             true : false;
                    R_Bool_IsFullReloading = (Int_Input == 7) ?
                                             true : false;
            }
            public void UpdateAnimator()
            {
                // Values //
                    I_Anim_Character.SetBool("IsHidden"     , R_Bool_IsHiding);
                    I_Anim_Character.SetBool("IsDamaged"    , O_Bool_IsDamaged);
                    I_Anim_Character.SetBool("IsShooting"   , R_Bool_IsShooting);
                    I_Anim_Character.SetBool("IsReloading"  , R_Bool_IsReloading);
                    I_Anim_Character.SetBool("IsWindhorning", R_Bool_IsWindhorning);
                    I_Anim_Character.SetBool("IsStunned"    , O_Bool_IsStunned);
                    I_Anim_Character.SetInteger("Location"  , O_Int_LocationIndex);
                    I_Anim_Character.SetInteger("PowerUp"   , (O_Bool_IsHealing) ?
                                                                 1 :
                                                                 (R_Bool_IsFullReloading) ?
                                                                    2 :
                                                                    0
                                               );
                // Proceed //
                    I_Anim_Character.speed = 0f;
                    I_Anim_Character.Update(0f);
                    I_Anim_Character.speed = 1f;
            }
            public void ForciblyResetLocation()
            {
                string Str_Temp = (I_Anim_Character.GetCurrentAnimatorClipInfo(0))[0].clip.name;
                O_Int_LocationIndex = (Str_Temp.Substring(Math.Max(0, Str_Temp.Length - 2))) switch
                {
                    "LL" => 0,   // Bottom Left Corner  //
                    "TL" => 1,   // Top Left Corner     //
                    "TM" => 2,   // Top Middle Corner   //
                    "TR" => 3,   // Top Right Corner    //
                    "LR" => 4,   // Bottom Right Corner //
                    _ => 5,      // Bottom (Hide)       //
                };
                R_Vec2_StashedLocation = new Vector2();
            }
        #endregion Reusables
    #endregion Animation
}
