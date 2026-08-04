namespace HashProcessing.Api.Services;

public interface IHashGenerator
{
    IReadOnlyList<string> Generate(int count);
}
