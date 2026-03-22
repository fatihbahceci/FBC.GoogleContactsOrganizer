using System.Collections.Concurrent;

namespace FBC.GoogleContactsOrganizer.Services;

/// <summary>
/// Singleton service for tracking bulk operation progress.
/// Uses operation IDs so multiple clients don't interfere.
/// </summary>
public class BulkProgressService
{
    // Only keep the latest operation (single-user app)
    private volatile ProgressState? _current;
    private volatile string? _operationId;

    public record ProgressState(string OperationId, int Current, int Total, string CurrentName, string Operation);

    public ProgressState? Current => _current;

    public string Start(string operation, int total)
    {
        var id = Guid.NewGuid().ToString("N")[..8];
        _operationId = id;
        _current = new ProgressState(id, 0, total, "", operation);
        return id;
    }

    public void Update(int current, string currentName)
    {
        var c = _current;
        if (c != null)
            _current = c with { Current = current, CurrentName = currentName };
    }

    public void UpdateTotal(int total)
    {
        var c = _current;
        if (c != null)
            _current = c with { Total = total };
    }

    public void Complete()
    {
        _current = null;
        _operationId = null;
    }
}
