using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Security.Cryptography;

namespace Queasy.Domain.Games;

/// <summary>The six-digit code players type to join a game.</summary>
public readonly record struct RoomCode
{
    public const int Length = 6;
    private const int Combinations = 1_000_000;

    private RoomCode(string value) => Value = value;

    public string Value { get; }

    public static RoomCode Generate() =>
        new(RandomNumberGenerator.GetInt32(Combinations).ToString("D6", CultureInfo.InvariantCulture));

    public static bool TryParse([NotNullWhen(true)] string? input, out RoomCode code)
    {
        var candidate = input?.Trim();

        if (candidate is { Length: Length } && candidate.All(char.IsAsciiDigit))
        {
            code = new RoomCode(candidate);
            return true;
        }

        code = default;
        return false;
    }

    public override string ToString() => Value;
}
