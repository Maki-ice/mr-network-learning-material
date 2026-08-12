using System.Collections.Generic;
using TryAR.PlantUML;

namespace TryAR.ExerciseManage
{
    /// <summary>
    /// Shared snapshot of the current exercise state for AI features.
    /// Hint generation, feedback generation, and future scenario generation
    /// should all build on this same representation.
    /// </summary>
    public sealed class ExerciseAIContext
    {
        public ExerciseAIContext(
            List<NetworkExerciseManager.CurrentConnection> currentConnections,
            string currentPlantUml,
            string answerPlantUml,
            int correctConnectionCount,
            int requiredConnectionCount,
            bool isCompleted,
            int errorCount,
            int hintRequestCount,
            ExerciseLogger.ExerciseSession session)
        {
            CurrentConnections = currentConnections ?? new List<NetworkExerciseManager.CurrentConnection>();
            CurrentPlantUml = currentPlantUml ?? string.Empty;
            AnswerPlantUml = answerPlantUml ?? string.Empty;
            CorrectConnectionCount = correctConnectionCount;
            RequiredConnectionCount = requiredConnectionCount;
            IsCompleted = isCompleted;
            ErrorCount = errorCount;
            HintRequestCount = hintRequestCount;
            Session = session;
        }

        public List<NetworkExerciseManager.CurrentConnection> CurrentConnections { get; }
        public string CurrentPlantUml { get; }
        public string AnswerPlantUml { get; }
        public int CorrectConnectionCount { get; }
        public int RequiredConnectionCount { get; }
        public bool IsCompleted { get; }
        public int ErrorCount { get; }
        public int HintRequestCount { get; }
        public ExerciseLogger.ExerciseSession Session { get; }
        public int CurrentConnectionCount => CurrentConnections.Count;
    }

    public static class ExerciseAIContextBuilder
    {
        public static ExerciseAIContext Build(NetworkExerciseManager exerciseManager, NetworkDiagramExporter diagramExporter)
        {
            var currentConnections = exerciseManager != null
                ? exerciseManager.GetCurrentConnections()
                : new List<NetworkExerciseManager.CurrentConnection>();

            string currentPlantUml = string.Empty;
            string answerPlantUml = string.Empty;
            int correctConnectionCount = 0;
            int requiredConnectionCount = 0;
            bool isCompleted = false;
            int errorCount = 0;

            if (exerciseManager != null)
            {
                requiredConnectionCount = exerciseManager.answerKey != null ? exerciseManager.answerKey.Count : 0;
                correctConnectionCount = exerciseManager.GetCorrectConnectionCount(currentConnections);
                isCompleted = exerciseManager.CheckCompletion(currentConnections);
                errorCount = exerciseManager.ErrorCount;

                if (diagramExporter != null)
                {
                    currentPlantUml = diagramExporter.GetPlantUMLCode(exerciseManager.allDevices, currentConnections);
                    answerPlantUml = diagramExporter.GetAnswerKeyPlantUMLCode(exerciseManager.answerKey);
                }
            }

            return new ExerciseAIContext(
                currentConnections,
                currentPlantUml,
                answerPlantUml,
                correctConnectionCount,
                requiredConnectionCount,
                isCompleted,
                errorCount,
                ExerciseLogger.Instance?.CurrentSession?.hintRequestCount ?? 0,
                ExerciseLogger.Instance?.CurrentSession);
        }
    }
}
