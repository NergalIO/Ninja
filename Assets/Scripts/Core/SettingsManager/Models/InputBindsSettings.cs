using System;
using UnityEngine;

namespace Ninja.Core.Settings.Models
{
    /// <summary>
    /// Настройки привязок клавиш (каркас на будущее).
    /// </summary>
    [Serializable]
    public sealed class InputBindsSettings
    {
        [SerializeField] public string OverridesJson = string.Empty;

        public InputBindsSettings Clone()
        {
            return new InputBindsSettings
            {
                OverridesJson = OverridesJson
            };
        }
    }
}

