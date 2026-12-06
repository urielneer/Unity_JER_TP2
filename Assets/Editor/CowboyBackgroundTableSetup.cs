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
//  - FondoDia   -> el fondo original del escenario (Prefabs/04. Environment/Background 1.png)  //
//  - FondoNoche -> Sprites/Fondos/Fondo_Noche.png, generado desde el de dia: mas oscuro y      //
//                  azulado, con estrellas y luna. Se puede reemplazar por arte propio.         //
//  - El fondo no depende del idioma: los dos idiomas (es / en) tienen el mismo sprite. La      //
//    tabla se usa para tener todos los assets intercambiables ordenados en un mismo lugar.     //
//  - Se crea sola la primera vez. Tambien: Cowboy Project -> Crear o actualizar tabla de fondos //
//    (si cambian el fondo de dia, vuelvan a correrlo para regenerar el de noche).              //
// ============================================================================================ //
[InitializeOnLoad]
public static class CowboyBackgroundTableSetup
{
    public const string TableName = "FondosClima";
    public const string KeyDay    = "FondoDia";
    public const string KeyNight  = "FondoNoche";
    private const string TableDir  = "Assets/LocalizationTables";
    private const string DayPath   = "Assets/Prefabs/04. Environment/Background 1.png";
    private const string NightDir  = "Assets/Sprites/Fondos";
    private const string NightPath = NightDir + "/Fondo_Noche.png";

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
        Sprite Spr_Day = AssetDatabase.LoadAssetAtPath<Sprite>(DayPath);
        if (Spr_Day == null)
        {
            Debug.LogWarning("[Fondos] No encuentro el fondo de dia en " + DayPath + " (si llega como archivo de 131 bytes, falta bajar Git LFS).");
            return;
        }
        // El de noche se genera solo si todavia no existe (asi no pisa arte propio) //
            if (AssetDatabase.LoadAssetAtPath<Sprite>(NightPath) == null && !GenerateNight(Spr_Day)) return;
        Sprite Spr_Night = AssetDatabase.LoadAssetAtPath<Sprite>(NightPath);
        if (Spr_Night == null) { Debug.LogWarning("[Fondos] No se pudo cargar " + NightPath); return; }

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

    // Arma el fondo de noche a partir del de dia: lo oscurece y le suma el cielo nocturno //
    private static bool GenerateNight(Sprite Spr_Day)
    {
        string Str_Full = Path.GetFullPath(DayPath);
        Texture2D Tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!File.Exists(Str_Full) || !Tex.LoadImage(File.ReadAllBytes(Str_Full)))
        {
            Debug.LogWarning("[Fondos] No se pudo leer el PNG del fondo de dia.");
            return false;
        }
        int W = Tex.width, H = Tex.height;
        Color[] Px = Tex.GetPixels();
        Color Tint = new Color(0.36f, 0.40f, 0.66f, 1f);
        System.Random Rnd = new System.Random(7);
        bool[] Star = new bool[W * H];
        int Int_Stars = Mathf.Clamp(W * H / 2500, 80, 900);
        for (int i = 0; i < Int_Stars; i++) Star[Rnd.Next(H / 2, H) * W + Rnd.Next(W)] = true;
        float Mx = W * 0.82f, My = H * 0.80f, R = H * 0.07f;
        for (int y = 0; y < H; y++)
        {
            float t = y / (float)(H - 1);
            Color Sky = new Color(0.03f, 0.05f, 0.16f, Mathf.Lerp(0.05f, 0.45f, t));
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                Color c = Px[i];
                float a = c.a;
                c = new Color(c.r * Tint.r, c.g * Tint.g, c.b * Tint.b, 1f);
                c = Color.Lerp(c, new Color(Sky.r, Sky.g, Sky.b, 1f), Sky.a);
                if (Star[i]) c = Color.Lerp(c, new Color(1f, 1f, 0.95f, 1f), 0.85f);
                float d1 = Vector2.Distance(new Vector2(x, y), new Vector2(Mx, My));
                float d2 = Vector2.Distance(new Vector2(x, y), new Vector2(Mx + R * 0.45f, My + R * 0.2f));
                if (d1 <= R && d2 > R * 0.9f) c = new Color(1f, 0.96f, 0.80f, 1f);
                else if (d1 <= R * 1.8f && d1 > R) c = Color.Lerp(c, new Color(1f, 0.96f, 0.8f, 1f), 0.18f * (1f - (d1 - R) / (R * 0.8f)));
                c.a = a;
                Px[i] = c;
            }
        }
        Tex.SetPixels(Px);
        Tex.Apply();
        Directory.CreateDirectory(Path.GetFullPath(NightDir));
        File.WriteAllBytes(Path.GetFullPath(NightPath), Tex.EncodeToPNG());
        Object.DestroyImmediate(Tex);
        AssetDatabase.ImportAsset(NightPath);

        // Mismo import que el de dia, asi se ve igual en la Image //
            TextureImporter Imp_Day = AssetImporter.GetAtPath(DayPath) as TextureImporter;
            TextureImporter Imp = AssetImporter.GetAtPath(NightPath) as TextureImporter;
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
        Debug.Log("[Fondos] Generado " + NightPath);
        return true;
    }
}
#endif
