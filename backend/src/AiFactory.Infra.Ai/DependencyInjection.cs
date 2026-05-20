using AiFactory.Core.Ai;
using AiFactory.Core.Storage;
using AiFactory.Infra.Ai.Ollama;
using AiFactory.Infra.Ai.Options;
using AiFactory.Infra.Ai.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AiFactory.Infra.Ai;

public static class DependencyInjection
{
    public static IServiceCollection AddAiInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<OllamaOptions>(configuration.GetSection(OllamaOptions.SectionName));
        services.Configure<CodeOutputOptions>(configuration.GetSection(CodeOutputOptions.SectionName));

        services.AddHttpClient<IAiTextGenerator, OllamaTextGenerator>((sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<OllamaOptions>>().Value;
            client.BaseAddress = new Uri(options.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        });

        services.AddSingleton<ICodeArtifactStore, FileSystemCodeArtifactStore>();
        return services;
    }
}
