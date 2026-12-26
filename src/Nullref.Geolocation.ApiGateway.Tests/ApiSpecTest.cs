using NSwag;
using Nullref.Common.SwaggerGeneration;

namespace Nullref.Geolocation.ApiGateway.Tests;

public class ApiSpecTest : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly ITestOutputHelper _outputHelper;
    private const string ProjectFolder = "Nullref.Geolocation.ApiGateway";
    private const string ClientProjectFolder = "Nullref.Geolocation.ApiGateway.ApiClient";

    public ApiSpecTest(CustomWebApplicationFactory factory, ITestOutputHelper outputHelper)
    {
        _outputHelper = outputHelper;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task OutputApi()
    {
        var generator = new JsonGenerator();
        var solutionDirectory = GetSolutionDirectory();
        var outputPath = Path.Combine(solutionDirectory, ProjectFolder, "generated", "swagger.json");
        var config = new JsonGeneratorConfiguration
        {
            Client = _client,
            SwaggerFile = outputPath,
            SwaggerUrl = "api/swagger/v1/swagger.json",
        };
        var result = await generator.Generate(config);

        if (result.WasOverwrite)
        {
#if !DEBUG
            Assert.Fail("Swagger document is not up to date");
#endif
        }

        await GenerateCSharpClientApi(outputPath);
    }

    private async Task GenerateCSharpClientApi(string outputPath)
    {
        var document = await OpenApiDocument.FromFileAsync(outputPath);
        var generator = new ClientGenerator();
        var solutionDirectory = GetSolutionDirectory();
        var projectPath = Path.Combine(solutionDirectory, ClientProjectFolder);
        var config = new ClientConfig
        {
            DefaultNamespace = ClientProjectFolder,
            GeneratedFile = Path.Combine(projectPath, "model.g.cs"),
            SwaggerFile = outputPath,
        };
        await generator.Generate(config);
        Assert.True(File.Exists(config.GeneratedFile));
    }

    private static string GetSolutionDirectory()
    {
        var directoryInfo = Directory.GetParent(Environment.CurrentDirectory);
        while (!string.Equals(directoryInfo!.Name, "src", StringComparison.Ordinal))
        {
            Assert.NotNull(directoryInfo.Parent);
            directoryInfo = directoryInfo.Parent;
        }
        return directoryInfo.FullName;
    }
}
