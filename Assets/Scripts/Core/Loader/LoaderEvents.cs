using Ninja.Core.EventDriven;

namespace Ninja.Core.Loader
{
    /// <summary>
    /// Событие начала выполнения шага загрузки.
    /// </summary>
    public readonly struct LoaderStepStarted : IEvent
    {
        public readonly System.Guid? RequestId;
        public readonly string StepName;
        public readonly float StepWeight;

        public LoaderStepStarted(string stepName, float stepWeight, System.Guid? requestId = null)
        {
            StepName = stepName;
            StepWeight = stepWeight;
            RequestId = requestId;
        }
    }

    /// <summary>
    /// Событие завершения выполнения шага загрузки.
    /// </summary>
    public readonly struct LoaderStepCompleted : IEvent
    {
        public readonly System.Guid? RequestId;
        public readonly string StepName;

        public LoaderStepCompleted(string stepName, System.Guid? requestId = null)
        {
            StepName = stepName;
            RequestId = requestId;
        }
    }

    /// <summary>
    /// Событие обновления прогресса загрузки.
    /// </summary>
    public readonly struct LoaderProgressUpdated : IEvent
    {
        public readonly System.Guid? RequestId;
        public readonly float TotalProgress;
        public readonly string CurrentStepName;
        public readonly float CurrentStepProgress;

        public LoaderProgressUpdated(float totalProgress, string currentStepName, float currentStepProgress, System.Guid? requestId = null)
        {
            TotalProgress = totalProgress;
            CurrentStepName = currentStepName;
            CurrentStepProgress = currentStepProgress;
            RequestId = requestId;
        }
    }

    /// <summary>
    /// Событие ошибки при загрузке.
    /// </summary>
    public readonly struct LoaderFailed : IEvent
    {
        public readonly System.Guid? RequestId;
        public readonly string StepName;
        public readonly string ErrorMessage;
        public readonly System.Exception Exception;

        public LoaderFailed(string stepName, string errorMessage, System.Guid? requestId = null, System.Exception exception = null)
        {
            StepName = stepName;
            ErrorMessage = errorMessage;
            RequestId = requestId;
            Exception = exception;
        }
    }

    /// <summary>
    /// Событие завершения всей загрузки.
    /// </summary>
    public readonly struct LoaderCompleted : IEvent
    {
        public readonly System.Guid? RequestId;

        public LoaderCompleted(System.Guid? requestId = null)
        {
            RequestId = requestId;
        }
    }
}
