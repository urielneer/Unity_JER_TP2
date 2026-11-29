using System;
using System.Threading.Tasks;
using Photon.Pun;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.RemoteConfig;
using UnityEngine;

// ============================================================================================ //
//  LIVE-OPS con Unity Remote Config                                                            //
// ============================================================================================ //
//  - Al abrir el juego baja la configuracion del dashboard de Unity Cloud                      //
//    (Remote Config) y pisa los valores de DuelConfig.                                         //
//  - Parametros: vida, balas, duracion de fases, stun, chance de power-up, etc.                //
//  - Feature toggles: "powerups_enabled" y "weather_enabled" prenden/apagan features enteras.  //
//  - Para que los dos jugadores jueguen con LOS MISMOS valores, el Master los publica en la    //
//    sala al empezar cada partida (DuelConfig.ToRoomProps). Un cliente con una config vieja    //
//    igual juega con la del Master.                                                            //
//  - Si no hay internet o el proyecto no esta vinculado: se usan los valores por defecto.      //
//  - F1 (panel de red) muestra la config activa y permite volver a bajarla en vivo.            //
// ============================================================================================ //
public class LiveOpsManager : MonoBehaviour
{
    public static LiveOpsManager Instance { get; private set; }

    // Remote Config pide estas dos estructuras (atributos para segmentar; no usamos ninguno) //
    private struct UserAttributes { }
    private struct AppAttributes { public string version; }

    public static string LastStatus { get; private set; } = "Sin consultar";

    // Evento de Live-Ops (contenido que se prende y apaga desde el dashboard, sin nueva build) //
    //  "event_enabled" (bool), "event_text_es" / "event_text_en" (string), "event_color" (string, ej "#FFB000") //
    public static bool   EventEnabled { get; private set; }
    public static string EventTextEs  { get; private set; } = "";
    public static string EventTextEn  { get; private set; } = "";
    public static Color  EventColor   { get; private set; } = new Color(1f, 0.69f, 0f);
    public static string EventText => Loc.IsEnglish && !string.IsNullOrEmpty(EventTextEn) ? EventTextEn : EventTextEs;
    public static DateTime LastFetch { get; private set; }
    public static event Action OnConfigApplied;

    private bool _initialized;

    private async void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        await FetchAsync();
    }

    public async Task FetchAsync()
    {
        try
        {
            if (!_initialized)
            {
                LastStatus = "Conectando a Unity Services...";
                if (UnityServices.State == ServicesInitializationState.Uninitialized)
                    await UnityServices.InitializeAsync();
                if (!AuthenticationService.Instance.IsSignedIn)
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();
                RemoteConfigService.Instance.FetchCompleted += ApplyRemoteSettings;
                _initialized = true;
            }
            LastStatus = "Descargando configuracion...";
            await RemoteConfigService.Instance.FetchConfigsAsync(new UserAttributes(), new AppAttributes { version = Application.version });
        }
        catch (Exception e)
        {
            LastStatus = "Sin Remote Config (valores por defecto): " + e.Message;
            Debug.LogWarning("[LiveOps] " + LastStatus);
        }
    }

    private void ApplyRemoteSettings(ConfigResponse response)
    {
        LastFetch = DateTime.Now;
        switch (response.requestOrigin)
        {
            case ConfigOrigin.Default:
                LastStatus = "Sin config remota: valores por defecto";
                break;
            case ConfigOrigin.Cached:
                LastStatus = "Config en cache (sin conexion)";
                break;
            case ConfigOrigin.Remote:
                LastStatus = "Config remota aplicada " + LastFetch.ToString("HH:mm:ss");
                break;
        }
        RuntimeConfig cfg = RemoteConfigService.Instance.appConfig;
        DuelConfig.MaxHealth       = cfg.GetInt  ("max_health",       DuelConfig.MaxHealth);
        DuelConfig.MaxAmmo         = cfg.GetInt  ("max_ammo",         DuelConfig.MaxAmmo);
        DuelConfig.HornCharges     = cfg.GetInt  ("horn_charges",     DuelConfig.HornCharges);
        DuelConfig.StunSeconds     = cfg.GetFloat("stun_seconds",     DuelConfig.StunSeconds);
        DuelConfig.IntroSeconds    = cfg.GetFloat("intro_seconds",    DuelConfig.IntroSeconds);
        DuelConfig.PrepSeconds     = cfg.GetFloat("prep_seconds",     DuelConfig.PrepSeconds);
        DuelConfig.ActionSeconds   = cfg.GetFloat("action_seconds",   DuelConfig.ActionSeconds);
        DuelConfig.ReconnectWait   = Mathf.Min(cfg.GetFloat("reconnect_wait", DuelConfig.ReconnectWait), PhotonSeamlessReconnection.PlayerTtlMs / 1000f - 2f);
        DuelConfig.RestartDelay    = cfg.GetFloat("restart_delay",    DuelConfig.RestartDelay);
        DuelConfig.PowerUpsEnabled = cfg.GetBool ("powerups_enabled", DuelConfig.PowerUpsEnabled);
        DuelConfig.PowerUpChance   = cfg.GetFloat("powerup_chance",   DuelConfig.PowerUpChance);
        DuelConfig.WeatherEnabled  = cfg.GetBool ("weather_enabled",  DuelConfig.WeatherEnabled);
        DuelConfig.MaxRewind       = cfg.GetFloat("max_rewind",       DuelConfig.MaxRewind);
        DuelConfig.ResolveBuffer   = cfg.GetFloat("resolve_buffer",   DuelConfig.ResolveBuffer);
        DuelConfig.ActionGrace     = cfg.GetFloat("action_grace",     DuelConfig.ActionGrace);
        EventEnabled = cfg.GetBool("event_enabled", false);
        EventTextEs  = cfg.GetString("event_text_es", "");
        EventTextEn  = cfg.GetString("event_text_en", "");
        if (ColorUtility.TryParseHtmlString(cfg.GetString("event_color", "#FFB000"), out Color c)) EventColor = c;
        Debug.Log("[LiveOps] " + LastStatus + "\n" + string.Join("\n", DuelConfig.Describe()) + $"\nEvento: {(EventEnabled ? EventText : "apagado")}");

        // En una sala: el Master publica, los demas vuelven a la config de la sala //
            if (PhotonNetwork.InRoom)
            {
                if (PhotonNetwork.IsMasterClient) DuelConfig.PublishIfMaster();
                else DuelConfig.ApplyFromRoom(PhotonNetwork.CurrentRoom.CustomProperties);
            }
        OnConfigApplied?.Invoke();
    }
}
