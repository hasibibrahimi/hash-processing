using HashProcessing.Api.Services;
using Xunit;

namespace HashProcessing.Tests;

public sealed class RandomSha1HashGeneratorTests
{
    private readonly RandomSha1HashGenerator _generator = new();

    [Theory]
    [InlineData(1)]
    [InlineData(100)]
    [InlineData(40_000)]
    public void Generate_ReturnsRequestedNumberOfHashes(int count)
    {
        var hashes = _generator.Generate(count);

        Assert.Equal(count, hashes.Count);
    }

    [Fact]
    public void Generate_ReturnsValidLowercaseSha1HexStrings()
    {
        var hashes = _generator.Generate(1_000);

        Assert.All(hashes, hash => Assert.Matches("^[0-9a-f]{40}$", hash));
    }

    [Fact]
    public void Generate_ReturnsUniqueHashes()
    {
        var hashes = _generator.Generate(10_000);

        Assert.Equal(hashes.Count, hashes.Distinct().Count());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Generate_ThrowsForNonPositiveCount(int count)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _generator.Generate(count));
    }
}
