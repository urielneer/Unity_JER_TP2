using System;
using UnityEngine;
using UnityEngine.Localization.Settings;

// Acceso rapido a textos localizados para la UI que se arma por codigo (HUD del duelo). //
// Busca la clave en la tabla "TextosMenu"; si no existe (o la localizacion no termino de //
// cargar) usa el texto en castellano que se pasa como respaldo. //
public static class Loc
{
    public const string Table = "TextosMenu";

    public static string Get(string key, string fallback, params object[] args)
    {
        string text = null;
        try
        {
            if (LocalizationSettings.HasSettings && LocalizationSettings.InitializationOperation.IsDone)
                text = LocalizationSettings.StringDatabase.GetLocalizedString(Table, key);
        }
        catch (Exception) { text = null; }

        if (string.IsNullOrEmpty(text) || text.StartsWith("No translation found", StringComparison.Ordinal))
            text = fallback;

        if (args != null && args.Length > 0)
        {
            try { text = string.Format(text, args); }
            catch (FormatException) { Debug.LogWarning("[Loc] Formato invalido en la clave " + key); }
        }
        return text;
    }

    public static bool IsEnglish
    {
        get
        {
            try { return LocalizationSettings.SelectedLocale != null && LocalizationSettings.SelectedLocale.Identifier.Code == "en"; }
            catch { return false; }
        }
    }
}
