using System.Security.Cryptography;

namespace HashProcessing.Api.Services;

public sealed class RandomSha1HashGenerator : IHashGenerator
{
    public IReadOnlyList<string> Generate(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);

        var hashes = new string[count];

        Span<byte> seed = stackalloc byte[16];
        for (var i = 0; i < count; i++)
        {
            RandomNumberGenerator.Fill(seed);
            hashes[i] = Convert.ToHexStringLower(SHA1.HashData(seed));
        }

        return hashes;
    }
}
