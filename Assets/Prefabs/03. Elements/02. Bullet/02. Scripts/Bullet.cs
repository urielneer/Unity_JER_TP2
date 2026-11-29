using Photon.Pun;
using UnityEngine;

// Bala LOCAL del tirador (no es un objeto de red). //
// En el primer frame mira que hay debajo de la mira en MI pantalla (power-up, cobertura o rival) //
// y le manda esa "afirmacion" al Master con el tiempo de red del disparo. //
// El Master es el que decide si de verdad pego (ver GameManager.ResolveShot). //
public class Bullet : MonoBehaviour
{
    #region    Variables
        [Header(" Bullet Details")]
            [SerializeField] private float _radius;
            private float I_Flt_Radius;
            [SerializeField] private LayerMask _mask;
            private LayerMask I_LMsk_Target;
        // Capas del proyecto //
            private const int Layer_Enemy    = 6;
            private const int Layer_Obstacle = 7;
            private const int Layer_PowerUp  = 9;
        [Space(10)]
        [Header(" Damage Settings")]
            private bool R_Bool_WasShotVerified = false;
            private int R_Int_Kind = 0; // 0 nada / 1 rival / 2 power-up //
            private double R_Dbl_ShotTime = -1d;
            private int R_Int_PhaseId = -1;
            private bool R_Bool_Submitted = false;
    #endregion Variables
    #region    Methods
        #region    Override Methods
            protected virtual void Awake()
            {
                OnStartUp();
            }
            #pragma warning disable CS1998
            public async void OnStartUp()
            #pragma warning restore CS1998
            {
                I_Flt_Radius = _radius;
                I_LMsk_Target = _mask;
                R_Bool_WasShotVerified = false;
                R_Bool_Submitted = false;
                R_Int_Kind = 0;
            }
            public void SetShotTime(double Dbl_Time)
            {
                R_Dbl_ShotTime = Dbl_Time;
                // La fase se guarda AL DISPARAR: si la confirmacion sale un poco despues, sigue valiendo //
                R_Int_PhaseId = DuelState.CurrentPhaseId;
            }
            #pragma warning disable CS1998
            public async void OnUpdate(float Flt_DT)
            #pragma warning restore CS1998
            {
                // Igual que el codigo original: se revisa CADA frame hasta encontrar algo //
                // (la bala recien creada y los colliders animados pueden tardar un frame en estar en su lugar) //
                if (R_Bool_WasShotVerified) return;
                Collider2D[] Col2D_A1_Hit = Physics2D.OverlapCircleAll(new Vector2(transform.position.x, transform.position.y), I_Flt_Radius, I_LMsk_Target);
                bool Bool_PowerUp = false, Bool_Obstacle = false, Bool_Enemy = false;
                int Int_PowerUpId = 0;
                foreach (Collider2D Col2D_Hit in Col2D_A1_Hit)
                {
                    int Int_Layer = Col2D_Hit.gameObject.layer;
                    if (Int_Layer == Layer_PowerUp)
                    {
                        PowerUp Ctm_PU = Col2D_Hit.GetComponentInParent<PowerUp>();
                        if (Ctm_PU != null && Ctm_PU.IsActive) { Bool_PowerUp = true; Int_PowerUpId = Ctm_PU.PowerUpId; }
                    }
                    else if (Int_Layer == Layer_Obstacle) Bool_Obstacle = true;
                    else if (Int_Layer == Layer_Enemy)    Bool_Enemy = true;
                }
                // Misma prioridad que antes: power-up > cobertura > rival //
                    if      (Bool_PowerUp)  { R_Int_Kind = 2; R_Int_PowerUpId = Int_PowerUpId; }
                    else if (Bool_Obstacle) { R_Int_Kind = 0; }
                    else if (Bool_Enemy)    { R_Int_Kind = 1; }
                    else return; // nada todavia: seguir mirando el proximo frame //
                R_Bool_WasShotVerified = true;
                Submit();
            }
            private int R_Int_PowerUpId = 0;
            // Afirmacion al Master (una sola vez por bala) //
            private void Submit()
            {
                if (R_Bool_Submitted) return;
                R_Bool_Submitted = true;
                if (R_Dbl_ShotTime < 0d) { R_Dbl_ShotTime = PhotonNetwork.Time; R_Int_PhaseId = DuelState.CurrentPhaseId; }
                int Int_Seen = 5;
                if (MasterManager.Instance.CharacterManager.EnemyPlayer is EnemyCharacter Ctm_EC) Int_Seen = Ctm_EC.LocationIndex;
                Debug.Log($"[Duel] Disparo enviado: tipo {R_Int_Kind} (0 nada / 1 rival / 2 power-up), fase {R_Int_PhaseId}, t={R_Dbl_ShotTime:0.000}");
                MasterManager.Instance.GameManager.SubmitShot(R_Int_PhaseId, R_Dbl_ShotTime, R_Int_Kind, R_Int_PowerUpId, Int_Seen);
            }
        #endregion Override Methods
        #region    Animation
            public void ImpactStart()
            {
                // Si hasta el impacto no toco nada, fue un tiro al aire: igual se avisa (gasta la bala) //
                    Submit();
            }
            public void ImpactOver()
            {
                Submit();
                // Self Destruct //
                    if (MasterManager.Instance.CharacterManager.OwnPlayer is PlayerCharacter Ctm_PC) Ctm_PC.ResetCanshootFlag();
                    Destroy(this.gameObject);
            }
        #endregion Animation
    #endregion Methods
}
