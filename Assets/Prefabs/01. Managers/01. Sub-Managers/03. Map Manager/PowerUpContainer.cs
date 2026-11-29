using UnityEngine;
using Photon.Pun;

public class PowerUpContainer : MonoBehaviourPunCallbacks
{
    #region    Variables   
            bool _proofThatUrielAgustinNeer; // Do not delete (escencial) //
        [Header(" Animator Settings")]
            [SerializeField] protected PowerUp _powerUpPrefab;
            protected PowerUp I_PUp_Prefab;
        [Space(10)]
        [Header(" Containr Settings")]
            [SerializeField] private float[] _spawnPointLocation;
            private float[] I_FltA1_SpawnPointLocation;
            public float[] SpawnPointLocation => I_FltA1_SpawnPointLocation;
            [SerializeField] private float _maxSpawnHeight;
            private float I_Flt_MaxSpawnHeight;
            public float MaxSpawnHeight => I_Flt_MaxSpawnHeight;
        [Space(10)]
        [Header(" Timer Settings")]
            [SerializeField] int _maxPowerUps;
            private int Int_MaxPowerUps;
            [SerializeField] float _waitTime;
            private float Flt_WaitTime;
            private float Flt_Timer;
    #endregion Variables
    #region    Methods
        #region    Unity Methods
            protected virtual void Awake()
            {
                OnStartUp();
            }
        #endregion Unity Methods
        #region    Override Methods
            #pragma warning disable CS1998
            public async virtual void OnStartUp()
            #pragma warning restore CS1998
            {
                // Variables //
                    Flt_WaitTime = _waitTime;
                    Int_MaxPowerUps = _maxPowerUps;
                    I_FltA1_SpawnPointLocation = _spawnPointLocation;
                    I_Flt_MaxSpawnHeight = _maxSpawnHeight;
                    I_PUp_Prefab = _powerUpPrefab;
            }
            #pragma warning disable CS1998
            public async virtual void OnFixedUpdate(float Flt_FixedDT)
            #pragma warning restore CS1998
            {
                // Update Children //
                    int Int_ChildCount = 0;
                    foreach (Transform Tfrm_PowerUp in this.gameObject.transform)
                    {
                        Tfrm_PowerUp.GetComponent<PowerUp>().OnUpdate(Flt_FixedDT);
                        Int_ChildCount++;
                    }
                if (PhotonNetwork.IsMasterClient)
                {
                    // Timer //
                        if (Int_ChildCount <= Int_MaxPowerUps)
                            Flt_Timer += Flt_FixedDT;
                        else
                            Flt_Timer = 0;
                    // Spawn //
                        if (Flt_Timer >= Flt_WaitTime)
                        {
                            // Variables //
                                float Flt_SpawnPoint = (Random.Range(0,2) == 0) ?
                                                            I_FltA1_SpawnPointLocation[0] :
                                                            I_FltA1_SpawnPointLocation[1];
                                int Int_Direction = (Flt_SpawnPoint == I_FltA1_SpawnPointLocation[0]) ?
                                                        1:
                                                        0; 
                                float Flt_Speed = Random.Range(MapManager.Instance.PowerUpSpeedLimits[0], MapManager.Instance.PowerUpSpeedLimits[1]);
                                float Flt_Lifespan = Random.Range(MapManager.Instance.PowerUpLifeLimits[0], MapManager.Instance.PowerUpLifeLimits[1]);
                                int Int_Type = Random.Range(0,2);
                                float Flt_YPos = Random.Range(0, I_Flt_MaxSpawnHeight);
                            // Original //
                                object[] Obj_Data = new object[] 
                                {
                                    (Flt_SpawnPoint == I_FltA1_SpawnPointLocation[0]) ?
                                        I_FltA1_SpawnPointLocation[1] :
                                        I_FltA1_SpawnPointLocation[0], 
                                    Int_Direction, 
                                    Flt_Speed,
                                    Int_Type
                                };
                                GameObject GObj_New = PhotonNetwork.Instantiate
                                                      (
                                                          "PowerUp", 
                                                          new Vector2
                                                          (
                                                          Flt_SpawnPoint,
                                                          Flt_YPos
                                                          ), 
                                                          Quaternion.identity
                                                      );
                                GObj_New.GetComponent<PowerUp>().Spawn(Obj_Data);   
                                //GObj_New.GetComponent<PowerUp>().SetLifetime(Flt_Lifespan);    
                            // Mirror //     
                                object[] Obj_Mirror = new object[] 
                                {
                                    (Flt_SpawnPoint == I_FltA1_SpawnPointLocation[0]) ?
                                        I_FltA1_SpawnPointLocation[1] :
                                        I_FltA1_SpawnPointLocation[0], 
                                    (Int_Direction == 0) ?
                                        1:
                                        0, 
                                    Flt_Speed, 
                                    Int_Type,

                                    Flt_Lifespan,
                                    Flt_YPos
                                };                  
                                GetComponent<PhotonView>().RPC(nameof(RPC_ForceMirrorSpawnToClients), RpcTarget.All, Obj_Mirror);   
                            // Counter //     
                                Flt_Timer -= Flt_WaitTime;
                        }
                }
            }
        #endregion Override Methods
        #region    Custom Methods
            #region    PUN    
                [PunRPC]
                private void RPC_ForceMirrorSpawnToClients(object[] Obj_Mirror)
                {
                    if (!PhotonNetwork.IsMasterClient)
                    {                        
                        object[] Obj_Data = new object[] 
                        {
                            ((float)Obj_Mirror[0] == I_FltA1_SpawnPointLocation[0]) ?
                                I_FltA1_SpawnPointLocation[1] :
                                I_FltA1_SpawnPointLocation[0],
                            (int)Obj_Mirror[1],
                            (float)Obj_Mirror[2],
                            (float)Obj_Mirror[3]
                        };
                        GameObject GObj_New = PhotonNetwork.Instantiate
                                              (
                                                  "PowerUp", 
                                                  new Vector2
                                                  (
                                                      (float)Obj_Mirror[0],
                                                      (float)Obj_Mirror[6]
                                                  ), 
                                                  Quaternion.identity
                                              );
                        GObj_New.GetComponent<PowerUp>().Spawn(Obj_Data);
                        //GObj_New.GetComponent<PowerUp>().SetLifetime((int)Obj_Mirror[4]);      
                    }
                }     
            #endregion PUN  
        #endregion Custom Methods       
    #endregion Methods
}
