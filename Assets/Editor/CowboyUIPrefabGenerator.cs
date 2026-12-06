#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// ============================================================================================ //
//  Generador de los prefabs de UI (Assets/Resources/CowboyUI)                                  //
// ============================================================================================ //
//  Crea un prefab por cada pieza de UI del juego, con el mismo diseño que tenia por codigo:    //
//    DuelHUD, GameResultScreen, ColorPicker, NameEditor, LocaleFlag, RejoinButton, CityToggle  //
//  y agrega el objeto "NightSky" (capa de noche del fondo) al prefab Perspective.              //
//                                                                                              //
//  - La primera vez se ejecuta solo al abrir el proyecto (si falta algun prefab).              //
//  - Menu Cowboy Project:                                                                      //
//      "Generar prefabs de UI (solo los que faltan)"  -> no toca los que ya existen.           //
//      "Regenerar TODOS los prefabs de UI"            -> los vuelve a crear (pisa cambios).    //
//  - Despues se editan como cualquier prefab (doble click). El codigo encuentra cada elemento  //
//    por el componente UIRefs de la raiz: no cambien las claves de UIRefs.                     //
// ============================================================================================ //
[InitializeOnLoad]
public static class CowboyUIPrefabGenerator
{
    private const string Folder = "Assets/Resources/CowboyUI";
    private const string PerspectivePath = "Assets/Prefabs/02. Character/02. Player/Perspective.prefab";
    private const string FlagSpritePath = "Assets/Sprites/Banderas/Bandera_Argentina.png";

    private class Item
    {
        public readonly string Name;
        public readonly Func<GameObject> Build;
        public Item(string Str_Name, Func<GameObject> Fn_Build) { Name = Str_Name; Build = Fn_Build; }
    }

    private static readonly Item[] Items =
    {
        new Item(CowboyUI.DuelHUD,      DuelHUD.BuildPrefabRoot),
        new Item(CowboyUI.ResultScreen, GameResultScreen.BuildPrefabRoot),
        new Item(CowboyUI.ColorPicker,  CharacterColorService.BuildUI),
        new Item(CowboyUI.NameEditor,   PlayerNameService.BuildUI),
        new Item(CowboyUI.LocaleFlag,   LocaleFlagWidget.BuildUI),
        new Item(CowboyUI.RejoinButton, RejoinService.BuildUI),
        new Item(CowboyUI.CityToggle,   CityToggleWidget.BuildUI),
    };

    static CowboyUIPrefabGenerator()
    {
        EditorApplication.delayCall += AutoGenerate;
    }

    private static void AutoGenerate()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        foreach (Item It in Items)
            if (!File.Exists(Path.GetFullPath(PathOf(It.Name)))) { Generate(false); return; }
        AddNightSkyToPerspective();
    }

    [MenuItem("Cowboy Project/Generar prefabs de UI (solo los que faltan)")]
    private static void GenerateMissing() => Generate(false);

    [MenuItem("Cowboy Project/Regenerar TODOS los prefabs de UI (pisa cambios)")]
    private static void RegenerateAll()
    {
        if (EditorUtility.DisplayDialog("Regenerar prefabs de UI",
            "Se vuelven a crear todos los prefabs de Resources/CowboyUI con el diseño original.\nSe pierden los cambios hechos a mano en esos prefabs.",
            "Regenerar", "Cancelar"))
            Generate(true);
    }

    private static string PathOf(string Str_Name) => Folder + "/" + Str_Name + ".prefab";

    public static void Generate(bool Bool_Overwrite)
    {
        EnsureFolder();
        int Int_Created = 0;
        foreach (Item It in Items)
        {
            string Str_Path = PathOf(It.Name);
            if (!Bool_Overwrite && File.Exists(Path.GetFullPath(Str_Path))) continue;
            GameObject GObj_Temp = null;
            try
            {
                GObj_Temp = It.Build();
                if (It.Name == CowboyUI.LocaleFlag) SetFlagPreview(GObj_Temp);
                PrefabUtility.SaveAsPrefabAsset(GObj_Temp, Str_Path, out bool Bool_Ok);
                if (Bool_Ok) { Int_Created++; Debug.Log("[UI] Prefab generado: " + Str_Path); }
                else Debug.LogWarning("[UI] No se pudo guardar " + Str_Path);
            }
            catch (Exception E) { Debug.LogException(E); }
            finally { if (GObj_Temp != null) UnityEngine.Object.DestroyImmediate(GObj_Temp); }
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        AddNightSkyToPerspective();
        Debug.Log($"[UI] Prefabs de UI listos ({Int_Created} generados) en {Folder}");
    }

    private static void EnsureFolder()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Resources", "CowboyUI");
    }

    // En el prefab la bandera ya se ve (Argentina); en el juego la cambia la Asset Table segun el idioma //
    private static void SetFlagPreview(GameObject GObj_Root)
    {
        Sprite Spr_Flag = AssetDatabase.LoadAssetAtPath<Sprite>(FlagSpritePath);
        UIRefs Refs = GObj_Root.GetComponent<UIRefs>();
        Image Img = Refs != null ? Refs.Get<Image>("Image") : null;
        if (Img != null && Spr_Flag != null) Img.sprite = Spr_Flag;
    }

    // Capa de noche del fondo: un objeto "NightSky" justo encima de "Background" en Perspective //
    private static void AddNightSkyToPerspective()
    {
        if (!File.Exists(Path.GetFullPath(PerspectivePath))) return;
        GameObject GObj_Root = PrefabUtility.LoadPrefabContents(PerspectivePath);
        try
        {
            Image Img_Bg = null;
            foreach (Image Img in GObj_Root.GetComponentsInChildren<Image>(true))
                if (Img.name == "Background") { Img_Bg = Img; break; }
            if (Img_Bg == null || Img_Bg.transform.parent == null) return;
            if (Img_Bg.transform.parent.Find("NightSky") != null) return;

            GameObject GObj_Sky = new GameObject("NightSky", typeof(RectTransform), typeof(Image));
            RectTransform Rt_Sky = (RectTransform)GObj_Sky.transform;
            RectTransform Rt_Bg = Img_Bg.rectTransform;
            Rt_Sky.SetParent(Rt_Bg.parent, false);
            Rt_Sky.SetSiblingIndex(Rt_Bg.GetSiblingIndex() + 1);
            Rt_Sky.anchorMin = Rt_Bg.anchorMin; Rt_Sky.anchorMax = Rt_Bg.anchorMax;
            Rt_Sky.pivot = Rt_Bg.pivot; Rt_Sky.sizeDelta = Rt_Bg.sizeDelta;
            Rt_Sky.anchoredPosition = Rt_Bg.anchoredPosition;
            Rt_Sky.localScale = Rt_Bg.localScale; Rt_Sky.localRotation = Rt_Bg.localRotation;
            Image Img_Sky = GObj_Sky.GetComponent<Image>();
            Img_Sky.raycastTarget = false;
            Img_Sky.preserveAspect = Img_Bg.preserveAspect;
            Img_Sky.type = Img_Bg.type;
            Img_Sky.color = new Color(1f, 1f, 1f, 0f); // invisible de dia: Climate le sube el alfa de noche //
            PrefabUtility.SaveAsPrefabAsset(GObj_Root, PerspectivePath);
            Debug.Log("[UI] Agregado 'NightSky' al prefab Perspective");
        }
        finally { PrefabUtility.UnloadPrefabContents(GObj_Root); }
    }
}
#endif
