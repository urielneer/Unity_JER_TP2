using UnityEngine;

public class GUIBar_Windhorn : GUIBar
{
    #region    Variables
        private bool Bool_IsEnemyHiding;
        public bool IsEnemyHiding => Bool_IsEnemyHiding;
        private bool Bool_WasWindhornUsed;
        public bool WasWindhornUsed => Bool_WasWindhornUsed;
        [SerializeField] float _waitTime;
        private float Flt_WaitTime;
        private float Flt_Timer;
    #endregion Variables
    #region    Methods
        #region    Unity Methods
            protected override void Awake()
            {
                base.Awake();
            }
        #endregion Unity Methods
        #region    Override Methods
            #pragma warning disable CS1998
            public async override void OnStartUp()
            #pragma warning restore CS1998
            {
                I_Flt_Max = MasterManager.Instance.LiveOpsManager.MaxWindhorn;
                R_Flt_Current = 1;
                Flt_WaitTime = _waitTime;
                Flt_Timer = 0;
                base.OnStartUp();
                ResetAnimBooleans(-1); // -1: None / 0: IsDamaged / 1: IsDead / 2: IsHealing / 3: ??? //
                UpdateAnimator();
                // Variables //
            }
            #pragma warning disable CS1998
            public async override void OnUpdate(float Flt_DT)
            #pragma warning restore CS1998
            {
                base.OnUpdate(Flt_DT);
                // Timer //
                    Flt_Timer += Flt_DT;
                // Increase On Enemy Hide //
                    if (
                        // Is Hiding //
                            (((EnemyCharacter)(MasterManager.Instance.CharacterManager.EnemyPlayer)).IsHiding && ((EnemyCharacter)(MasterManager.Instance.CharacterManager.EnemyPlayer)).HasReachedLocation) && 
                        // A Second Passed? // 
                            (Flt_Timer >= Flt_WaitTime)
                        )
                    {
                        Increase();
                        ResetAnimBooleans(-1); // -1: None / 0: IsDamaged / 1: IsDead / 2: IsHealing / 3: ??? //
                        UpdateAnimator();
                        Flt_Timer -= Flt_WaitTime;
                    }
            }
        #endregion Override Methods
        #region    Custom Methods
            #region    Bar
                public override void Increase()
                {
                    base.Increase();
                    if (R_Flt_Current < I_Flt_Max)
                        ResetAnimBooleans(0); // -1: None / 0: IsEnemyHiding / 1: WasWindhornUsed / 2: ??? //
                    R_Flt_Current = (R_Flt_Current >= I_Flt_Max) ?
                                        (I_Flt_Max) :
                                        R_Flt_Current + MasterManager.Instance.LiveOpsManager.WindhornRegen;
                    
                    UpdateAnimator();
                }
                public override void Reduce()
                {
                    base.Reduce();
                    R_Flt_Current = 1;
                    ResetAnimBooleans(1); // -1: None / 0: IsEnemyHiding / 1: WasWindhornUsed / 2: ??? //
                    UpdateAnimator();
                }
            #endregion Bar
            #region    Animation
                public override void AnimOver()
                {
                    base.AnimOver();
                    ResetAnimBooleans(-1); // -1: None / 0: IsDamaged / 1: IsDead / 2: IsHealing / 3: ??? //
                    UpdateAnimator();
                }
                public override void ResetAnimBooleans(int Int_Input) // -1: None / 0: IsEnemyHiding / 1: WasWindhornUsed / 2: ??? //
                {
                    Bool_IsEnemyHiding = (Int_Input == 0) ?
                                        true : false;
                    Bool_WasWindhornUsed    = (Int_Input == 1) ?
                                        true : false;
                }
                public override void UpdateAnimator()
                {
                    I_Anim_Bar = _animator;
                    I_Anim_Bar.SetBool("IsEnemyHiding", Bool_IsEnemyHiding);
                    I_Anim_Bar.SetBool("WasWindhornUsed", Bool_WasWindhornUsed);
                    base.UpdateAnimator();  
                }
            #endregion Animation
        #endregion Custom Methods
    #endregion Methods
}
