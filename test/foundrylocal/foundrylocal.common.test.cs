namespace foundrylocal;

using MS.AI.FoundryLocal.API;

public class LocalInferenceTest
{
    private LocalInference _localInference;

    public LocalInferenceTest()
    {
        _localInference = new LocalInference("Dev");
    }

    [Fact]
    public async Task RunAsync_Dev()
    {
        string result = await _localInference.RunAsync("Test prompt");
        Assert.Equal("Running Dev with prompt: Test prompt", result);

    }
}
