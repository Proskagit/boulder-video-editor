using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Composition;

namespace AiVideoEditor.Core.Entities;

/// <summary>
/// Picture properties of a clip that has a picture (video, image, text). Values are absolute
/// and stored exactly as given — nothing is derived or rounded. Text clips have no crop
/// (always <see cref="CropRect.None"/>).
/// </summary>
public readonly record struct VisualProperties(
    double PositionX, double PositionY, double Scale, double RotationDegrees, double Opacity, CropRect Crop)
{
    /// <summary>Centred, fitted, unrotated, opaque, uncropped — the values of a new clip.</summary>
    public static readonly VisualProperties Default = new(0, 0, 1, 0, 1, CropRect.None);

    /// <summary>The clip's current values, or null when the clip has no picture (audio).</summary>
    public static VisualProperties? Of(Clip clip) => clip switch
    {
        VideoClip v => new VisualProperties(v.PositionX, v.PositionY, v.Scale, v.RotationDegrees, v.Opacity, v.Crop),
        ImageClip i => new VisualProperties(i.PositionX, i.PositionY, i.Scale, i.RotationDegrees, i.Opacity, i.Crop),
        TextClip t => new VisualProperties(t.PositionX, t.PositionY, t.Scale, t.RotationDegrees, t.Opacity, CropRect.None),
        _ => null
    };

    /// <summary>D063: the clip's values at source time <paramref name="sourceTime"/> — its position and scale from its
    /// keyframes (a video clip with keyframes), its static values otherwise; null when the clip has no picture. Without
    /// Follow this is what the composition draws on the frame of that source time.</summary>
    public static VisualProperties? At(Clip clip, MediaTime sourceTime) =>
        Of(clip) is { } visual ? TransformKeyframes.Apply(visual, (clip as VideoClip)?.Keyframes, sourceTime) : null;
}

/// <summary>D063: a video clip's transform keyframes as a property group — <see cref="Keys"/> null: no keyframes (the static
/// Position X / Y and Scale). The group itself is null for clip kinds without keyframes.</summary>
public readonly record struct KeyframeValues(TransformKeyframes? Keys)
{
    /// <summary>The clip's keyframes, or null when the clip has none of its kind (not a video clip).</summary>
    public static KeyframeValues? Of(Clip clip) => clip is VideoClip v ? new KeyframeValues(v.Keyframes) : null;
}

/// <summary>Sound properties of a clip that can carry audio (video, audio). Mute is its own
/// state: muting never changes <see cref="Volume"/>.</summary>
public readonly record struct AudioProperties(double Volume, bool IsMuted)
{
    /// <summary>D064 §1: the volume points (source time), relative to <see cref="Volume"/>; null — none.</summary>
    public Audio.VolumeEnvelope? Volumes { get; init; }

    /// <summary>D064 §1: a video clip's sound-only fades (always zero for an audio clip, whose sound fades are its D025 fades).</summary>
    public MediaTime SoundFadeIn { get; init; }
    public MediaTime SoundFadeOut { get; init; }

    /// <summary>D064 §5: the clean-up; null — none.</summary>
    public Audio.AudioCleanup? Cleanup { get; init; }

    /// <summary>D089: the sound plays above 4× too.</summary>
    public bool FastSound { get; init; }

    /// <summary>D089: whether <paramref name="clip"/>'s sound is off because of its speed alone (above 4×, not asked for). Slower again,
    /// it sounds as before: nothing of the clip is changed.</summary>
    public static bool IsSilencedBySpeed(Clip clip) => clip is MediaBackedClip { Speed.IsFast: true } and not (VideoClip { FastSound: true } or AudioClip { FastSound: true });

    /// <summary>The clip's current values, or null when the clip has no audio (image, text).</summary>
    public static AudioProperties? Of(Clip clip) => clip switch
    {
        VideoClip v => new AudioProperties(v.Volume, v.IsMuted)
        {
            Volumes = v.Volumes, SoundFadeIn = v.SoundFadeIn, SoundFadeOut = v.SoundFadeOut, Cleanup = v.Cleanup, FastSound = v.FastSound
        },
        AudioClip a => new AudioProperties(a.Volume, a.IsMuted) { Volumes = a.Volumes, Cleanup = a.Cleanup, FastSound = a.FastSound },
        _ => null
    };
}

/// <summary>The fades of a clip (D025) — every clip kind has them. Values are the stored durations; the frames they
/// cover and the clamp to the clip are derived when rendering (<see cref="Playback.FadeRule"/>).</summary>
public readonly record struct FadeProperties(MediaTime FadeIn, MediaTime FadeOut)
{
    public static FadeProperties Of(Clip clip) => new(clip.FadeIn, clip.FadeOut);
}

/// <summary>Content and style of a text clip. <see cref="Text"/> may span several lines. The D043 members (bold, the
/// outline, the background, the motions) default to none, so a text built from the first five values alone — and every
/// text of an older project — is drawn as before.</summary>
public readonly record struct TextProperties(string Text, string FontFamily, double FontSize, string ColorHex, TextAlignment Alignment)
{
    public bool Bold { get; init; }
    public TextOutline Outline { get; init; } = TextOutline.Default;
    public TextBackground Background { get; init; } = TextBackground.Default;
    public TextMotion MotionIn { get; init; } = TextMotion.None;
    public TextMotion MotionOut { get; init; } = TextMotion.None;

    /// <summary>D075 amendment 1: italic, «Тень», «Интервал», «Ширина».</summary>
    public bool Italic { get; init; }
    public TextShadow Shadow { get; init; } = TextShadow.Default;
    public double LineSpacing { get; init; } = 1.0;
    public double? BoxWidth { get; init; }

    /// <summary>True when the text is drawn exactly as before D043: no outline, no background, not bold (the motions
    /// only move it) — and none of D075's style.</summary>
    public bool IsPlain => !Bold && !Outline.IsEnabled && !Background.IsEnabled && !Italic && !Shadow.IsEnabled && LineSpacing == 1.0 && BoxWidth is null;

    /// <summary>The clip's current values, or null for clips that aren't text.</summary>
    public static TextProperties? Of(Clip clip) => clip is TextClip t
        ? new TextProperties(t.Text, t.FontFamily, t.FontSize, t.ColorHex, t.Alignment)
        {
            Bold = t.Bold, Outline = t.Outline, Background = t.Background, MotionIn = t.MotionIn, MotionOut = t.MotionOut,
            Italic = t.Italic, Shadow = t.Shadow, LineSpacing = t.LineSpacing, BoxWidth = t.BoxWidth
        }
        : null;
}

/// <summary>Allowed ranges for clip properties (all inclusive unless noted). Shared by the
/// edit service's validation and the Inspector's input limits.</summary>
public static class ClipPropertyLimits
{
    /// <summary>Position offsets in canvas pixels.</summary>
    public const double MaxPositionMagnitude = 100_000;

    public const double MinScale = 0.01;
    public const double MaxScale = 10;

    public const double MinRotationDegrees = -360;
    public const double MaxRotationDegrees = 360;

    public const double MinOpacity = 0;
    public const double MaxOpacity = 1;

    /// <summary>Each crop inset is in [0, 1); opposite insets together stay below 1 so
    /// part of the picture remains.</summary>
    public const double MaxCropSum = 1;

    /// <summary>Linear gain: 0 = silent, 1 = unchanged, 2 = +6 dB (200 %).</summary>
    public const double MinVolume = 0;
    public const double MaxVolume = 2;

    /// <summary>Font size in canvas pixels.</summary>
    public const double MinFontSize = 1;
    public const double MaxFontSize = 1000;

    public const int MaxFontFamilyLength = 256;
    public const int MaxTextLength = 10_000;

    /// <summary>D043 §2: the outline's visible width, × the font size.</summary>
    public const double MinOutlineThickness = 0.02;
    public const double MaxOutlineThickness = 0.20;

    /// <summary>D043 §2: the background's opacity.</summary>
    public const double MinBackgroundOpacity = 0;
    public const double MaxBackgroundOpacity = 1;

    /// <summary>D088 §2: the background's corner radius, × the font size.</summary>
    public const double MaxBackgroundCorner = 1;

    /// <summary>D075 amendment 1: «Интервал», × the font's own line height.</summary>
    public const double MinLineSpacing = 0.5;
    public const double MaxLineSpacing = 3.0;

    /// <summary>D075 amendment 1: «Ширина», canvas pixels.</summary>
    public const double MinBoxWidth = 10;
    public const double MaxBoxWidth = 20_000;

    /// <summary>D075 amendment 1: «Тень» — its softness and its offset (each × the font size).</summary>
    public const double MaxShadowBlur = 0.5;
    public const double MaxShadowOffset = 0.5;
}

/// <summary>D043 §1: the durations the «Анимация» block sets (seconds). They limit the block's input, not a file: a
/// stored fade outside them (D025 allows any length up to the clip) is kept and shown as it is.</summary>
public static class TextAnimationLimits
{
    public const double MinSeconds = 0.1;
    public const double MaxSeconds = 3;

    /// <summary>The duration given when a row goes from «Нет» to a kind (In / Out), seconds — the defaults of a new
    /// text (D043 §4).</summary>
    public const double DefaultInSeconds = 0.4;
    public const double DefaultOutSeconds = 0.3;
}
