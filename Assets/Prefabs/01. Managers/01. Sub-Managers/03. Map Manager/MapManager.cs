using UnityEngine;
using Photon.Pun;
using System.Threading.Tasks;
using Photon.Realtime;
using ExitGames.Client.Photon;
using UnityEngine.SceneManagement;
using static CustomExtension.ArrayExtensions;

#region    ...
#endregion ...

#region    "using" Script Clarification
    using Hashtable = ExitGames.Client.Photon.Hashtable;
#endregion "using" Script Clarification

public class MapManager : BaseManager<MapManager> 
{
    #region    Variables
        [Header(" LiveOps")]
            float[] IO_Flt_PowerUpSpeedLimits;
            public float[] PowerUpSpeedLimits => IO_Flt_PowerUpSpeedLimits;
            float[] IO_Flt_PowerUpLifeLimits;
            public float[] PowerUpLifeLimits => IO_Flt_PowerUpLifeLimits;
        [Space(10)]
        [Header(" Misc")]
            #region    Tiles
                [SerializeField] private Transform _powerUpContainer;
                private Transform I_Trfm_PowerUpContainer;
            #endregion Tiles
            #region    Async Wait
                TaskCompletionSource<bool> R_Bool_StartupCompleted; 
                TaskCompletionSource<bool> R_Bool_AllPlayersFinished; 
                TaskCompletionSource<bool> R_Bool_MasterStartupCompleted;
                int R_Int_PlayersRemaining;
            #endregion Async Wait
    #endregion Variables
    #region    Methods
        #region    Unity Methods
            protected override void Awake()
            {
                // Singleton Operations //
                    base.Awake();
            }
        #endregion Unity Methods
        #region    Override Methods
            public async override void OnStartUp()
            { 
                // Variables //
                    I_Trfm_PowerUpContainer = _powerUpContainer;
                // Resume Base //
                    base.OnStartUp();
                // Scene dependant Behaviour //
                    switch (SceneManager.GetActiveScene().buildIndex) 
                    {
                        case 0:
                            // Menu Manager Communication - Change to Loading //
                                MasterManager.Instance.MenuManager.OpenMenu("LoadingMenu");
                        break;
                        case 1: // Level //
                            I_Trfm_PowerUpContainer.GetComponent<PowerUpContainer>().OnStartUp();
                            

                            // Async Variables //
                                R_Bool_StartupCompleted = new TaskCompletionSource<bool>();
                                R_Bool_AllPlayersFinished = new TaskCompletionSource<bool>();
                                R_Bool_MasterStartupCompleted = new TaskCompletionSource<bool>();
                                R_Int_PlayersRemaining = PhotonNetwork.CurrentRoom.PlayerCount;
                            // Menu Manager Communication - Change to Loading //
                                MasterManager.Instance.MenuManager.OpenMenu("LoadingMenu");
                            // NetworkManager - PUN Network Code //
                                if (PhotonNetwork.IsMasterClient)
                                {
                                    // Master //
                                        // Remove Self From Countdown //
                                            ReduceCountdown();                                            
                                    // MenuManager - Switch Screen //
                                        MasterManager.Instance.MenuManager.OpenMenu("HUD"); 
                                        // Async Await - Wait For "All Loads" //
                                            // Wait //
                                                bool Bool_Success = await R_Bool_AllPlayersFinished.Task;
                                            // Inform Completion //
                                                MasterWaitCompleted();
                                        // Proceed //
                                                MasterManager.Instance.StartUpProceed();

                                    Debug.Log("[Map Manager] Status: Master Generated Map");
                                }
                                else
                                { 
                                    LoadMap();
                                    // Clients //
                                        // Async Await - Wait For "Load" //
                                            // Wait //
                                                bool Bool_Success1 = await R_Bool_StartupCompleted.Task;
                                            // Inform Completion //
                                                ReduceClientLoadCounter();
                                        // Async Await - Wait For Master //
                                            // Wait //
                                                bool Bool_Success2 = await R_Bool_MasterStartupCompleted.Task;
                                            // Inform Completion //
                                                ReduceClientLoadCounter();
                                        // Proceed //
                                            MasterManager.Instance.MenuManager.OpenMenu("HUD"); 
                                                MasterManager.Instance.StartUpProceed();

                                    Debug.Log("[Map Manager] Status: Client Loaded Map");
                                }

                        break;
                    }
            }
            public override void OnFixedUpdate(float Flt_FixedDT)
            {
                // Resume Base //
                    base.OnFixedUpdate(Flt_FixedDT);
                // Scene dependant Behaviour //
                    switch (SceneManager.GetActiveScene().buildIndex) 
                    {
                        case 0:
                        break;
                        case 1: // Level //
                            I_Trfm_PowerUpContainer.GetComponent<PowerUpContainer>().OnFixedUpdate(Flt_FixedDT);
                        break;
                    }
            }
        #endregion Override Methods
        #region    Custom Methods
            #region    Regular Methods
                public void LiveOpsRequest(float[] FltA1_PowerUpSpeedLimits, float[] FltA1_PowerUpLifeLimits)
                {
                    IO_Flt_PowerUpSpeedLimits = FltA1_PowerUpSpeedLimits;
                    IO_Flt_PowerUpLifeLimits = FltA1_PowerUpLifeLimits;
                }
                public void LoadMap()
                {
                    #region    Spawn Map
                        R_Bool_StartupCompleted?.TrySetResult(true);
                    #endregion Spawn Map
                }
                public void ReduceCountdown() 
                {
                    R_Int_PlayersRemaining--;
                    if (R_Int_PlayersRemaining == 0) { R_Bool_AllPlayersFinished?.TrySetResult(true); }
                }
                public void MatserStartUpCompleted()
                {
                    R_Bool_MasterStartupCompleted?.TrySetResult(true);
                }
                public void ReduceClientLoadCounter()
                {
                    GetComponent<PhotonView>().RPC(nameof(RPC_ReduceClientLoadCounter), RpcTarget.MasterClient); 
                }
                public void MasterWaitCompleted()
                {
                    GetComponent<PhotonView>().RPC(nameof(RPC_MasterWaitCompleted), RpcTarget.All); 
                }
                public void UpdateAllMapManagers(Hashtable Hsh_MapKeys)
                {
                    GetComponent<PhotonView>().RPC(nameof(RPC_ForceMapUpdateToClients), RpcTarget.All, Hsh_MapKeys); 
                }
            #endregion Regular Methods
            #region    PUN          
                #region    RPC
                    #region    Await
                        [PunRPC]
                        private void RPC_ForceMapUpdateToClients(Hashtable Hsh_Properties)
                        {
                            if (!PhotonNetwork.IsMasterClient)
                            {                        
                                // Load Map //
                                    MasterManager.Instance.MapManager.LoadMap();
                                // MenuManager - Switch Screen //
                                    MasterManager.Instance.MenuManager.OpenMenu("HUD"); 
                            }
                        }
                        [PunRPC]
                        private void RPC_ReduceClientLoadCounter()
                        {
                            if (PhotonNetwork.IsMasterClient)
                            {
                                    MasterManager.Instance.MapManager.ReduceCountdown();     
                            }
                        }
                        [PunRPC]
                        private void RPC_MasterWaitCompleted()
                        {
                            if (!PhotonNetwork.IsMasterClient)
                            {
                                    MasterManager.Instance.MapManager.MatserStartUpCompleted();     
                            }
                        }
                    #endregion Await 
                #endregion RPC
            #endregion PUN
        #endregion Custom Methods
            
    #endregion Methods
}
