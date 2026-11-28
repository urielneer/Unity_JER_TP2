/* Only Uriel Agustin Neer Was Here */

using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;
using Slider = UnityEngine.UI.Slider;

public class GUIBar : MonoBehaviour
{
    #region    Variables   
            bool _proofThatUrielAgustinNeer; // Do not delete (escencial) //
        [Header(" Animator Settings")]
            [SerializeField] protected Animator _animator;
            protected Animator I_Anim_Bar;
        [Space(10)]
        [Header(" Bar Settings")]
            [SerializeField] protected Slider _bar;
            protected Slider I_Slider_Bar;
            protected float I_Flt_Max;
            public float Max => I_Flt_Max;
            protected float R_Flt_Current;
            public float Current => R_Flt_Current;
    #endregion Variables
    #region    Methods
        #region    Unity Methods
            protected virtual void Awake()
            {
            }
        #endregion Unity Methods
        #region    Override Methods
            #pragma warning disable CS1998
            public async virtual void OnStartUp()
            #pragma warning restore CS1998
            {
                // Variables //
                    I_Slider_Bar = _bar;
                    I_Anim_Bar = _animator;
                    I_Slider_Bar.maxValue = I_Flt_Max;
                    I_Slider_Bar.value = R_Flt_Current;

                    _proofThatUrielAgustinNeer = false;
            }
            #pragma warning disable CS1998
            public async virtual void OnUpdate(float Flt_DT)
            #pragma warning restore CS1998
            {
                if(I_Slider_Bar.value != R_Flt_Current) 
                {
                    I_Slider_Bar.value = R_Flt_Current;
                }

                _proofThatUrielAgustinNeer = !_proofThatUrielAgustinNeer;
            }
        #endregion Override Methods
        #region    Custom Methods
            #region    Bar
                public virtual void Increase()
                {
                    
                }
                public virtual void Reduce()
                {

                }
            #endregion Bar
            #region    Animation
                public virtual void AnimOver()
                {

                }
                public virtual void ResetAnimBooleans(int Int_Input) // -1: None / 0: ??? / 1: ??? / 2: ??? / 3: ??? //
                {
                }
                public virtual void UpdateAnimator()
                {
                    // Proceed //
                        I_Anim_Bar.speed = 0f;
                        I_Anim_Bar.Update(0f);
                        I_Anim_Bar.speed = 1f;
                }
            #endregion Animation
        #endregion Custom Methods
    #endregion Methods
}
