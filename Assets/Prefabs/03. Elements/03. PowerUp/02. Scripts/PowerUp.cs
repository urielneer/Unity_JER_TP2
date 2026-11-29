using Photon.Pun;
using UnityEngine;
using System.Collections;

public class PowerUp : MonoBehaviourPunCallbacks
{
    #region    Variables
        #region    Controls 
            [Header(" Character Settings")]
                // Input //
                    [SerializeField] private Animator _animator;
                    private Animator I_Anim_Character;
                // Input/Output //
                    [SerializeField] private int _powerUpID;
                    private int IO_Int_PowerUpID = 0;
                    public int PowerUpID => IO_Int_PowerUpID;
                    [SerializeField] private int _direction;
                    private int IO_Int_Direction = 0;
                    public int Direction => IO_Int_Direction; 
                    private int IO_Int_TrueDir = 0;
                    float I_Flt_TargetPosition;
        #endregion Controls 
    #endregion Variables
    #region    Methods
    #region    Unity Methods
            protected void Start()
            {
            }
        #endregion Unity Methods
        #region    Override Methods
            #pragma warning disable CS1998
            public async void OnStartUp()
            #pragma warning restore CS1998
            {
                // Variables //
                    I_Anim_Character = _animator;
                    IO_Int_PowerUpID = _powerUpID;
                    IO_Int_Direction = _direction;
                    SetAppearance(IO_Int_PowerUpID, IO_Int_Direction);
            }
            #pragma warning disable CS1998
            public async void OnUpdate(float Flt_DT)
            #pragma warning restore CS1998
            {
                if (!photonView.IsMine) return;
                #region    Movement
                    if (
                          !(
                              ((transform.parent.GetComponent<PowerUpContainer>().SpawnPointLocation[0]-10 < transform.localPosition.x) &&
                              (transform.localPosition.x < transform.parent.GetComponent<PowerUpContainer>().SpawnPointLocation[1]+10))
                           )
                       )
                        PhotonNetwork.Destroy(gameObject);
                #endregion Movement
            }
        #endregion Override Methods
        #region    Spawn Methods
            public void Spawn(object[] Obj_Data)
            {  
                OnStartUp();
                this.transform.localScale = Vector3.one;
                if (PhotonNetwork.IsMasterClient)
                {   
                    Debug.Log((int)Obj_Data[0]+" " +(float)Obj_Data[1]);
                    transform.localPosition = new Vector2
                                                  (
                                                      transform.parent.GetComponent<PowerUpContainer>().SpawnPointLocation[(int)Obj_Data[0]],
                                                      (float)Obj_Data[1]
                                                  );
                    IO_Int_Direction = (int)Obj_Data[2];
                }
                else
                {
                    int Int_Temp = ((int)Obj_Data[0] == 0)?
                                      1:
                                      0;
                    transform.localPosition = new Vector2
                                                  (
                                                      transform.parent.GetComponent<PowerUpContainer>().SpawnPointLocation[Int_Temp],
                                                      (float)Obj_Data[1]
                                                  );
                    Int_Temp = ((int)Obj_Data[2] == 0)?
                                  1:
                                  0;
                    IO_Int_Direction = Int_Temp;
                }
                IO_Int_TrueDir       = (IO_Int_Direction == 0)?
                                            -1:
                                            +1;
                float Flt_Speed      = (float)Obj_Data[3];
                IO_Int_PowerUpID     = (int)Obj_Data[4];
                this.GetComponent<Rigidbody2D>().linearVelocity = new Vector2(IO_Int_TrueDir * Flt_Speed, 0);

                I_Flt_TargetPosition = (IO_Int_Direction == 0)?
                                            transform.parent.GetComponent<PowerUpContainer>().SpawnPointLocation[0] :
                                            transform.parent.GetComponent<PowerUpContainer>().SpawnPointLocation[1];
                SetAppearance(IO_Int_PowerUpID, IO_Int_TrueDir);
            }
            public void SetLifetime(float Flt_Seconds)
            {
                if (!photonView.IsMine) return;

                StopAllCoroutines();
                StartCoroutine(DestroyAfterDelay(Flt_Seconds));
            }
            private IEnumerator DestroyAfterDelay(float Flt_Delay)
            {
                yield return new WaitForSeconds(Flt_Delay);

                if (this != null && gameObject != null && photonView.IsMine)
                {
                    PhotonNetwork.Destroy(gameObject);
                }
            }
            public void SetAppearance(int Int_Index, int Int_Dir)
            {
                IO_Int_PowerUpID = Int_Index;
                IO_Int_Direction = Int_Dir;
                UpdateAnimator();
            }
        #endregion Spawn Methods
        #region    Animation Methods
            #region    Reusables
                public void UpdateAnimator()
                {
                    // Values //
                        I_Anim_Character.SetInteger("PowerUp"  , IO_Int_PowerUpID);
                        I_Anim_Character.SetInteger("Direction", IO_Int_Direction);
                    // Proceed //
                        I_Anim_Character.speed = 0f;
                        I_Anim_Character.Update(0f);
                        I_Anim_Character.speed = 1f;
                }
            #endregion Reusables
        #endregion Animation Methods
        #region    PUN 
            [PunRPC]
            public void RPC_RequestDestroy()
            {
                if (photonView.IsMine && this != null && gameObject != null)
                {
                    PhotonNetwork.Destroy(gameObject);
                }
            }    
        #endregion PUN  
    #endregion Methods
}
