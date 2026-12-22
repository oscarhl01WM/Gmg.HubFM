namespace Hub.SyncWorker.Sync;

public enum SyncAttemptResult { Retrying, Failed, Completed }
public enum SyncAttemptError { None, TransientSource, Source, Hub }
public sealed record SyncAttemptEvent(string ExecutionId, int Attempt, SyncAttemptResult Result, SyncAttemptError Error);

/// <summary>El destino y su retención se aprobarán por separado; no añade telemetría.</summary>
public interface ISyncAttemptSink
{
    void Write(SyncAttemptEvent entry);
}

/// <summary>Solo permite campos y categorías conocidos, nunca respuestas ni excepciones externas.</summary>
public sealed class SyncAttemptLogger(ISyncAttemptSink sink)
{
    public void Record(string executionId, int attempt, SyncAttemptResult result, SyncAttemptError error)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executionId);
        if (executionId.Any(char.IsControl)) throw new ArgumentException("Identificador no válido.", nameof(executionId));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(attempt);
        if (!Enum.IsDefined(result)) throw new ArgumentOutOfRangeException(nameof(result));
        if (!Enum.IsDefined(error)) throw new ArgumentOutOfRangeException(nameof(error));
        sink.Write(new SyncAttemptEvent(executionId, attempt, result, error));
    }
}
