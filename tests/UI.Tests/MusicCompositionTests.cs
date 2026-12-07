using AiVideoEditor.App.Composition;
using AiVideoEditor.Core.Music;
using AiVideoEditor.UI.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AiVideoEditor.UI.Tests;

/// <summary>D086: the app's composition gives the music suggestions their catalogue (Jamendo with the configured key, Openverse as
/// the fallback or alone), the preview player and the workflow. Resolving sends nothing.</summary>
public sealed class MusicCompositionTests
{
    private static ServiceProvider Provider(string? key)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddOptions();
        if (key is not null)
            services.AddSingleton<IConfiguration>(new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["Music:JamendoClientId"] = key }).Build());
        services.AddAiVideoEditor();
        return services.BuildServiceProvider();
    }

    [Fact]
    public void Without_a_key_the_catalogue_is_openverse_alone()
    {
        using var provider = Provider(null);
        Assert.Equal("Openverse", provider.GetRequiredService<IMusicCatalog>().Name);
        Assert.NotNull(provider.GetRequiredService<MusicSuggestionsWorkflow>());
        Assert.NotNull(provider.GetRequiredService<IMusicPreviewPlayer>());
    }

    [Fact]
    public void With_a_key_jamendo_comes_first()
    {
        using var provider = Provider("abc");
        Assert.Equal("Jamendo / Openverse", provider.GetRequiredService<IMusicCatalog>().Name);
    }
}
