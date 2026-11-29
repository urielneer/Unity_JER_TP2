using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

// ============================================================================================ //
//  Guardado local entre sesiones, serializado y encriptado (extra opcional)                    //
// ============================================================================================ //
//  - Guarda partidas jugadas / ganadas / perdidas / racha y el ultimo nickname.                 //
//  - Se serializa a JSON (JsonUtility) y se encripta con AES-256 antes de escribir el archivo. //
//    La clave se deriva (PBKDF2) del id del dispositivo + una "sal" del juego, asi el archivo   //
//    copiado a otra PC no se puede leer, y editarlo a mano lo rompe (se detecta y se resetea).  //
//  - Archivo: Application.persistentDataPath/cowboy_stats.dat                                   //
// ============================================================================================ //
public static class PlayerStats
{
    [Serializable]
    private class Data
    {
        public int matches;
        public int wins;
        public int losses;
        public int bestStreak;
        public int currentStreak;
        public string lastNickname = "";
        public string lastPlayed = "";
    }

    private const string FileName = "cowboy_stats.dat";
    private static readonly byte[] Salt = Encoding.UTF8.GetBytes("CowboyProject-Equipo7-JenR");
    private static Data _data;

    private static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

    private static Data Current
    {
        get
        {
            if (_data == null) _data = Load();
            return _data;
        }
    }

    public static int Wins => Current.wins;
    public static int Losses => Current.losses;
    public static string LastNickname => Current.lastNickname;
    public static string Summary => $"{Current.matches} partidas · {Current.wins}G / {Current.losses}P · mejor racha {Current.bestStreak}";

    public static void RegisterMatch(bool won)
    {
        Data d = Current;
        d.matches++;
        if (won) { d.wins++; d.currentStreak++; d.bestStreak = Mathf.Max(d.bestStreak, d.currentStreak); }
        else     { d.losses++; d.currentStreak = 0; }
        if (Photon.Pun.PhotonNetwork.LocalPlayer != null) d.lastNickname = Photon.Pun.PhotonNetwork.LocalPlayer.NickName;
        d.lastPlayed = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
        Save();
    }

    public static void Save()
    {
        try
        {
            string json = JsonUtility.ToJson(Current);
            File.WriteAllBytes(FilePath, Encrypt(Encoding.UTF8.GetBytes(json)));
        }
        catch (Exception e) { Debug.LogWarning("[PlayerStats] No se pudo guardar: " + e.Message); }
    }

    private static Data Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return new Data();
            byte[] plain = Decrypt(File.ReadAllBytes(FilePath));
            Data d = JsonUtility.FromJson<Data>(Encoding.UTF8.GetString(plain));
            return d ?? new Data();
        }
        catch (Exception e)
        {
            // Archivo de otra PC o modificado a mano: no se puede desencriptar -> empezar de cero //
            Debug.LogWarning("[PlayerStats] Archivo invalido o alterado, se reinicia: " + e.Message);
            return new Data();
        }
    }

    #region    AES
        private static byte[] DeriveKey()
        {
            using (var kdf = new Rfc2898DeriveBytes(SystemInfo.deviceUniqueIdentifier, Salt, 10000))
                return kdf.GetBytes(32);
        }

        // Formato del archivo: [IV 16 bytes][datos cifrados] //
        private static byte[] Encrypt(byte[] plain)
        {
            using (Aes aes = Aes.Create())
            {
                aes.Key = DeriveKey();
                aes.GenerateIV();
                using (MemoryStream ms = new MemoryStream())
                {
                    ms.Write(aes.IV, 0, aes.IV.Length);
                    using (CryptoStream cs = new CryptoStream(ms, aes.CreateEncryptor(), CryptoStreamMode.Write))
                        cs.Write(plain, 0, plain.Length);
                    return ms.ToArray();
                }
            }
        }

        private static byte[] Decrypt(byte[] cipher)
        {
            using (Aes aes = Aes.Create())
            {
                aes.Key = DeriveKey();
                byte[] iv = new byte[16];
                Array.Copy(cipher, 0, iv, 0, 16);
                aes.IV = iv;
                using (MemoryStream ms = new MemoryStream(cipher, 16, cipher.Length - 16))
                using (CryptoStream cs = new CryptoStream(ms, aes.CreateDecryptor(), CryptoStreamMode.Read))
                using (MemoryStream output = new MemoryStream())
                {
                    cs.CopyTo(output);
                    return output.ToArray();
                }
            }
        }
    #endregion AES
}
