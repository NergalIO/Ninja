using System.Collections;

namespace Ninja.Core.Loader
{
    /// <summary>
    /// Интерфейс шага загрузки для универсального пайплайна.
    /// </summary>
    public interface ILoaderStep
    {
        /// <summary>
        /// Имя шага для отображения в UI.
        /// </summary>
        string StepName { get; }

        /// <summary>
        /// Вес шага в общем прогрессе (0..1). Суммарно не обязательно 1, пайплайн нормализует.
        /// </summary>
        float Weight { get; }

        /// <summary>
        /// Выполняет шаг загрузки.
        /// </summary>
        /// <param name="context">Контекст загрузки для передачи данных между шагами.</param>
        /// <returns>Корутина выполнения шага.</returns>
        IEnumerator Execute(LoaderContext context);
    }
}
