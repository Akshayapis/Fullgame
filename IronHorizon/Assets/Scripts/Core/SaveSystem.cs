using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace IronHorizon.Core
{
    /// <summary>Atomic JSON persistency with lightweight tamper checksum for local progression.</summary>
    public static class SaveSystem
    {
        private static string SavePath
        {
            get { return Path.Combine(Application.persistentDataPath, GameConstants.SaveFileName); }
        }

        public static bool Exists()
        {
            return File.Exists(SavePath);
        }

        public static T Load<T>() where T : class, new()
        {
            try
            {
                if (!File.Exists(SavePath)) return new T();
                string raw = File.ReadAllText(SavePath, Encoding.UTF8);
                string json = Decode(raw);
                T data = JsonUtility.FromJson<T>(json);
                return data ?? new T();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SaveSystem] Could not load profile: " + e.Message);
                return new T();
            }
        }

        public static void Save<T>(T data) where T : class
        {
            try
            {
                string json = JsonUtility.ToJson(data, true);
                string raw = Encode(json);
                string dir = Path.GetDirectoryName(SavePath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string temp = SavePath + ".tmp";
                File.WriteAllText(temp, raw, Encoding.UTF8);
                if (File.Exists(SavePath)) File.Delete(SavePath);
                File.Move(temp, SavePath);
            }
            catch (Exception e)
            {
                Debug.LogError("[SaveSystem] Save failed: " + e.Message);
            }
        }

        public static void DeleteSave()
        {
            try { if (File.Exists(SavePath)) File.Delete(SavePath); }
            catch (Exception e) { Debug.LogWarning("[SaveSystem] Delete failed: " + e.Message); }
        }

        // Obfuscation + checksum deter casual offline editing; authoritative rewards are validated server-side.
        private static string Encode(string json)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            for (int i = 0; i < bytes.Length; i++) bytes[i] = (byte)(bytes[i] ^ GameConstants.SaveFileName[i % GameConstants.SaveFileName.Length]);
            string b64 = Convert.ToBase64String(bytes);
            return Checksum(b64) + "|" + b64;
        }

        private static string Decode(string raw)
        {
            int sep = raw.IndexOf('|');
            if (sep < 0) return raw; // legacy plain json
            string sum = raw.Substring(0, sep);
            string b64 = raw.Substring(sep + 1);
            if (sum != Checksum(b64)) throw new InvalidDataException("Profile checksum mismatch");
            byte[] bytes = Convert.FromBase64String(b64);
            for (int i = 0; i < bytes.Length; i++) bytes[i] = (byte)(bytes[i] ^ GameConstants.SaveFileName[i % GameConstants.SaveFileName.Length]);
            return Encoding.UTF8.GetString(bytes);
        }

        private static string Checksum(string s)
        {
            uint hash = 2166136261u;
            for (int i = 0; i < s.Length; i++)
            {
                hash ^= s[i];
                hash *= 16777619u;
            }
            return hash.ToString("X8");
        }
    }
}
