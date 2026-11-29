using UnityEngine;

// Power-up visible en la escena. NO es un objeto de red: su existencia la decide el Master //
// en las Room Properties (PowerUpType / PowerUpId / PowerUpSlot) y cada cliente solo lo muestra. //
// Concurrencia: si los dos le disparan, el Master se lo da al que disparo primero (por tiempo de red) //
// y al otro le contesta "PowerUpLost". El Id evita que un disparo viejo se cobre un power-up nuevo. //
public class PowerUp : MonoBehaviour
{
    [Header(" Settings")]
        [SerializeField] private Animator _animator;

    private int _type;
    private int _id;
    public int PowerUpType => _type;
    public int PowerUpId => _id;
    public bool IsActive => _type != 0 && gameObject.activeInHierarchy;

    private void Awake()
    {
        if (_animator == null) _animator = GetComponentInChildren<Animator>(true);
    }

    public void Show(int type, int id, Transform slot)
    {
        _type = type;
        _id = id;
        if (slot != null)
        {
            transform.position = slot.position;
        }
        gameObject.SetActive(true);
        if (_animator != null)
        {
            _animator.SetInteger("PowerUpType", type); // 1 vida / 2 recarga //
            _animator.Update(0f);
        }
    }

    public void Hide()
    {
        _type = 0;
        gameObject.SetActive(false);
    }
}
