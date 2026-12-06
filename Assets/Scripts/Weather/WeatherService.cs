using System;
using System.Collections;
using Photon.Pun;
using UnityEngine;
using UnityEngine.Networking;
using Hashtable = ExitGames.Client.Photon.Hashtable;

// ============================================================================================ //
//  Consumo de API: clima real (Open-Meteo, gratis y sin API key)                                //
// ============================================================================================ //
//  - Solo el MASTER consulta la API (una vez por sala) y publica el resultado en las Room      //
//    Properties. Asi los dos jugadores ven el MISMO clima aunque esten en ciudades distintas,  //
//    y no le pegamos a la API dos veces.                                                       //
//  - Si la API falla o no hay internet: se usa "despejado" y el juego sigue igual.             //
//  - El componente Climate (en el HUD) lee las properties y tiñe la escena.                    //
//  - Se puede apagar desde Live-Ops con "weather_enabled".                                     //
//  - DOS CIUDADES: Buenos Aires y Tokio (12 h de diferencia: cuando aca es de dia, alla es    //
//    de noche). Cualquier jugador cambia la ciudad con el boton de abajo a la derecha; la      //
//    eleccion se guarda en la sala ("wx.ci") y el Master vuelve a consultar la API.            //
// ============================================================================================ //
public class WeatherService : MonoBehaviourPunCallbacks
{
    public static WeatherService Instance { get; private set; }

    // Ciudades disponibles (lat / lon reales) //
    public struct City { public string Name; public float Lat, Lon; public City(string n, float la, float lo) { Name = n; Lat = la; Lon = lo; } }
    public static readonly City[] Cities =
    {
        new City("Buenos Aires", -34.61f, -58.38f),
        new City("Tokio",         35.68f, 139.69f),
    };
    public const string KeyCityIndex = "wx.ci"; // int: ciudad elegida //
    [SerializeField] private int _timeoutSeconds = 6;
    private Coroutine _fetch;

    public static int SelectedCityIndex
    {
        get
        {
            if (PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(KeyCityIndex, out object v) && v is int i && i >= 0 && i < Cities.Length) return i;
            return 0;
        }
    }
    public static event Action OnCityChanged;

    // Cualquier jugador puede pedir el cambio: queda en la sala y el Master consulta la API //
    public static void RequestCity(int Int_Index)
    {
        if (!PhotonNetwork.InRoom) return;
        Int_Index = ((Int_Index % Cities.Length) + Cities.Length) % Cities.Length;
        PhotonNetwork.CurrentRoom.SetCustomProperties(new Hashtable { { KeyCityIndex, Int_Index } });
    }
    public static void RequestNextCity() { RequestCity(SelectedCityIndex + 1); }

    public const string KeyKind = "wx.k";   // int WeatherKind //
    public const string KeyTemp = "wx.t";   // float °C //
    public const string KeyDay  = "wx.d";   // bool //
    public const string KeyCity = "wx.c";   // string //
    public const string KeyOk   = "wx.ok";  // bool: true = dato REAL de la API //
    [SerializeField] private int _retries = 3;

    public enum WeatherKind { Clear = 0, Cloudy = 1, Fog = 2, Rain = 3, Snow = 4, Storm = 5 }

    public static event Action OnWeatherChanged;

    [Serializable] private class OpenMeteoResponse { public Current current; }
    [Serializable] private class Current { public float temperature_2m; public int weather_code; public int is_day; }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }

    public void FetchAndPublish()
    {
        if (!DuelConfig.WeatherEnabled) return;
        // Si habia una consulta en curso (de la ciudad anterior), se cancela //
            if (_fetch != null) StopCoroutine(_fetch);
        _fetch = StartCoroutine(FetchRoutine(SelectedCityIndex));
    }

    private IEnumerator FetchRoutine(int Int_City)
    {
        // Reintentos: antes, si la primera consulta fallaba, se mostraba un valor inventado (20°C despejado) //
        for (int attempt = 1; attempt <= _retries; attempt++)
        {
            bool done = false, ok = false;
            yield return FetchOnce(Int_City, attempt, r => { ok = r; done = true; });
            if (done && ok) yield break;
            yield return new WaitForSecondsRealtime(2f * attempt);
        }
        // Sin datos reales: avisar en vez de inventar //
            if (PhotonNetwork.InRoom && PhotonNetwork.IsMasterClient)
                PhotonNetwork.CurrentRoom.SetCustomProperties(new Hashtable { { KeyKind, 0 }, { KeyOk, false }, { KeyCity, Cities[Int_City].Name } });
        _fetch = null;
    }

    private IEnumerator FetchOnce(int Int_City, int attempt, Action<bool> result)
    {
        City c = Cities[Int_City];
        string _cityName = c.Name;
        float _latitude = c.Lat, _longitude = c.Lon;
        string url = string.Format(System.Globalization.CultureInfo.InvariantCulture,
            "https://api.open-meteo.com/v1/forecast?latitude={0:0.00}&longitude={1:0.00}&current=temperature_2m,weather_code,is_day",
            _latitude, _longitude);
        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.timeout = _timeoutSeconds + 4 * (attempt - 1);
            yield return request.SendWebRequest();

            WeatherKind kind = WeatherKind.Clear;
            float temp = 0f;
            bool isDay = true;
            bool ok = false;
            if (request.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    OpenMeteoResponse data = JsonUtility.FromJson<OpenMeteoResponse>(request.downloadHandler.text);
                    if (data != null && data.current != null)
                    {
                        kind = FromWmoCode(data.current.weather_code);
                        temp = data.current.temperature_2m;
                        isDay = data.current.is_day == 1;
                        ok = true;
                        Debug.Log($"[Weather] {_cityName}: codigo {data.current.weather_code} -> {kind}, {temp:0.0}°C, dia={isDay}");
                    }
                }
                catch (Exception e) { Debug.LogWarning("[Weather] Respuesta invalida: " + e.Message); }
            }
            else Debug.LogWarning($"[Weather] Intento {attempt}: no se pudo consultar el clima: {request.error}");

            // Si mientras esperabamos cambiaron de ciudad, este resultado ya no sirve //
                if (ok && Int_City != SelectedCityIndex) { result(true); yield break; }
            if (ok && PhotonNetwork.InRoom && PhotonNetwork.IsMasterClient)
                PhotonNetwork.CurrentRoom.SetCustomProperties(new Hashtable
                {
                    { KeyKind, (int)kind }, { KeyTemp, temp }, { KeyDay, isDay }, { KeyCity, _cityName }, { KeyOk, true }
                });
            result(ok);
        }
    }

    // Codigos WMO que usa Open-Meteo -> categorias simples para el juego //
    private static WeatherKind FromWmoCode(int code)
    {
        if (code <= 1) return WeatherKind.Clear;
        if (code <= 3) return WeatherKind.Cloudy;
        if (code == 45 || code == 48) return WeatherKind.Fog;
        if (code >= 71 && code <= 77) return WeatherKind.Snow;
        if (code == 85 || code == 86) return WeatherKind.Snow;
        if (code >= 95) return WeatherKind.Storm;
        return WeatherKind.Rain; // llovizna, lluvia, chaparrones //
    }

    public override void OnRoomPropertiesUpdate(Hashtable changed)
    {
        if (changed.ContainsKey(KeyCityIndex))
        {
            OnCityChanged?.Invoke();
            Debug.Log("[Weather] Ciudad elegida: " + Cities[SelectedCityIndex].Name);
            if (PhotonNetwork.IsMasterClient) FetchAndPublish();
        }
        // Cualquier dato del clima (antes solo "wx.k": si pasaba de despejado de dia a despejado //
        // de noche no se actualizaba) //
            if (changed.ContainsKey(KeyKind) || changed.ContainsKey(KeyDay) || changed.ContainsKey(KeyTemp) || changed.ContainsKey(KeyOk) || changed.ContainsKey(KeyCity))
                OnWeatherChanged?.Invoke();
    }

    public override void OnJoinedRoom()
    {
        if (PhotonNetwork.CurrentRoom.CustomProperties.ContainsKey(KeyKind)) OnWeatherChanged?.Invoke();
        OnCityChanged?.Invoke();
    }

    // Lectura para la UI //
    public static bool TryGetCurrent(out WeatherKind kind, out float temp, out bool isDay, out string city)
    {
        kind = WeatherKind.Clear; temp = 0f; isDay = true; city = "";
        if (!PhotonNetwork.InRoom) return false;
        Hashtable props = PhotonNetwork.CurrentRoom.CustomProperties;
        if (!props.TryGetValue(KeyKind, out object k) || !(k is int ki)) return false;
        kind = (WeatherKind)ki;
        if (props.TryGetValue(KeyTemp, out object t) && t is float tf) temp = tf;
        if (props.TryGetValue(KeyDay, out object d) && d is bool db) isDay = db;
        if (props.TryGetValue(KeyCity, out object c) && c is string cs) city = cs;
        // Si la API fallo, no hay dato real que mostrar //
            if (props.TryGetValue(KeyOk, out object o) && o is bool ob && !ob) return false;
        return true;
    }

    // UN solo formato para mostrar el clima (lo usan el HUD y el boton de ciudad) //
    public static string DescribeCurrent()
    {
        string Str_City = Cities[SelectedCityIndex].Name;
        if (TryGetCurrent(out WeatherKind Kind, out float Temp, out bool Day, out string Shown) && Shown == Str_City)
            return $"{Str_City}: {Describe(Kind)} {Temp:0}°C · {(Day ? Loc.Get("ClimaDia", "Día") : Loc.Get("ClimaNoche", "Noche"))}";
        bool Failed = PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(KeyOk, out object O) && O is bool B && !B;
        if (Failed) return $"{Str_City}: {Loc.Get("ClimaNoDisponible", "Clima no disponible")}";
        return Str_City + "...";   // consultando la API //
    }
    public static string ChangeCityHint => "[C] " + Loc.Get("ClimaCambiar", "Cambiar ciudad");

    public static string Describe(WeatherKind kind)
    {
        switch (kind)
        {
            case WeatherKind.Clear:  return Loc.Get("ClimaDespejado", "Despejado");
            case WeatherKind.Cloudy: return Loc.Get("ClimaNublado", "Nublado");
            case WeatherKind.Fog:    return Loc.Get("ClimaNiebla", "Niebla");
            case WeatherKind.Rain:   return Loc.Get("ClimaLluvia", "Lluvia");
            case WeatherKind.Snow:   return Loc.Get("ClimaNieve", "Nieve");
            default:                 return Loc.Get("ClimaTormenta", "Tormenta");
        }
    }
}
