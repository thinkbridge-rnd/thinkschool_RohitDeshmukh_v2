namespace VelocityHR.Contracts;

/// <summary>What the other modules can ask the Jobs module. They never read its tables.</summary>
public interface IJobs
{
    Task<JobInfo?> FindAsync(int jobId, CancellationToken ct);
}

public sealed record JobInfo(int Id, string OwnerId, string OwnerEmail, string Title, bool IsOpen);
