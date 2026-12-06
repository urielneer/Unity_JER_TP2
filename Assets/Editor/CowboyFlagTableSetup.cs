#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;

// ============================================================================================ //
//  Crea la Asset Table de Localization "BanderasIdioma" (igual que la String Table TextosMenu) //
// ============================================================================================ //
//  - Clave "Bandera":  es -> Sprites/Banderas/Bandera_Argentina.png                            //
//                      en -> Sprites/Banderas/Bandera_ReinoUnido.png                           //
//  - Se crea sola la primera vez que se abre el proyecto. Tambien desde el menu:               //
//    Cowboy Project -> Crear o actualizar tabla de banderas                                    //
//  - Despues se puede ver y editar en Window -> Asset Management -> Localization Tables.       //
// ============================================================================================ //
[InitializeOnLoad]
public static class CowboyFlagTableSetup
{
    public const string TableName = "BanderasIdioma";
    public const string EntryKey  = "Bandera";
    private const string TableDir   = "Assets/LocalizationTables";
    private const string SpritesDir = "Assets/Sprites/Banderas";

    static CowboyFlagTableSetup()
    {
        EditorApplication.delayCall += AutoCreate;
    }

    private static void AutoCreate()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (LocalizationEditorSettings.GetAssetTableCollection(TableName) != null) return;
        Create();
    }

    [MenuItem("Cowboy Project/Crear o actualizar tabla de banderas")]
    public static void Create()
    {
        Sprite Spr_Spanish = LoadSprite(SpritesDir + "/Bandera_Argentina.png");
        Sprite Spr_English = LoadSprite(SpritesDir + "/Bandera_ReinoUnido.png");
        if (Spr_Spanish == null || Spr_English == null)
        {
            Debug.LogWarning("[Banderas] No encuentro los PNG en " + SpritesDir + ". No se creo la tabla.");
            return;
        }

        AssetTableCollection Ctm_Collection = LocalizationEditorSettings.GetAssetTableCollection(TableName);
        if (Ctm_Collection == null)
            Ctm_Collection = LocalizationEditorSettings.CreateAssetTableCollection(TableName, TableDir);
        if (Ctm_Collection == null)
        {
            Debug.LogWarning("[Banderas] No se pudo crear la Asset Table " + TableName);
            return;
        }

        SetFlag(Ctm_Collection, "es", Spr_Spanish);
        SetFlag(Ctm_Collection, "en", Spr_English);
        EditorUtility.SetDirty(Ctm_Collection);
        EditorUtility.SetDirty(Ctm_Collection.SharedData);
        AssetDatabase.SaveAssets();
        Debug.Log("[Banderas] Asset Table '" + TableName + "' lista (clave '" + EntryKey + "').");
    }

    private static void SetFlag(AssetTableCollection Ctm_Collection, string Str_Code, Sprite Spr_Flag)
    {
        AssetTable Ctm_Table = Ctm_Collection.GetTable(new LocaleIdentifier(Str_Code)) as AssetTable;
        if (Ctm_Table == null)
        {
            Debug.LogWarning("[Banderas] La tabla no tiene el idioma '" + Str_Code + "'.");
            return;
        }
        Ctm_Collection.AddAssetToTable(Ctm_Table, EntryKey, Spr_Flag);
        EditorUtility.SetDirty(Ctm_Table);
    }

    // Se asegura de que el PNG se importe como Sprite (asi lo acepta la tabla y la UI) //
    private static Sprite LoadSprite(string Str_Path)
    {
        TextureImporter Imp = AssetImporter.GetAtPath(Str_Path) as TextureImporter;
        if (Imp == null) return null;
        if (Imp.textureType != TextureImporterType.Sprite || Imp.spriteImportMode != SpriteImportMode.Single)
        {
            Imp.textureType = TextureImporterType.Sprite;
            Imp.spriteImportMode = SpriteImportMode.Single;
            Imp.mipmapEnabled = false;
            Imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(Str_Path);
    }
}
#endif
