using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Interfaces;
using AiVideoEditor.Project;
using AiVideoEditor.Timeline;
using AiVideoEditor.UI.Controls;
using AiVideoEditor.UI.Services;
using AiVideoEditor.UI.ViewModels.Panels;
using AiVideoEditor.UI.Views.Panels;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AiVideoEditor.UI.Tests;

/// <summary>
/// Phase 10 Step 10.5: the Inspector's fade fields are bound in the real view (its XAML, reflection bindings): the two
/// NumericUpDowns show the view model's frames and write edits back; the inactive notes follow PO-8.
/// </summary>
[Collection(AvaloniaControlsCollection.Name)]
public sealed class FadeViewBindingTests
{
    private static readonly FrameRate Rate = FrameRate.Fps25;
    private static MediaTime F(long n) => MediaTime.FromFrame(n, Rate);

    [Fact]
    public void The_inspector_view_binds_the_fade_fields_and_the_inactive_notes()
    {
        var undo = new UndoRedoService();
        var projects = new ProjectService(undo, NullLogger<ProjectService>.Instance);
        var edit = new TimelineEditService(projects, undo, NullLogger<TimelineEditService>.Instance);
        var inspector = new InspectorViewModel(edit, new StatusService());

        // An image (a text's fades are its «Анимация» durations since Phase 27, D043 Q2).
        var clip = new ImageClip { MediaAssetId = Guid.NewGuid(), TimelineStart = F(0), Duration = F(50), SourceOut = F(50), FadeIn = F(12), FadeOut = F(7) };
        projects.Current.Timeline.VideoTracks[0].Clips.Add(clip);
        inspector.ShowClip(new TimelineClipSelection(clip, "Title", null, Rate, DissolveAtStart: false, DissolveAtEnd: true));

        var view = new InspectorView { DataContext = inspector };
        var fields = view.GetLogicalDescendants().OfType<NumericUpDown>()
            .Where(n => n.Maximum == 50m && n.FormatString == "0").ToList();
        Assert.Equal(2, fields.Count);                                           // Fade In, Fade Out
        Assert.Equal(new decimal?[] { 12m, 7m }, fields.Select(f => f.Value));

        var notes = view.GetLogicalDescendants().OfType<TextBlock>().Where(t => t.Text == "Not applied: a dissolve is on this edge.").ToList();
        // The text «Анимация» block's two notes, then the fades section's: each pair bound alike.
        Assert.Equal(new[] { false, true, false, true }, notes.Select(t => t.IsVisible));   // fade out: a dissolve on the end

        fields[0].Value = 20m;                                                   // typing in the view edits the clip
        Assert.Equal(F(20), clip.FadeIn);
    }

    [Fact]
    public void The_inspector_view_binds_the_dissolve_section()
    {
        var undo = new UndoRedoService();
        var projects = new ProjectService(undo, NullLogger<ProjectService>.Instance);
        var edit = new TimelineEditService(projects, undo, NullLogger<TimelineEditService>.Instance);
        var inspector = new InspectorViewModel(edit, new StatusService());
        projects.Current.Settings.FrameRate = Rate;
        var track = projects.Current.Timeline.VideoTracks[0];
        var a = new TextClip { Text = "A", TimelineStart = F(0), Duration = F(50) };
        var b = new TextClip { Text = "B", TimelineStart = F(50), Duration = F(50) };
        track.Clips.AddRange(new Clip[] { a, b });
        var dissolve = new Transition { TransitionTypeId = TransitionRules.CrossDissolve, Duration = F(10), LeftClipId = a.Id, RightClipId = b.Id };
        track.Transitions.Add(dissolve);
        inspector.ShowTransition(new TimelineTransitionSelection(dissolve, track, "A", "B", Rate, MaxFrames: 100));

        var view = new InspectorView { DataContext = inspector };
        // Phase 28 (D044 §5): a video transition's duration in seconds of whole frames — 10 frames at 25 fps = 0.4 s.
        var field = view.GetLogicalDescendants().OfType<NumericUpDown>().Single(n => n.Name == "TransitionSecondsField");
        Assert.Equal((0.4m, 0.12m, 4m), (field.Value, field.Minimum, field.Maximum));                  // 3 frames … 100 fit
        Assert.Contains(view.GetLogicalDescendants().OfType<TextBlock>(), t => t.Text == $"{0.4m.ToString(System.Globalization.CultureInfo.CurrentCulture)} s · 10 frames");
        Assert.Contains(view.GetLogicalDescendants().OfType<TextBlock>(), t => t.Text == "Longest that fits here: 4 s · 100 frames");
        var remove = view.GetLogicalDescendants().OfType<Button>()
            .Single(x => x.Content is TextBlock { Text: "Remove transition" });                          // a label that wraps (D1)
        Assert.Same(inspector.RemoveDissolveCommand, remove.Command);

        field.Value = 0.8m;                                                      // typing in the view edits the dissolve
        Assert.Equal(F(20), dissolve.Duration);
    }

    /// <summary>Step 10.9 run (13a): typing "99" in the Duration field (longest 51) applied the 9 typed first and then
    /// refused 99, so the dissolve became 9 frames. The fields now parse the text only when the input is committed.</summary>
    [Fact]
    public void Text_typed_in_a_field_is_applied_only_when_committed()
    {
        var undo = new UndoRedoService();
        var projects = new ProjectService(undo, NullLogger<ProjectService>.Instance);
        var edit = new TimelineEditService(projects, undo, NullLogger<TimelineEditService>.Instance);
        var inspector = new InspectorViewModel(edit, new StatusService());
        var track = projects.Current.Timeline.VideoTracks[0];
        var a = new TextClip { Text = "A", TimelineStart = F(0), Duration = F(50) };
        var b = new TextClip { Text = "B", TimelineStart = F(50), Duration = F(50) };
        track.Clips.AddRange(new Clip[] { a, b });
        var dissolve = new Transition { TransitionTypeId = TransitionRules.CrossDissolve, Duration = F(10), LeftClipId = a.Id, RightClipId = b.Id };
        track.Transitions.Add(dissolve);
        inspector.ShowTransition(new TimelineTransitionSelection(dissolve, track, "A", "B", Rate, MaxFrames: 51));

        var view = new InspectorView { DataContext = inspector };
        var field = view.GetLogicalDescendants().OfType<CommitNumericUpDown>().Single(n => n.Minimum == 2m && n.Maximum != 20m);   // not the outline's thickness (2–20 %)
        // A control outside a window is never "initialized", and NumericUpDown parses typed text only once it is; in the
        // app every field is. Without this the test would pass with the old control too.
        typeof(Avalonia.StyledElement).GetProperty(nameof(Avalonia.StyledElement.IsInitialized))!.SetValue(field, true);

        field.TypingOverride = true;                                             // the field has the focus
        field.Text = "9";
        field.Text = "99";
        Assert.Equal(F(10), dissolve.Duration);                                  // nothing applied while typing
        Assert.False(undo.CanUndo);

        Commit(field);                                                           // Tab: 99 is above the longest (51)
        Assert.Equal(F(10), dissolve.Duration);
        Assert.Equal(10m, field.Value);

        field.TypingOverride = true;
        field.Text = "3";
        field.Text = "30";
        Commit(field);                                                           // Tab: 30 applied, one edit
        Assert.Equal(F(30), dissolve.Duration);
        undo.Undo();
        Assert.Equal(F(10), dissolve.Duration);
    }

    private static void Commit(CommitNumericUpDown field)
    {
        field.TypingOverride = false;
        field.RaiseEvent(new RoutedEventArgs(InputElement.LostFocusEvent));
    }

    /// <summary>17 (4x on "bars", the real control): a speed the edit service refuses must not stay in the field. The
    /// control ignores the change raised while it is still sending its value; the field shows the clip speed again once
    /// the Inspector announces the fields (right after the rejection, and when the field loses the focus).</summary>
    [Fact]
    public void A_refused_speed_does_not_stay_in_the_real_field()
    {
        var undo = new UndoRedoService();
        var projects = new ProjectService(undo, NullLogger<ProjectService>.Instance);
        var edit = new TimelineEditService(projects, undo, NullLogger<TimelineEditService>.Instance);
        var status = new StatusService();
        var inspector = new InspectorViewModel(edit, status);
        var asset = new MediaAsset
        {
            FilePath = Path.Combine(Path.GetTempPath(), "aive-speed-field", Guid.NewGuid().ToString("N"), "v.mp4"), Kind = MediaKind.Video,
            AnalysisStatus = MediaAnalysisStatus.Completed,
            Metadata = new MediaMetadata { Duration = MediaTime.FromSeconds(20), FrameRate = Rate, Width = 1920, Height = 1080 }
        };
        projects.AddMediaAssets(new[] { asset });
        Assert.True(edit.AddClip(asset.Id).Success);
        Assert.True(edit.Split(F(25)).Success);
        var track = projects.Current.Timeline.VideoTracks[0];
        var (a, b) = (track.Clips[0], track.Clips[1]);
        Assert.True(edit.AddTransition(a.Id, b.Id, F(24)).Success);
        inspector.ShowClip(new TimelineClipSelection(b, "B", asset, Rate, DissolveAtStart: true));

        var view = new InspectorView { DataContext = inspector };
        var speed = view.GetLogicalDescendants().OfType<NumericUpDown>().Single(n => (n.Minimum, n.Maximum) == (0.25m, 32m));

        // D089: a preset's button, built as the list builds it — a binding its template cannot resolve ends the interface (D087 amendment 1).
        var presets = view.GetLogicalDescendants().OfType<ItemsControl>().Single(c => c.Name == "SpeedPresetButtons");
        Assert.Equal(7, presets.ItemCount);
        var button = (Button)presets.ItemTemplate!.Build(16m)!;
        button.DataContext = 16m;
        Assert.Equal(("16×", (object)16m), (button.Content, button.CommandParameter));
        inspector.SetSpeedCommand.Execute(button.CommandParameter);   // its command is found only in a window
        Assert.Equal(ClipSpeed.FromSteps(320), ((MediaBackedClip)b).Speed);
        undo.Undo();
        inspector.ShowModelValues();
        Assert.Equal(1m, inspector.SpeedValue ?? 0);

        track.IsLocked = true;                                                   // D069 amendment 2: refused as the track is locked
        speed.Value = 4m;
        Assert.Contains("locked", status.Message);
        Assert.Equal(ClipSpeed.Normal, ((MediaBackedClip)b).Speed);

        inspector.ShowModelValues();                                             // what losing the focus does
        Assert.Equal(1m, speed.Value);
    }
}
