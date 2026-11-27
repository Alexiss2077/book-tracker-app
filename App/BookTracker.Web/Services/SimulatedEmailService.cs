using System.Collections.Concurrent;

namespace BookTracker.Web.Services;

public sealed record SimulatedEmailMessage(string To, string Subject, string Body, DateTime SentAtUtc);

public interface ISimulatedEmailService
{
    Task SendAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default);
    IReadOnlyList<SimulatedEmailMessage> GetOutboxSnapshot();
}

/// <summary>
/// Servicio de correo simulado (fuera de alcance SMTP real).
/// Nunca escribe tokens o secretos en los logs del servidor.
/// </summary>
public sealed class SimulatedEmailService : ISimulatedEmailService
{
    private readonly ConcurrentQueue<SimulatedEmailMessage> _outbox = new();
    private readonly IClock _clock;
    private readonly ILogger<SimulatedEmailService> _logger;

    public SimulatedEmailService(IClock clock, ILogger<SimulatedEmailService> logger)
    {
        _clock = clock;
        _logger = logger;
    }

    public Task SendAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default)
    {
        _outbox.Enqueue(new SimulatedEmailMessage(toEmail, subject, body, _clock.UtcNow));
        // Nunca registrar el cuerpo ni tokens en logs
        _logger.LogInformation("Correo simulado encolado con asunto '{Subject}'.", subject);
        return Task.CompletedTask;
    }

    public IReadOnlyList<SimulatedEmailMessage> GetOutboxSnapshot() => _outbox.ToArray();
}
