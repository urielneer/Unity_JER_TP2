#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;

// ============================================================================================ //
//  Asset Table de Localization "FondosClima" (como "BanderasIdioma" para las banderas)         //
// ============================================================================================ //
//  IMAGENES PROPIAS: pongan sus PNG en Assets/Sprites/Fondos/ con estos nombres:              //
//  - FondoDia   -> Fondo_Dia.png    (si no esta, usa el fondo original Background 1.png)       //
//  - FondoNoche -> Fondo_Noche.png  (si no esta, genera Fondo_Noche_Generado.png: el de dia    //
//                  oscurecido y azulado, con estrellas y sin luna)                             //
//  Despues de poner o cambiar una imagen: Cowboy Project -> Crear o actualizar tabla de fondos //
//  - El fondo no depende del idioma: los dos idiomas (es / en) tienen el mismo sprite. La      //
//    tabla se usa para tener todos los assets intercambiables ordenados en un mismo lugar.     //
//  - La tabla se crea sola la primera vez que se abre el proyecto.                             //
// ============================================================================================ //
[InitializeOnLoad]
public static class CowboyBackgroundTableSetup
{
    public const string TableName = "FondosClima";
    public const string KeyDay    = "FondoDia";
    public const string KeyNight  = "FondoNoche";
    private const string TableDir  = "Assets/LocalizationTables";
    private const string OriginalDayPath = "Assets/Prefabs/04. Environment/Background 1.png";
    private const string FolderPath      = "Assets/Sprites/Fondos";
    private const string CustomDayPath   = FolderPath + "/Fondo_Dia.png";
    private const string CustomNightPath = FolderPath + "/Fondo_Noche.png";
    private const string GeneratedPath   = FolderPath + "/Fondo_Noche_Generado.png";

    static CowboyBackgroundTableSetup()
    {
        EditorApplication.delayCall += AutoCreate;
    }

    private static void AutoCreate()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (LocalizationEditorSettings.GetAssetTableCollection(TableName) != null) return;
        Create();
    }

    [MenuItem("Cowboy Project/Crear o actualizar tabla de fondos (dia y noche)")]
    public static void Create()
    {
        // Dia: la imagen propia si la pusieron, si no el fondo original //
            string DayPath = File.Exists(Path.GetFullPath(CustomDayPath)) ? CustomDayPath : OriginalDayPath;
            Sprite Spr_Day = LoadSprite(DayPath);
            if (Spr_Day == null)
            {
                Debug.LogWarning("[Fondos] No encuentro el fondo de dia en " + DayPath + " (si llega como archivo de 131 bytes, falta bajar Git LFS).");
                return;
            }
        // Noche: la imagen propia si la pusieron; si no, una copia oscurecida del de dia //
            string NightPath = CustomNightPath;
            if (!File.Exists(Path.GetFullPath(CustomNightPath)))
            {
                NightPath = GeneratedPath;
                if (!GenerateNight(DayPath)) return;
            }
            Sprite Spr_Night = LoadSprite(NightPath);
            if (Spr_Night == null) { Debug.LogWarning("[Fondos] No se pudo cargar " + NightPath); return; }
            Debug.Log("[Fondos] Dia: " + DayPath + " | Noche: " + NightPath);

        AssetTableCollection Ctm_Collection = LocalizationEditorSettings.GetAssetTableCollection(TableName);
        if (Ctm_Collection == null)
            Ctm_Collection = LocalizationEditorSettings.CreateAssetTableCollection(TableName, TableDir);
        if (Ctm_Collection == null) { Debug.LogWarning("[Fondos] No se pudo crear la Asset Table " + TableName); return; }

        foreach (string Str_Code in new[] { "es", "en" })
        {
            AssetTable Ctm_Table = Ctm_Collection.GetTable(new LocaleIdentifier(Str_Code)) as AssetTable;
            if (Ctm_Table == null) { Debug.LogWarning("[Fondos] La tabla no tiene el idioma '" + Str_Code + "'."); continue; }
            Ctm_Collection.AddAssetToTable(Ctm_Table, KeyDay, Spr_Day);
            Ctm_Collection.AddAssetToTable(Ctm_Table, KeyNight, Spr_Night);
            EditorUtility.SetDirty(Ctm_Table);
        }
        EditorUtility.SetDirty(Ctm_Collection);
        EditorUtility.SetDirty(Ctm_Collection.SharedData);
        AssetDatabase.SaveAssets();
        Debug.Log("[Fondos] Asset Table '" + TableName + "' lista (claves '" + KeyDay + "' y '" + KeyNight + "').");
    }

    // Copia del fondo de dia oscurecida y azulada, con estrellas (sin luna) //
    private static bool GenerateNight(string DayPath)
    {
        string Str_Full = Path.GetFullPath(DayPath);
        Texture2D Tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!File.Exists(Str_Full) || !Tex.LoadImage(File.ReadAllBytes(Str_Full)))
        {
            Debug.LogWarning("[Fondos] No se pudo leer el PNG del fondo de dia.");
            return false;
        }
        Color[] Px = Tex.GetPixels();
        Color Tint = new Color(0.32f, 0.36f, 0.60f, 1f);
        for (int i = 0; i < Px.Length; i++)
        {
            Color c = Px[i];
            Px[i] = new Color(c.r * Tint.r, c.g * Tint.g, c.b * Tint.b, c.a);
        }
        // Estrellas en la mitad de arriba (semilla fija: siempre el mismo cielo). Sin luna //
            int W = Tex.width, H = Tex.height;
            System.Random Rnd = new System.Random(7);
            int Int_Stars = Mathf.Clamp(W * H / 2500, 80, 900);
            for (int i = 0; i < Int_Stars; i++)
            {
                int Idx = Rnd.Next(H / 2, H) * W + Rnd.Next(W);
                float a = Px[Idx].a;
                Color c = Color.Lerp(Px[Idx], new Color(1f, 1f, 0.95f, 1f), 0.5f + (float)Rnd.NextDouble() * 0.4f);
                c.a = a;
                Px[Idx] = c;
            }
        Tex.SetPixels(Px);
        Tex.Apply();
        Directory.CreateDirectory(Path.GetFullPath(FolderPath));
        File.WriteAllBytes(Path.GetFullPath(GeneratedPath), Tex.EncodeToPNG());
        Object.DestroyImmediate(Tex);
        AssetDatabase.ImportAsset(GeneratedPath);

        // Mismo import que el de dia, asi se ve igual en la Image //
            TextureImporter Imp_Day = AssetImporter.GetAtPath(DayPath) as TextureImporter;
            TextureImporter Imp = AssetImporter.GetAtPath(GeneratedPath) as TextureImporter;
            if (Imp == null) return false;
            Imp.textureType = TextureImporterType.Sprite;
            Imp.spriteImportMode = SpriteImportMode.Single;
            Imp.mipmapEnabled = false;
            if (Imp_Day != null)
            {
                Imp.spritePixelsPerUnit = Imp_Day.spritePixelsPerUnit;
                Imp.filterMode = Imp_Day.filterMode;
                Imp.maxTextureSize = Imp_Day.maxTextureSize;
                Imp.textureCompression = Imp_Day.textureCompression;
            }
            Imp.SaveAndReimport();
        Debug.Log("[Fondos] Generado " + GeneratedPath);
        return true;
    }

    // Se asegura de que la imagen se importe como Sprite (asi la acepta la tabla y la UI) //
    private static Sprite LoadSprite(string Str_Path)
    {
        AssetDatabase.ImportAsset(Str_Path);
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
