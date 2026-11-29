using Photon.Pun;
using UnityEngine;
using UnityEngine.UI;

// Tambor del revolver en el HUD. Muestra las balas que el MASTER dice que tengo //
// (Room Property "d.am<actor>"), asi el dibujo siempre coincide con lo que valida el arbitro. //
// Va en el objeto "Bullets" del prefab HUD (ya cableado con los sprites "GUI Bullets 0..6"). //
public class AmmoCylinderUI : MonoBehaviour
{
    [SerializeField] private Image _image;
    [Tooltip("Indice = balas que quedan (0 = vacio ... 6 = lleno)")]
    [SerializeField] private Sprite[] _bulletSprites;

    private int _shown = -1;

    private void Awake()
    {
        if (_image == null) _image = GetComponent<Image>();
    }

    private void Update()
    {
        if (_image == null || _bulletSprites == null || _bulletSprites.Length == 0) return;
        int max = Mathf.Max(1, DuelConfig.MaxAmmo);
        int ammo = PhotonNetwork.InRoom ? DuelState.Get(DuelState.Ammo(DuelState.LocalActor), max) : max;
        // Si Live-Ops cambia la cantidad de balas, el dibujo se escala a los 7 sprites //
            int index = Mathf.Clamp(Mathf.RoundToInt(ammo * (_bulletSprites.Length - 1) / (float)max), 0, _bulletSprites.Length - 1);
        if (index == _shown) return;
        _shown = index;
        _image.sprite = _bulletSprites[index];
    }
}
