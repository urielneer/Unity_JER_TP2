using UnityEngine;

public class GUIBar_Windhorn : GUIBar
{
    #region    Variables
        [Header(" Animator Settings")]
            [SerializeField] protected Animator _animator;
            protected Animator I_Anim_Bar;
        private bool Bool_IsEnemyHiding;
        public bool IsEnemyHiding => Bool_IsEnemyHiding;
        private bool Bool_WasWindhornUsed;
        public bool WasWindhornUsed => Bool_WasWindhornUsed;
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
                Debug.Log(LiveOpsManager.Instance.MaxHealth);
                Debug.Log(MasterManager.Instance.CharacterManager.MaxHealth);
                I_Flt_Max = MasterManager.Instance.CharacterManager.MaxHealth;
                R_Flt_Current = 0;
                I_Anim_Bar = _animator;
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
                
                if (((EnemyCharacter)(MasterManager.Instance.CharacterManager.EnemyPlayer)).IsHiding)
                    Increase();
                ResetAnimBooleans(-1); // -1: None / 0: IsDamaged / 1: IsDead / 2: IsHealing / 3: ??? //
                UpdateAnimator();
            }
        #endregion Override Methods
        #region    Custom Methods
            #region    Bar
                public override void Increase()
                {
                    base.Increase();
                    if (R_Flt_Current >= 0)
                    {
                        ResetAnimBooleans(0); // -1: None / 0: IsEnemyHiding / 1: WasWindhornUsed / 2: ??? //
                        R_Flt_Current += MasterManager.Instance.CharacterManager.WindhornRegen;
                    }
                    else
                        ResetAnimBooleans(-1); // -1: None / 0: IsEnemyHiding / 1: WasWindhornUsed / 2: ??? //
                    UpdateAnimator();
                }
                public override void Reduce()
                {
                    base.Reduce();
                    R_Flt_Current = 0;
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
                public void WindhornEmptyOver()
                {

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
                        I_Anim_Bar.SetBool("IsEnemyHiding", Bool_IsEnemyHiding);
                        I_Anim_Bar.SetBool("WasWindhornUsed", Bool_WasWindhornUsed);
                    // Proceed //
                        I_Anim_Bar.speed = 0f;
                        I_Anim_Bar.Update(0f);
                        I_Anim_Bar.speed = 1f;
                    base.UpdateAnimator();  
                }
            #endregion Animation
        #endregion Custom Methods
    #endregion Methods
}
