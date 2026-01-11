using UnityEngine;


namespace Ninja.Utils
{
    public class GameLogger
    {
        private static readonly bool EnableLogging = true;

        public static void Log(string sender, string message, bool objectEnableLogging = true)
        {
            if (!objectEnableLogging || !EnableLogging)
                return;
            Debug.Log($"[{sender}] {message}");
        }

        public static void Warning(string sender, string message, bool objectEnableLogging = true)
        {
            if (!objectEnableLogging || !EnableLogging)
                return;
            Debug.LogWarning($"[{sender}] {message}");
        }

        public static void Error(string sender, string message, bool objectEnableLogging = true)
        {
            if (!objectEnableLogging || !EnableLogging)
                return;
            Debug.LogError($"[{sender}] {message}");
        }

        public static void Assertion(string sender, string message, bool objectEnableLogging = true)
        {
            if (!objectEnableLogging || !EnableLogging)
                return;
            Debug.LogAssertion($"[{sender}] {message}");
        }

        public static void Exception(System.Exception exception, bool objectEnableLogging = true)
        {
            if (!objectEnableLogging || !EnableLogging)
                return;
            Debug.LogException(exception);
        }
    }
}