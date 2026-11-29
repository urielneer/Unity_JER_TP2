using System.Collections.Generic;
using Photon.Pun;
using Hashtable = ExitGames.Client.Photon.Hashtable;

// Parametros de balance del duelo. //
// - Los valores por defecto estan aca (si no hay internet o Remote Config falla, se usan estos). //
// - LiveOpsManager los pisa con lo que venga de Unity Remote Config. //
// - El Master los publica en la sala ("cfg.*") para que AMBOS clientes jueguen con los mismos //
//   numeros aunque cada uno haya bajado una config distinta (o ninguna). //
public static class DuelConfig
{
    #region    Valores (nombre de la key en Remote Config entre comillas)
        public static int   MaxHealth          = 3;     // "max_health" //
        public static int   MaxAmmo            = 6;     // "max_ammo" //
        public static int   HornCharges        = 2;     // "horn_charges" //
        public static float StunSeconds        = 2.5f;  // "stun_seconds" //
        public static float IntroSeconds       = 4f;    // "intro_seconds" //
        public static float PrepSeconds        = 8f;    // "prep_seconds" //
        public static float ActionSeconds      = 6f;    // "action_seconds" //
        public static float ReconnectWait      = 25f;   // "reconnect_wait" (no puede superar PlayerTtl = 30 s) //
        public static float RestartDelay       = 6f;    // "restart_delay" //
        public static bool  PowerUpsEnabled    = true;  // "powerups_enabled"  (feature toggle) //
        public static float PowerUpChance      = 0.35f; // "powerup_chance" //
        public static bool  WeatherEnabled     = true;  // "weather_enabled"   (feature toggle) //
        // Lag compensation //
        public static float MaxRewind          = 0.35f; // "max_rewind": cuanto puede "rebobinar" el Master (s) //
        public static float ResolveBuffer      = 0.20f; // "resolve_buffer": espera antes de resolver disparos casi simultaneos //
        public static float ActionGrace        = 0.15f; // "action_grace": margen en los bordes de la fase de accion //
    #endregion Valores

    #region    Red - Publicacion en la sala
        private const string Prefix = "cfg.";

        public static Hashtable ToRoomProps()
        {
            return new Hashtable
            {
                { Prefix + "hp",  MaxHealth },
                { Prefix + "am",  MaxAmmo },
                { Prefix + "hn",  HornCharges },
                { Prefix + "st",  StunSeconds },
                { Prefix + "in",  IntroSeconds },
                { Prefix + "pr",  PrepSeconds },
                { Prefix + "ac",  ActionSeconds },
                { Prefix + "rw",  ReconnectWait },
                { Prefix + "rd",  RestartDelay },
                { Prefix + "pe",  PowerUpsEnabled },
                { Prefix + "pc",  PowerUpChance },
                { Prefix + "we",  WeatherEnabled },
                { Prefix + "mr",  MaxRewind },
                { Prefix + "rb",  ResolveBuffer },
                { Prefix + "ag",  ActionGrace },
            };
        }

        // Se llama en OnRoomPropertiesUpdate en todos los clientes //
        public static void ApplyFromRoom(Hashtable props)
        {
            if (props == null) return;
            Read(props, "hp", ref MaxHealth);
            Read(props, "am", ref MaxAmmo);
            Read(props, "hn", ref HornCharges);
            Read(props, "st", ref StunSeconds);
            Read(props, "in", ref IntroSeconds);
            Read(props, "pr", ref PrepSeconds);
            Read(props, "ac", ref ActionSeconds);
            Read(props, "rw", ref ReconnectWait);
            Read(props, "rd", ref RestartDelay);
            Read(props, "pe", ref PowerUpsEnabled);
            Read(props, "pc", ref PowerUpChance);
            Read(props, "we", ref WeatherEnabled);
            Read(props, "mr", ref MaxRewind);
            Read(props, "rb", ref ResolveBuffer);
            Read(props, "ag", ref ActionGrace);
        }

        public static void PublishIfMaster()
        {
            if (PhotonNetwork.InRoom && PhotonNetwork.IsMasterClient)
                PhotonNetwork.CurrentRoom.SetCustomProperties(ToRoomProps());
        }

        private static void Read<T>(Hashtable props, string key, ref T target)
        {
            if (props.TryGetValue(Prefix + key, out object value) && value is T typed) target = typed;
        }
    #endregion Red - Publicacion en la sala

    #region    Debug
        public static IEnumerable<string> Describe()
        {
            yield return $"Vida {MaxHealth} | Balas {MaxAmmo} | Bocinas {HornCharges} | Stun {StunSeconds:0.0}s";
            yield return $"Prep {PrepSeconds:0.0}s | Accion {ActionSeconds:0.0}s | PowerUps {(PowerUpsEnabled ? "ON" : "OFF")} ({PowerUpChance:P0}) | Clima {(WeatherEnabled ? "ON" : "OFF")}";
            yield return $"Rewind max {MaxRewind * 1000f:0}ms | Buffer {ResolveBuffer * 1000f:0}ms | Gracia {ActionGrace * 1000f:0}ms";
        }
    #endregion Debug
}
