using UnityEngine;

using UnityEngine;
using System.Collections.Generic;
using static CustomExtension.ArrayExtensions;
using Photon.Pun;
using Photon.Realtime;
using System.Linq;
using UnityEngine.InputSystem;
using UnityEngine.UI;

#region    ...
#endregion ...

public class ShootTimer : MonoBehaviour
{
    #region    Variables
        #region    Menu
            [Header(" Timer Settings")]
                private float Flt_Timer;
                private float Flt_TrueTimer;
                private bool Bool_ShootoutTime;
                [Space(10)]
            [Header(" Appearance")]
                [SerializeField] private BaseMenuLabel _timer;     
                private BaseMenuLabel I_BML_Timer;
                [SerializeField] private UnityEngine.UI.Image _image;     
                private UnityEngine.UI.Image I_Image_Background;
                [SerializeField] private Sprite[] _backgrounds;
                private Sprite[] I_SpriteA1_Backgrounds;
        #endregion Menu
        #region    Manager-To-Manager Data
        #endregion Manager-To-Manager Data
    #endregion Variables
    #region    Methods
        #region    Unity Methods
            void Awake()
            {
            }
        #endregion Unity Methods
        #region    Override Methods
            #pragma warning disable CS1998
            public async void OnStartUp()
            #pragma warning restore CS1998
            {
                // Variables //
                    Bool_ShootoutTime = false;
                    I_BML_Timer = _timer;  
                    I_Image_Background = _image; 
                    I_SpriteA1_Backgrounds = _backgrounds;

                    MasterManager.Instance.BulletManager.ShootOutUpdate(Bool_ShootoutTime);
                    I_Image_Background.sprite = I_SpriteA1_Backgrounds[(!Bool_ShootoutTime) ? 0 : 1];
                    Flt_TrueTimer = (!Bool_ShootoutTime) ?
                                        MasterManager.Instance.BulletManager.RelocationWait :
                                        MasterManager.Instance.BulletManager.ShootoutWait;
                    Flt_Timer = 0;

                    I_BML_Timer.Overwrite(Flt_TrueTimer.ToString("000"));
            }
            #pragma warning disable CS1998
            public async void OnFixedUpdate(float Flt_FixedDT)
            #pragma warning restore CS1998
            {
                if (PhotonNetwork.IsMasterClient)
                { 
                    // Timer //
                        Flt_Timer += Flt_FixedDT;
                    // Switch //
                        if (Flt_Timer >= 1)
                        {   
                            Flt_Timer -= 1;
                            Flt_TrueTimer--;
                        }
                        if (Flt_TrueTimer <= 0)
                        {
                            // Switch // 
                                Bool_ShootoutTime = !Bool_ShootoutTime;
                                MasterManager.Instance.BulletManager.ShootOutUpdate(Bool_ShootoutTime);
                                I_Image_Background.sprite = I_SpriteA1_Backgrounds[(!Bool_ShootoutTime) ? 0 : 1];
                            // Counter //     
                                Flt_TrueTimer = (!Bool_ShootoutTime) ?
                                                    MasterManager.Instance.BulletManager.RelocationWait :
                                                    MasterManager.Instance.BulletManager.ShootoutWait;
                                Flt_Timer = 0;
                                GetComponent<PhotonView>().RPC(nameof(RPC_SynchronizeSwitch), RpcTarget.Others, Bool_ShootoutTime);
                        }
                    GetComponent<PhotonView>().RPC(nameof(RPC_SynchronizeTimer), RpcTarget.Others, Flt_TrueTimer);
                    I_BML_Timer.Overwrite(Flt_TrueTimer.ToString("000"));
                }
            }
        #endregion Override Methods
        #region    PUN 
            [PunRPC]
            public void RPC_SynchronizeTimer(float Flt_Input)
            {
                if (!PhotonNetwork.IsMasterClient)
                { 
                    Flt_TrueTimer = Flt_Input;
                    I_BML_Timer.Overwrite(Flt_TrueTimer.ToString("000"));
                }
            }    
            [PunRPC]
            public void RPC_SynchronizeSwitch(bool Bool_Input)
            {
                if (!PhotonNetwork.IsMasterClient)
                { 
                    Bool_ShootoutTime = Bool_Input;
                    MasterManager.Instance.BulletManager.ShootOutUpdate(Bool_ShootoutTime);
                    I_Image_Background.sprite = I_SpriteA1_Backgrounds[(!Bool_ShootoutTime) ? 0 : 1];
                    
                    Flt_TrueTimer = (!Bool_ShootoutTime) ?
                                        MasterManager.Instance.BulletManager.RelocationWait :
                                        MasterManager.Instance.BulletManager.ShootoutWait;
                    Flt_Timer = 0;
                }
            }    
        #endregion PUN 
    #endregion Methods
}