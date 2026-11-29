using Photon.Pun;
using Photon.Realtime;
using Hashtable = ExitGames.Client.Photon.Hashtable;

// Fases del duelo (GDD: ciclo Preparacion -> Accion hasta que gane alguien) //
public enum DuelPhase
{
    Waiting     = 0, // Esperando a que los dos jugadores carguen la escena //
    Intro       = 1, // Cuenta regresiva sincronizada "3, 2, 1" (evento sincronizado de inicio) //
    Preparation = 2, // Moverse / esconderse / bocina //
    Action      = 3, // UNA accion: disparar / recargar / bocina //
    Paused      = 4, // Un jugador se desconecto: esperando que reconecte //
    Ended       = 5  // Hay ganador //
}

// Que paso con un disparo (lo decide el Master) //
public enum ShotResult
{
    Miss          = 0, // No pego en nada / pego en cobertura //
    Hit           = 1, // Le saco una vida al rival //
    TargetHidden  = 2, // Rebobinando el tiempo, el rival ya estaba cubierto (lag compensation) //
    ShooterWasHit = 3, // El rival disparo antes y te pego: tu disparo no sale (quien disparo primero) //
    PowerUpTaken  = 4, // Le pegaste al power-up y es tuyo //
    PowerUpLost   = 5, // El otro le pego antes al power-up (concurrencia) //
    Rejected      = 6  // Fuera de tiempo / sin balas / ya usaste tu accion //
}

// Todo el estado compartido del duelo vive en las Room Custom Properties. //
// Ventajas: (1) el que entra o reconecta lo recibe automaticamente, (2) si el Master se va, //
// el nuevo Master lo hereda tal cual, (3) Photon solo manda las claves que cambian. //
// Las claves son cortas a proposito: viajan en cada actualizacion. //
public static class DuelState
{
    #region    Claves
        public const string Phase         = "d.ph";  // int DuelPhase //
        public const string PhaseId       = "d.id";  // int, sube en cada cambio de fase //
        public const string PhaseStart    = "d.t0";  // double PhotonNetwork.Time //
        public const string PhaseDuration = "d.du";  // float segundos //
        public const string Round         = "d.rn";  // int //
        public const string PlayerA       = "d.pa";  // int ActorNumber //
        public const string PlayerB       = "d.pb";  // int ActorNumber //
        public const string Winner        = "d.w";   // int ActorNumber (0 = nadie) //
        public const string WinReason     = "d.wr";  // int (0 vidas, 1 abandono) //
        public const string PausedPhase   = "d.pp";  // int fase a la que se vuelve //
        public const string PausedLeft    = "d.pl";  // float segundos que le quedaban a esa fase //
        public const string PausedActor   = "d.pw";  // int quien se desconecto //
        public const string PausedUntil   = "d.pu";  // double hasta cuando se lo espera //
        public const string PowerUpType   = "d.ut";  // int 0 ninguno / 1 vida / 2 recarga //
        public const string PowerUpId     = "d.ui";  // int id unico (para la concurrencia) //
        public const string PowerUpSlot   = "d.us";  // int posicion //
        public const string RestartAt     = "d.rs";  // double: cuando reiniciar la partida //
        public static string Hp(int actor)        => "d.hp" + actor;
        public static string Ammo(int actor)      => "d.am" + actor;
        public static string Horn(int actor)      => "d.hn" + actor;
        public static string StunUntil(int actor) => "d.st" + actor;
        public static string Score(int actor)     => "d.sc" + actor; // victorias en esta sala (revanchas) //
        // Jugador: ya cargo la escena de juego //
        public const string PlayerInGame  = "d.in";
    #endregion Claves

    #region    Lectura
        public static Hashtable Props => PhotonNetwork.CurrentRoom != null ? PhotonNetwork.CurrentRoom.CustomProperties : null;

        public static T Get<T>(string key, T fallback)
        {
            Hashtable props = Props;
            if (props == null || !props.TryGetValue(key, out object value) || value == null) return fallback;
            if (value is T typed) return typed;
            try { return (T)System.Convert.ChangeType(value, typeof(T)); }
            catch { return fallback; }
        }

        public static DuelPhase CurrentPhase => (DuelPhase)Get(Phase, 0);
        public static int CurrentPhaseId     => Get(PhaseId, 0);
        public static int CurrentRound       => Get(Round, 0);

        // Segundos que le quedan a la fase, calculado con el reloj compartido de Photon //
        // => los dos clientes ven el mismo numero sin importar el ping //
        public static float PhaseTimeLeft
        {
            get
            {
                double start = Get(PhaseStart, 0d);
                float duration = Get(PhaseDuration, 0f);
                return (float)System.Math.Max(0d, start + duration - PhotonNetwork.Time);
            }
        }

        public static int LocalActor => PhotonNetwork.LocalPlayer != null ? PhotonNetwork.LocalPlayer.ActorNumber : -1;

        public static int OpponentOf(int actor)
        {
            int a = Get(PlayerA, 0), b = Get(PlayerB, 0);
            if (a == actor) return b;
            if (b == actor) return a;
            // Todavia no arranco: buscar al otro en la sala //
                if (PhotonNetwork.CurrentRoom != null)
                    foreach (Player p in PhotonNetwork.CurrentRoom.Players.Values)
                        if (p.ActorNumber != actor) return p.ActorNumber;
            return 0;
        }

        public static string NickOf(int actor)
        {
            if (PhotonNetwork.CurrentRoom != null && PhotonNetwork.CurrentRoom.Players.TryGetValue(actor, out Player p) && !string.IsNullOrEmpty(p.NickName))
                return p.NickName;
            return "Jugador " + actor;
        }

        public static bool IsStunned(int actor) => PhotonNetwork.Time < Get(StunUntil(actor), 0d);
    #endregion Lectura
}
