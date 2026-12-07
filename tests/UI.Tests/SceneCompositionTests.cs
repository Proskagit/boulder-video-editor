using System.Reflection;
using AiVideoEditor.App.Composition;
using AiVideoEditor.Core.Music;
using AiVideoEditor.UI.Services;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AiVideoEditor.UI.Tests;

/// <summary>D086 amendment 1: the moments' coordinator gets the scene model from the app's composition.</summary>
public sealed class SceneCompositionTests
{
    [Fact]
    public void The_coordinator_is_given_the_scene_model()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddOptions();
        services.AddAiVideoEditor();
        using var provider = services.BuildServiceProvider();
        var coordinator = provider.GetRequiredService<HighlightsCoordinator>();
        var field = typeof(HighlightsCoordinator).GetField("_scenes", BindingFlags.NonPublic | BindingFlags.Instance)!;
        Assert.Same(provider.GetRequiredService<ISceneVision>(), field.GetValue(coordinator));
    }
}
