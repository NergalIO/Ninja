using System;

namespace Ninja.Menus.Settings.Helpers
{
    /// <summary>
    /// Структура для защиты от рекурсивных обновлений UI.
    /// Использование: using var _ = new UiUpdateGuard(component);
    /// </summary>
    public readonly struct UiUpdateGuard : IDisposable
    {
        private readonly IUiUpdateGuardTarget _target;

        public UiUpdateGuard(IUiUpdateGuardTarget target)
        {
            _target = target;
            _target?.BeginUiUpdate();
        }

        public void Dispose()
        {
            _target?.EndUiUpdate();
        }
    }

    /// <summary>
    /// Интерфейс для компонентов, которые используют UiUpdateGuard.
    /// </summary>
    public interface IUiUpdateGuardTarget
    {
        void BeginUiUpdate();
        void EndUiUpdate();
        bool IsUpdatingUi { get; }
    }
}
