using UnityEngine;
using UnityEngine.SceneManagement;

// ============================================================================================ //
//  Arranque de los managers (arreglo de la pantalla azul)                                      //
// ============================================================================================ //
//  En MainScene el "Master Manager" esta GUARDADO APAGADO. Al cargar la escena:                //
//   - Si todavia no existe ninguno (primer arranque) -> se prende y pasa a DontDestroyOnLoad.  //
//   - Si ya existe uno (volvimos de la partida)      -> la copia se destruye SIN prenderse.    //
//  Antes la copia se prendia, sus PhotonViews tenian los mismos ViewID que los del original y  //
//  Photon DESTRUIA LOS ORIGINALES (Game Manager, Network Manager, menus...) => pantalla azul.  //
//  Si abren MainScene en el editor van a ver el Master Manager apagado: es a proposito.        //
// ============================================================================================ //
public static class ManagersBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene Scn_Scene, LoadSceneMode LSM_Mode)
    {
        foreach (GameObject GObj_Root in Scn_Scene.GetRootGameObjects())
        {
            MasterManager Ctm_Copy = GObj_Root.GetComponent<MasterManager>();
            if (Ctm_Copy == null || GObj_Root.activeSelf) continue;
            if (MasterManager.Instance != null && MasterManager.Instance != Ctm_Copy)
            {
                Debug.Log("[Game Manager] Master Manager de la escena descartado sin prenderse (ya existe el original)");
                Object.Destroy(GObj_Root);
            }
            else
            {
                GObj_Root.SetActive(true);
                if (MasterManager.Instance != null) MasterManager.Instance.StartUpOncePerFrame();
            }
        }
    }
}
