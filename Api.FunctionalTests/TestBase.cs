namespace Api.FunctionalTests;

public class TestBase
{
    [SetUp]
    public async Task Setup()
    {
        await Testing.ResetStateAsync();
    }
}
