using UnityEngine;
using System.Collections.Generic;
using static CustomExtension.ArrayExtensions;
using Photon.Pun;
using Photon.Realtime;
using System.Linq;

#region    ...
#endregion ...

public class NetworkManager : BaseManager<NetworkManager>
{
    #region    Variables
        #region    Menu
            
        #endregion Menu
        #region    Manager-To-Manager Data
            private bool O_Bool_IsStatusOn = false;
            private bool R_Bool_KeepErrorOpen = false;
            public bool IsStatusOn => O_Bool_IsStatusOn;
        #endregion Manager-To-Manager Data
    #endregion Variables
    #region    Methods
        #region    Unity Methods
            protected override void Awake()
            {
                // Singleton Operations //
                    base.Awake();
                // Variables //
            }
        #endregion Unity Methods
        #region    Override Methods
            #pragma warning disable CS1998
            public async override void OnStartUp()
            #pragma warning restore CS1998
            {
                if (!IsStatusOn)
                {
                    // Resume Base //
                        base.OnStartUp();
                    // Log On //
                        MasterManager.Instance.MenuManager.OpenMenu("LoadingMenu");
                        PhotonNetwork.OfflineMode = false;
                        PhotonNetwork.ConnectUsingSettings();
                        PhotonNetwork.SendRate = 30;
                        PhotonNetwork.SerializationRate = 30;
                        // Timeout por defecto de Photon (10 s). Con 2 s el Lag Simulator generaba desconexiones falsas //
                        PhotonNetwork.NetworkingClient.LoadBalancingPeer.DisconnectTimeout = 10000;
                        // Seguir enviando keep-alive si la ventana pierde foco (alt-tab en la defensa) //
                        PhotonNetwork.KeepAliveInBackground = 30f;
                    // Reconexion - Asegurar que exista el servicio //
                        PhotonSeamlessReconnection.EnsureExists(this.gameObject);
                        O_Bool_IsStatusOn = true;
                        Debug.Log("[Network Manager] Status: 'On'");
                }
            }
        #endregion Override Methods
        #region    PUN Methods
            #region    Title Room
                public override void OnConnectedToMaster()
                {
                    // Si estamos en medio de una reconexion, la maneja PhotonSeamlessReconnection //
                        if (PhotonSeamlessReconnection.IsReconnecting) return;
                    // PUN //
                        PhotonNetwork.JoinLobby();
                        PhotonNetwork.AutomaticallySyncScene = true;
                    // Menu Manager Communication - Change to Title (salvo que estemos mostrando un error) //
                        if (R_Bool_KeepErrorOpen) R_Bool_KeepErrorOpen = false;
                        else MasterManager.Instance.MenuManager.OpenMenu("TitleMenu");
                    Debug.Log("[Network Manager] Status: 'Joined Master'");
                }
                public override void OnJoinedLobby()
                {
                    Debug.Log("[Network Manager] Status: 'Joined Lobby'");
                }
            #endregion Title Room
            #region    Find Room
                public override void OnJoinedRoom()
                {
                    // Reingreso por reconexion: NO volver a armar la sala de espera //
                        if (PhotonSeamlessReconnection.IsReconnecting) return;
                    // Guardar la sala para poder reingresar si se corta //
                        PhotonSeamlessReconnection.Instance?.SetTargetRoom(PhotonNetwork.CurrentRoom.Name);
                    // Menu Manager Communication //
                        // Variables //
                            MenuTypeWaitingRoom Ctm_MTWR_Reference = (MasterManager.Instance.MenuManager.GetMenuReference("WaitingRoom")).gameObject.GetComponent<MenuTypeWaitingRoom>();
                        // Update Room Name //
                            Ctm_MTWR_Reference.SetUpRoom();
                            Ctm_MTWR_Reference.JoinRoom();
                    Debug.Log("[Network Manager] Status: 'Joined room'");
                }
                public override void OnRoomListUpdate(List<RoomInfo> Lst_PUNRI_RoomList)
                { 
                    // Menu Manager Communication - Update List //
                        MenuTypeFindRoom Ctm_MTFR_Reference = (MasterManager.Instance.MenuManager.GetMenuReference("FindRoomMenu")).gameObject.GetComponent<MenuTypeFindRoom>();                 
                        Ctm_MTFR_Reference.ClearRoomList();
                        Ctm_MTFR_Reference.UpdateList(Lst_PUNRI_RoomList);
                    Debug.Log("[Network Manager] Status: 'Updated List'");
                }
            #endregion Find Room
            #region    Waiting Room
                public override void OnPlayerEnteredRoom(Player PUNPl_NewPlayer)
                {
                    Debug.Log("[Network Manager] Status: 'Player Entered Room'");
                }
                public override void OnPlayerLeftRoom(Player PUNPl_OtherPlayer) // ANYONE LEAVES THE ROOM //
                {
                    // Variables //
                        MenuTypeWaitingRoom Ctm_MTWR_Reference = (MasterManager.Instance.MenuManager.GetMenuReference("WaitingRoom")).gameObject.GetComponent<MenuTypeWaitingRoom>();
                    // Menu Manager Communication //
                        // Update Room //
                            Ctm_MTWR_Reference.SetUpRoom();
                    Debug.Log("[Network Manager] Status: 'Player Left Room' (inactivo: " + PUNPl_OtherPlayer.IsInactive + ")");
                    // El manejo de desconexion en partida (pausa / victoria por abandono) lo hace el GameManager //
                }
                public override void OnLeftRoom() // CURRENT PLAYER LEAVES THE ROOM //
                {
                    Debug.Log("[Network Manager] Status: 'Left Room'");
                    // Photon tambien llama a OnLeftRoom cuando se CORTA la conexion. //
                    // En ese caso no volvemos al menu: intentamos reconectar sin perder la partida //
                        if (!PhotonSeamlessReconnection.IsManualLeave) return;
                    // Volver al menu principal //
                        MasterManager.Instance.GameManager.ShowCursor();
                        ReturnToTitle();
                }
            #endregion Waiting Room
            #region    Error Room
                public override void OnCreateRoomFailed(short Shrt_ReturnCode, string Str_Message)
                {
                    // Menu Manager Communication - Change to Loading //
                        ShowError(Str_Message);
                    Debug.Log("[Network Manager] Status: 'ERROR FOUND!: "+Str_Message+"'");
                }
            #endregion Error Room
        #endregion PUN Methods
        #region    Custom Methods
            // Muestra la pantalla de error con un mensaje. Se usa tambien desde la reconexion //
            public void ShowError(string Str_Message)
            {
                MasterManager.Instance.GameManager.ShowCursor();
                MasterManager.Instance.MenuManager.OpenMenu("ErrorMenu");
                BaseMenuType Ctm_BMT_Error = MasterManager.Instance.MenuManager.GetMenuReference("ErrorMenu");
                if (Ctm_BMT_Error != null && Ctm_BMT_Error.TryGetComponent<MenuTypeError>(out MenuTypeError Ctm_MTE_Error))
                    Ctm_MTE_Error.PrintError(Str_Message);
            }
            // Vuelta al menu principal cuando se perdio la partida definitivamente //
            public void ForceReturnToTitle(string Str_Reason)
            {
                PhotonSeamlessReconnection.MarkManualLeave();
                if (PhotonNetwork.InRoom) PhotonNetwork.LeaveRoom();
                GameResultScreen.Hide();
                if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex != 0)
                    UnityEngine.SceneManagement.SceneManager.LoadScene(0);
                ShowError(Str_Reason);
                R_Bool_KeepErrorOpen = true;
            }
            public void StartGame()
            {
                // PUN //
                    PhotonNetwork.LoadLevel(1);
                // Lock Room Mid Game //
                    PhotonNetwork.CurrentRoom.IsOpen = false;
            }
            public void EndGame()
            {
                // PUN //
                    PhotonNetwork.LoadLevel(0);
                // Lock Room Mid Game //
                    PhotonNetwork.CurrentRoom.IsOpen = true;
            }
            public void LeaveGame()
            {
                Debug.Log("[Network Manager] Status: 'Leaving Game'");
                // Salida voluntaria: no reconectar //
                    PhotonSeamlessReconnection.MarkManualLeave();
                // Devolver el control del mouse antes de volver al menu //
                    MasterManager.Instance.GameManager.ShowCursor();
                    MasterManager.Instance.InputManager.DisableInputPlayerActions();
                // Limpiar HUD / Scoreboard / lista de la sala - Tiene que ser ANTES de salir, usa un RPC //
                    if (PhotonNetwork.InRoom) MasterManager.Instance.GameManager.LeftRoom();
                // Salir - El regreso al menu lo hace OnLeftRoom() //
                    if (PhotonNetwork.InRoom) PhotonNetwork.LeaveRoom();
                    else                      ReturnToTitle();
            }
            private void ReturnToTitle()
            {
                // Sacar la pantalla de resultado si quedo abierta //
                    GameResultScreen.Hide();
                // Volver a la escena de menu //
                    if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex != 0)
                        UnityEngine.SceneManagement.SceneManager.LoadScene(0);
                // Menu Manager Communication //
                    MasterManager.Instance.MenuManager.OpenMenu("TitleMenu");
            }
            public void JoinRoom(RoomInfo PUNRI_Input)
            {
                PhotonSeamlessReconnection.ClearManualLeave();
                // Variables //
                    MenuTypeFindRoom Ctm_MTFR_Reference = (MasterManager.Instance.MenuManager.GetMenuReference("FindRoomMenu")).gameObject.GetComponent<MenuTypeFindRoom>();
                    MenuTypeWaitingRoom Ctm_MTWR_Reference = (MasterManager.Instance.MenuManager.GetMenuReference("WaitingRoom")).gameObject.GetComponent<MenuTypeWaitingRoom>();
                // Menu Manager - Clear List //
                    Ctm_MTFR_Reference.ClearRoomList();
                // Join //
                    PhotonNetwork.JoinRoom(PUNRI_Input.Name);
                // Menu Manager Communication //
                    // Change to Loading //
                        MasterManager.Instance.MenuManager.OpenMenu("LoadingMenu");
                // Game Manager Communication // 
                    MasterManager.Instance.GameManager.LeftRoom();
                Debug.Log("[Network Manager] Status: 'Joining Room'");
            }
            public void CreateRoom()
            {
                PhotonSeamlessReconnection.ClearManualLeave();
                // Variables //
                    MenuTypeCreateRoom Ctm_MTCR_Reference = (MasterManager.Instance.MenuManager.GetMenuReference("CreateRoomMenu")).gameObject.GetComponent<MenuTypeCreateRoom>();
                    MenuTypeWaitingRoom Ctm_MTWR_Reference = (MasterManager.Instance.MenuManager.GetMenuReference("WaitingRoom")).gameObject.GetComponent<MenuTypeWaitingRoom>();
                    Ctm_MTCR_Reference.UpdateRoomData();
                    RoomOptions PUNRO_Settings = new RoomOptions
                    {
                        MaxPlayers = Ctm_MTCR_Reference.RoomSize,
                        IsVisible = true,
                        IsOpen = true,
                        // Reconexion: el jugador que se cae queda "inactivo" en la sala durante PlayerTtl //
                        // y puede reingresar con ReconnectAndRejoin() sin perder su lugar ni el estado //
                        PlayerTtl = PhotonSeamlessReconnection.PlayerTtlMs,
                        EmptyRoomTtl = PhotonSeamlessReconnection.PlayerTtlMs,
                        CleanupCacheOnLeave = false,
                        // Necesario para que el que sigue en la sala vea el ActorNumber del que vuelve //
                        PublishUserId = true
                    };
                // Error Exit //
                    if (string.IsNullOrEmpty(Ctm_MTCR_Reference.RoomName))
                    {
                        return;
                    }
                // Map Manager Communication - Reset Bounds //
                    MasterManager.Instance.MapManager.SetBounds(Ctm_MTCR_Reference.MapWidth, Ctm_MTCR_Reference.MapHeight);
                // Create Room //
                    PhotonNetwork.CreateRoom(Ctm_MTCR_Reference.RoomName, PUNRO_Settings); 
                    Ctm_MTWR_Reference.SetUpRoom();
                // Menu Manager Communication - Change to Loading //
                    MasterManager.Instance.MenuManager.OpenMenu("LoadingMenu");
                Debug.Log("[Network Manager] Status: 'Creating Room'");
            }
            public void LeaveRoom()
            {
                // Variables //
                    MenuTypeFindRoom Ctm_MTFR_Reference = (MasterManager.Instance.MenuManager.GetMenuReference("FindRoomMenu")).gameObject.GetComponent<MenuTypeFindRoom>();
                    MenuTypeWaitingRoom Ctm_MTWR_Reference = (MasterManager.Instance.MenuManager.GetMenuReference("WaitingRoom")).gameObject.GetComponent<MenuTypeWaitingRoom>();
                // Game Manager Communication // 
                    // Leave Room //
                        MasterManager.Instance.GameManager.LeftRoom();
                // Menu Manager Communication // 
                    // Update GUI //
                        Ctm_MTWR_Reference.SetUpRoom();
                    // Change to Loading //
                        MasterManager.Instance.MenuManager.OpenMenu("LoadingMenu");
                // Menu Manager Communication // 
                    // Remove Room //
                        Ctm_MTFR_Reference.ClearRoomList();
                        Ctm_MTWR_Reference.ClearPlayerList();
                // Network anager - Leave //
                    PhotonSeamlessReconnection.MarkManualLeave();
                    PhotonNetwork.LeaveRoom();
                // Menu Manager Communication // 
                    // Clear All //
                        Ctm_MTFR_Reference.RemoveRoomFromList();
                        Ctm_MTFR_Reference.ClearRoomList();
                        Ctm_MTWR_Reference.ClearPlayerList();
                Debug.Log("[Network Manager] Status: 'Leaving Room'");
            }
        #endregion Custom Methods
    #endregion Methods
}
