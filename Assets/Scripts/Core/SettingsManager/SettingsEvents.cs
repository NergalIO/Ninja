using Ninja.Core.Settings.Models;
using Ninja.Core.EventDriven;

namespace Ninja.Core.Settings.Events
{
    /// <summary>
    /// Событие запроса применения настроек.
    /// </summary>
    public readonly struct ApplySettingsRequested : IEvent
    {
    }

    /// <summary>
    /// Событие изменения настроек аудио (каркас).
    /// </summary>
    public readonly struct AudioSettingsChanged : IEvent
    {
        public readonly AudioSettings Audio;

        public AudioSettingsChanged(AudioSettings audio)
        {
            Audio = audio;
        }
    }

    public readonly struct LanguageChanged : IEvent
    {
        public readonly string Language;

        public LanguageChanged(string language)
        {
            Language = language;
        }
    }

    /// <summary>
    /// Событие изменения настроек графики.
    /// </summary>
    public readonly struct GraphicsSettingsChanged : IEvent
    {
        public readonly GraphicsSettings Graphics;

        public GraphicsSettingsChanged(GraphicsSettings graphics)
        {
            Graphics = graphics;
        }
    }

    /// <summary>
    /// Событие изменения привязок клавиш (каркас).
    /// </summary>
    public readonly struct InputBindsSettingsChanged : IEvent
    {
        public readonly InputBindsSettings InputBinds;

        public InputBindsSettingsChanged(InputBindsSettings inputBinds)
        {
            InputBinds = inputBinds;
        }
    }

    /// <summary>
    /// Событие изменения настроек экрана.
    /// </summary>
    public readonly struct MainSettingsChanged : IEvent
    {
        public readonly MainSettings Main;

        public MainSettingsChanged(MainSettings main)
        {
            Main = main;
        }
    }

    /// <summary>
    /// Событие запроса сохранения настроек.
    /// </summary>
    public readonly struct SaveSettingsRequested : IEvent
    {
    }

    /// <summary>
    /// Событие изменения настроек.
    /// </summary>
    public readonly struct SettingsChanged : IEvent
    {
        public readonly SettingsData Data;

        public SettingsChanged(SettingsData data)
        {
            Data = data;
        }
    }

    /// <summary>
    /// Событие загрузки настроек.
    /// </summary>
    public readonly struct SettingsLoaded : IEvent
    {
        public readonly SettingsData Data;

        public SettingsLoaded(SettingsData data)
        {
            Data = data;
        }
    }

    /// <summary>
    /// Событие сохранения настроек.
    /// </summary>
    public readonly struct SettingsSaved : IEvent
    {
    }
}