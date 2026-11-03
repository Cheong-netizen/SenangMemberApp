using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Caching.Memory;
using SenangMemberApp.Shared.Services;

namespace SenangMemberApp.Web.Services;

public sealed class MemberVerificationService(IWahaVerificationSender sender, TimeProvider clock) : IMemberVerificationService, IDisposable
{
    private readonly MemoryCache _cache = new(new MemoryCacheOptions { SizeLimit = 10000 });
    private readonly object _sync = new();
    private readonly Queue<DateTimeOffset> _recentSends = new();
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);
    private const int CooldownSeconds = 60;

    public async Task<MemberVerificationChallenge> RequestCodeAsync(string phone, string purpose, CancellationToken ct = default)
    {
        var number = WahaVerificationSender.NormalizePhone(phone);
        if (purpose is not ("registration" or "password-reset"))
            throw new ArgumentException("Invalid verification purpose.");

        var now = clock.GetUtcNow();
        lock (_sync)
        {
            _cache.TryGetValue<PhoneState>("phone:" + number, out var previous);
            while (_recentSends.TryPeek(out var sent) && now - sent >= TimeSpan.FromMinutes(1))
                _recentSends.Dequeue();
            if (previous?.NextSend > now || _recentSends.Count >= 30)
                throw new MemberVerificationException("Please wait before requesting another verification code.", HttpStatusCode.TooManyRequests);
            _recentSends.Enqueue(now);
            _cache.Set("phone:" + number,
                new PhoneState(previous?.ChallengeId, now.AddSeconds(CooldownSeconds)),
                new MemoryCacheEntryOptions().SetSize(1).SetAbsoluteExpiration(TimeSpan.FromMinutes(10)));
        }

        var challengeId = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var code = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        var message = purpose == "registration"
            ? $"Your SenangMember registration verification code is: {code}. Valid for 5 minutes. Do not share this code."
            : $"Your SenangMember password reset verification code is: {code}. Valid for 5 minutes. Do not share this code.";
        await sender.SendAsync(number, message, ct);

        lock (_sync)
        {
            _cache.TryGetValue<PhoneState>("phone:" + number, out var previous);
            if (previous?.ChallengeId is { } oldId) _cache.Remove("challenge:" + oldId);
            _cache.Set("challenge:" + challengeId, new Challenge(Hash(challengeId, code), clock.GetUtcNow().Add(Lifetime)),
                new MemoryCacheEntryOptions().SetSize(1).SetAbsoluteExpiration(Lifetime));
            _cache.Set("phone:" + number, new PhoneState(challengeId, now.AddSeconds(CooldownSeconds)),
                new MemoryCacheEntryOptions().SetSize(1).SetAbsoluteExpiration(TimeSpan.FromMinutes(10)));
        }
        return new MemberVerificationChallenge(challengeId, CooldownSeconds);
    }

    public Task<bool> VerifyCodeAsync(string challengeId, string code, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(challengeId) || challengeId.Length != 64 ||
            !Regex.IsMatch(code ?? "", @"^[0-9]{6}$")) return Task.FromResult(false);
        lock (_sync)
        {
            if (!_cache.TryGetValue<Challenge>("challenge:" + challengeId, out var state) || state is null || state.ExpiresAt <= clock.GetUtcNow())
                return Task.FromResult(false);
            state.Attempts++;
            var verified = CryptographicOperations.FixedTimeEquals(state.Hash, Hash(challengeId, code!));
            if (verified || state.Attempts >= 5) _cache.Remove("challenge:" + challengeId);
            return Task.FromResult(verified);
        }
    }

    private static byte[] Hash(string challengeId, string code) => SHA256.HashData(Encoding.UTF8.GetBytes(challengeId + code));
    public void Dispose() => _cache.Dispose();
    private sealed record PhoneState(string? ChallengeId, DateTimeOffset NextSend);
    private sealed class Challenge(byte[] hash, DateTimeOffset expiresAt)
    {
        public byte[] Hash { get; } = hash;
        public DateTimeOffset ExpiresAt { get; } = expiresAt;
        public int Attempts { get; set; }
    }
}
