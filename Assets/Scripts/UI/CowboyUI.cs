using UnityEngine;

// ============================================================================================ //
//  Carga de la UI del juego desde prefabs                                                      //
// ============================================================================================ //
//  Todos los prefabs de UI estan en Assets/Resources/CowboyUI/ (HUD del duelo, resultado,      //
//  selector de color, nombre, bandera, volver a la partida, ciudad del clima).                 //
//  Los genera Editor/CowboyUIPrefabGenerator.cs (menu Cowboy Project -> Generar prefabs de UI) //
//  y despues se pueden editar a mano en Unity.                                                 //
// ============================================================================================ //
public static class CowboyUI
{
    public const string Folder = "CowboyUI/";

    public const string DuelHUD      = "DuelHUD";
    public const string ResultScreen = "GameResultScreen";
    public const string ColorPicker  = "ColorPicker";
    public const string NameEditor   = "NameEditor";
    public const string LocaleFlag   = "LocaleFlag";
    public const string RejoinButton = "RejoinButton";
    public const string CityToggle   = "CityToggle";

    // Instancia el prefab y lo deja vivo entre escenas. Devuelve null si el prefab no existe //
    public static GameObject Spawn(string Str_Name)
    {
        GameObject GObj_Prefab = Resources.Load<GameObject>(Folder + Str_Name);
        if (GObj_Prefab == null)
        {
            Debug.LogWarning($"[UI] Falta el prefab Resources/{Folder}{Str_Name}. Generarlo con Cowboy Project -> Generar prefabs de UI (mientras tanto se arma por codigo).");
            return null;
        }
        GameObject GObj_Instance = Object.Instantiate(GObj_Prefab);
        GObj_Instance.name = Str_Name;
        Object.DontDestroyOnLoad(GObj_Instance);
        return GObj_Instance;
    }

    // Para los prefabs armados por codigo como respaldo //
    public static GameObject Keep(GameObject GObj_Root)
    {
        if (GObj_Root != null && Application.isPlaying) Object.DontDestroyOnLoad(GObj_Root);
        return GObj_Root;
    }
}
