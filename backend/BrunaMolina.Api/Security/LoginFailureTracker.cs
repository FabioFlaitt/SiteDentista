using Microsoft.Extensions.Caching.Memory;

namespace BrunaMolina.Api.Security;

/// <summary>
/// Bloqueio após senhas erradas, contado por (conta, IP) e não só por conta.
/// O bloqueio do Identity contava falhas da conta vindas de qualquer lugar: bastava
/// saber o e-mail da administradora e errar 5 vezes a cada 15 minutos para que ela
/// nunca mais conseguisse entrar. Aqui quem erra fica bloqueado só no próprio IP.
/// O IP fica apenas em memória, nunca é gravado.
/// </summary>
public sealed class LoginFailureTracker
{
    public const int MaxFailures = 5;
    public static readonly TimeSpan BlockDuration = TimeSpan.FromMinutes(15);

    private readonly IMemoryCache _cache;

    public LoginFailureTracker(IMemoryCache cache) => _cache = cache;

    public bool IsBlocked(Guid userId, string clientIp) =>
        _cache.TryGetValue(Key(userId, clientIp), out Counter? counter)
        && counter is not null
        && Volatile.Read(ref counter.Failures) >= MaxFailures;

    public void RecordFailure(Guid userId, string clientIp)
    {
        // A janela conta a partir da primeira falha; o bloqueio termina junto com ela.
        var counter = _cache.GetOrCreate(Key(userId, clientIp), entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = BlockDuration;
            return new Counter();
        })!;
        Interlocked.Increment(ref counter.Failures);
    }

    public void Reset(Guid userId, string clientIp) => _cache.Remove(Key(userId, clientIp));

    private static string Key(Guid userId, string clientIp) => $"login-failures|{userId:N}|{clientIp}";

    private sealed class Counter
    {
        public int Failures;
    }
}
