using UnityEngine;

using UnityEngine;
using System.Collections.Generic;
using static CustomExtension.ArrayExtensions;
using Photon.Pun;
using Photon.Realtime;
using System.Linq;
using UnityEngine.InputSystem;
using UnityEngine.UI;


#region    "using" Script Clarification
    using Hashtable = ExitGames.Client.Photon.Hashtable;
#endregion "using" Script Clarification

public class ShootTimer : MonoBehaviour
{
    #region    Variables
        #region    Menu
            [Header(" Timer Settings")]
                private float Flt_Timer;
                private float Flt_ElapsedTimer;
                private float Flt_CurrenSeconds;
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
                string Time_KEY = "Time_KEY";
                string Ticks_KEY = "Ticks_KEY";
                string UserID_KEY = "UserID_KEY";
                string ActionIndex_KEY = "ActionIndex_KEY";
                Hashtable[] HshA1_Action = {new Hashtable(), new Hashtable()}; // Master / Client //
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
                    Flt_ElapsedTimer = 0;
                    Flt_CurrenSeconds = 0;
                    I_BML_Timer.Overwrite(Flt_TrueTimer.ToString("000"));
            }
            #pragma warning disable CS1998
            public async void OnFixedUpdate(float Flt_FixedDT)
            #pragma warning restore CS1998
            {
                // Switch //
                    if (PhotonNetwork.IsMasterClient)
                    { 
                        // Timer //
                            Flt_Timer += Flt_FixedDT;
                        // Switch //
                            if (Flt_Timer >= 1)
                            {   
                                    Flt_Timer -= 1;
                                    Flt_TrueTimer--;
                                // Actions //
                                    GetComponent<PhotonView>().RPC(nameof(RPC_AlertWinnerToAll),RpcTarget.MasterClient, 
                                                                                                                ((HshA1_Action[0].Count == 0) && (HshA1_Action[1].Count == 0)) ? 
                                                                                                                    0 :                 // TIE //
                                                                                                                    ((HshA1_Action[0].Count != 0) && (HshA1_Action[1].Count == 0)) ?
                                                                                                                        1 :             // MASTER //
                                                                                                                        ((HshA1_Action[0].Count == 0) && (HshA1_Action[1].Count != 0)) ?
                                                                                                                            2 :         // CLIENT //
                                                                                                                            ((double)HshA1_Action[0][Time_KEY] == (double)HshA1_Action[1][Time_KEY]) ?
                                                                                                                                0 :     // TIE //
                                                                                                                                ((double)HshA1_Action[0][Time_KEY] < (double)HshA1_Action[1][Time_KEY]) ?
                                                                                                                                    1 : // MASTER //
                                                                                                                                    2   // CLIENT //
                                                                                                             );
                int intt = ((HshA1_Action[0].Count == 0) && (HshA1_Action[1].Count == 0)) ?
                                                                                                0 :                 // TIE //
                                                                                                ((HshA1_Action[0].Count != 0) && (HshA1_Action[1].Count == 0)) ?
                                                                                                    1 :             // MASTER //
                                                                                                    ((HshA1_Action[0].Count == 0) && (HshA1_Action[1].Count != 0)) ?
                                                                                                        2 :         // CLIENT //
                                                                                                        ((double)HshA1_Action[0][Time_KEY] == (double)HshA1_Action[1][Time_KEY]) ?
                                                                                                            0 :     // TIE //
                                                                                                            ((double)HshA1_Action[0][Time_KEY] < (double)HshA1_Action[1][Time_KEY]) ?
                                                                                                                1 : // MASTER //
                                                                                                                2;   // CLIENT //
                                    Debug.Log("EEE: "+ intt);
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
            public void RPC_AlertActionToMaster(Hashtable Hsh_Input)
            {
                int Int_ID = (int) Hsh_Input[UserID_KEY];
                if (Int_ID == PhotonNetwork.LocalPlayer.ActorNumber) // MASTER //
                { if (HshA1_Action[0].Count == 0) HshA1_Action[0] = Hsh_Input; }
                else                                                 // CLIENT //
                { if (HshA1_Action[1].Count == 0) HshA1_Action[1] = Hsh_Input; }  
                Debug.Log("DDD");
            }
            [PunRPC]
            private void RPC_AlertWinnerToAll(int Int_ID)
            {
                if (PhotonNetwork.IsMasterClient)
                    HshA1_Action = new Hashtable[]{new Hashtable(), new Hashtable()};
                switch (Int_ID)
                {
                    case 0:
                Debug.Log("AAA");
                    break;
                    case 1:
                Debug.Log("BBB");
                if (PhotonNetwork.IsMasterClient)
                            GetComponent<PhotonView>().RPC(nameof(EnemyCharacter.RPC_Damage), RpcTarget.MasterClient);
                    break;
                    case 2:
                Debug.Log("CCC");
                if (!PhotonNetwork.IsMasterClient)
                            GetComponent<PhotonView>().RPC(nameof(EnemyCharacter.RPC_Damage), RpcTarget.Others);
                    break;
                }
            }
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