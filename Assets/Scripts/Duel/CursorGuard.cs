using UnityEngine;
using UnityEngine.SceneManagement;

// ============================================================================================ //
//  Guardian del cursor del sistema                                                             //
// ============================================================================================ //
//  Vive en su propio objeto (no depende de ningun manager) y corre en LateUpdate, o sea        //
//  DESPUES de todo el resto del frame. Regla simple:                                           //
//   - El cursor se oculta SOLO si estamos en la escena de juego, con el HUD abierto y el       //
//     duelo en curso (ahi se usa la mira del juego).                                           //
//   - En cualquier otro caso (menus, pausa, resultado, error, panel F1) se muestra.            //
// ============================================================================================ //
public class CursorGuard : MonoBehaviour
{
    public static bool ForceVisible; // lo usa el panel F1 //
    private static CursorGuard _instance;
    private bool _loggedFix;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        if (_instance != null) return;
        GameObject go = new GameObject("CursorGuard");
        DontDestroyOnLoad(go);
        _instance = go.AddComponent<CursorGuard>();
    }

    private void LateUpdate()
    {
        bool wantHidden = !ForceVisible && SceneManager.GetActiveScene().buildIndex == 1 && IsHudOpen() && IsDuelRunning();
        if (wantHidden)
        {
            if (Cursor.visible) Cursor.visible = false;
            return;
        }
        if (!Cursor.visible || Cursor.lockState != CursorLockMode.None)
        {
            if (!_loggedFix) { Debug.Log("[CursorGuard] Cursor oculto fuera de partida: se vuelve a mostrar"); _loggedFix = true; }
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }
    }

    private static bool IsHudOpen()
    {
        if (MasterManager.Instance == null || MasterManager.Instance.MenuManager == null) return false;
        BaseMenuType current = MasterManager.Instance.MenuManager.CurrentMenu;
        return current != null && current.MenuName == "HUD";
    }

    private static bool IsDuelRunning()
    {
        if (!Photon.Pun.PhotonNetwork.InRoom) return false;
        DuelPhase phase = DuelState.CurrentPhase;
        return phase == DuelPhase.Intro || phase == DuelPhase.Preparation || phase == DuelPhase.Action;
    }
}
