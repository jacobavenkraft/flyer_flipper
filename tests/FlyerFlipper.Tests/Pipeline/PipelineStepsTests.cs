using System.Text.Json;
using FlyerFlipper.Core.Imaging;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.Core.Settings;
using FlyerFlipper.Core.Source;
using FlyerFlipper.Imaging.Processors;
using FlyerFlipper.Tests.TestSupport;

namespace FlyerFlipper.Tests.Pipeline;

/// <summary>The pipeline as a list of steps (decision 32, Slice 18a).</summary>
public class PipelineStepsTests
{
    private static JsonElement Json(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private static ProcessorSettings<T> SettingsOf<T>(PipelineStep step)
        where T : class
        => (ProcessorSettings<T>)step.Instance!.Settings;

    [Fact]
    public void TheBuiltInTypes_KeepTheirIdsNamesAndDefaultOrder()
    {
        var types = BuiltInProcessorTypes.Create();

        Assert.Equal(
            [
                ("flyerflipper.channelmap", "Channels"), ("flyerflipper.invert", "Invert"), ("flyerflipper.grayscale", "Grayscale"),
                ("flyerflipper.flip", "Flip"), ("flyerflipper.rotate", "Rotate"), ("flyerflipper.warp", "Warp"),
                ("flyerflipper.resize", "Resize"),
            ],
            types.OrderBy(t => t.DefaultOrder).Select(t => (t.TypeId, t.DisplayName)));

        // Each makes its own processor and settings, and the processor reads that type's settings id.
        Assert.All(types, t =>
        {
            using var a = t.CreateInstance();
            using var b = t.CreateInstance();
            Assert.Equal(t.TypeId, a.Processor.SettingsId);
            Assert.NotSame(a.Processor, b.Processor);
            Assert.NotSame(a.Settings, b.Settings);
        });
    }

    [Fact]
    public void AType_WhoseProcessorReportsAnotherId_IsRejected()
    {
        var type = new ProcessorType<GrayscaleOptions>("someone.else", "Else", 0, static () => new GrayscaleOptions(), static s => new GrayscaleProcessor(s));

        Assert.Throws<InvalidOperationException>(() => type.CreateInstance());
    }

    [Fact]
    public void ATypeRegisteredTwice_IsRejected()
    {
        var types = BuiltInProcessorTypes.Create();

        Assert.Throws<ArgumentException>(() => new PipelineSteps([.. types, types[0]]));
    }

    [Fact]
    public void TheDefaultPipeline_IsOneStepPerTypeInDefaultOrder_WithDistinctIds()
    {
        using var steps = new PipelineSteps(BuiltInProcessorTypes.Create().Reverse());

        Assert.Equal(
            [ProcessorTypeIds.ChannelMap, ProcessorTypeIds.Invert, ProcessorTypeIds.Grayscale, ProcessorTypeIds.Flip,
             ProcessorTypeIds.Rotate, ProcessorTypeIds.Warp, ProcessorTypeIds.Resize],
            steps.Steps.Select(s => s.TypeId));
        Assert.Equal(7, steps.Steps.Select(s => s.Id).Distinct().Count());
        Assert.All(steps.Steps, s => Assert.True(s.IsAvailable));
    }

    [Fact]
    public void Loading_ReplacesTheSteps_InTheSavedOrder_AndAllowsSeveralOfOneType()
    {
        using var steps = new PipelineSteps(BuiltInProcessorTypes.Create());
        var old = steps.Steps;
        var raised = new List<string>();
        steps.StepsChanged += (_, _) => raised.Add("steps");
        steps.Changed += (_, _) => raised.Add("changed");
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();

        steps.Load(
        [
            new(first, ProcessorTypeIds.Warp, Json("""{"enabled":true,"intensityDegrees":90}""")),
            new(second, ProcessorTypeIds.Warp, Json("""{"enabled":true,"intensityDegrees":-90}""")),
        ]);

        Assert.Equal([first, second], steps.Steps.Select(s => s.Id));
        Assert.Equal(90, SettingsOf<WarpOptions>(steps.Steps[0]).Current.IntensityDegrees);
        Assert.Equal(-90, SettingsOf<WarpOptions>(steps.Steps[1]).Current.IntensityDegrees);
        Assert.Equal(["steps", "changed"], raised);
        Assert.DoesNotContain(old[0], steps.Steps);
    }

    [Fact]
    public void AStepsSettingsChange_RaisesChanged_ButNotStepsChanged()
    {
        using var steps = new PipelineSteps(BuiltInProcessorTypes.Create());
        var stepsChanged = 0;
        var changed = 0;
        steps.StepsChanged += (_, _) => stepsChanged++;
        steps.Changed += (_, _) => changed++;

        SettingsOf<GrayscaleOptions>(steps.Steps.Single(s => s.TypeId == ProcessorTypeIds.Grayscale)).Update(new GrayscaleOptions(true));

        Assert.Equal((0, 1), (stepsChanged, changed));
    }

    [Fact]
    public void StepsThatWereReplaced_NoLongerRaiseChanged()
    {
        using var steps = new PipelineSteps(BuiltInProcessorTypes.Create());
        var oldGrayscale = SettingsOf<GrayscaleOptions>(steps.Steps.Single(s => s.TypeId == ProcessorTypeIds.Grayscale));
        steps.LoadLegacy(null);
        var changed = 0;
        steps.Changed += (_, _) => changed++;

        oldGrayscale.Update(new GrayscaleOptions(true));

        Assert.Equal(0, changed);
    }

    [Fact]
    public void Capture_WritesEachStepsIdTypeAndOptions()
    {
        using var steps = new PipelineSteps(BuiltInProcessorTypes.Create());
        var resize = steps.Steps.Single(s => s.TypeId == ProcessorTypeIds.Resize);
        SettingsOf<ResizeOptions>(resize).Update(new ResizeOptions(true, 300, 200));

        var captured = steps.Capture();

        Assert.Equal(steps.Steps.Select(s => (s.Id, s.TypeId)), captured.Select(c => (c.Id, c.Type)));
        var options = captured.Single(c => c.Id == resize.Id).Options;
        Assert.Equal(300, options.GetProperty("maxWidth").GetInt32());
        Assert.True(options.GetProperty("enabled").GetBoolean());
    }

    [Fact]
    public void AStepOfAnUnknownType_IsKeptButUnavailable_AndItsOptionsSurvive()
    {
        using var steps = new PipelineSteps(BuiltInProcessorTypes.Create());
        var id = Guid.NewGuid();

        steps.Load([new PipelineStepSettings(id, "someplugin.sepia", Json("""{"strength":0.4}"""))]);

        var step = Assert.Single(steps.Steps);
        Assert.False(step.IsAvailable);
        Assert.Equal("someplugin.sepia", step.DisplayName);
        var captured = Assert.Single(steps.Capture());
        Assert.Equal((id, "someplugin.sepia"), (captured.Id, captured.Type));
        Assert.Equal(0.4, captured.Options.GetProperty("strength").GetDouble());
    }

    [Fact]
    public void ASavedStepWithNoType_IsDropped()
    {
        using var steps = new PipelineSteps(BuiltInProcessorTypes.Create());

        steps.Load([new PipelineStepSettings(Guid.NewGuid(), "", default), new PipelineStepSettings(Guid.NewGuid(), ProcessorTypeIds.Flip, default)]);

        Assert.Equal([ProcessorTypeIds.Flip], steps.Steps.Select(s => s.TypeId));
        Assert.Equal(new FlipOptions(), SettingsOf<FlipOptions>(steps.Steps[0]).Current); // no options: defaults
    }

    [Fact]
    public void LoadingLegacySettings_KeepsEachTypesOptions_InDefaultOrder()
    {
        using var steps = new PipelineSteps(BuiltInProcessorTypes.Create());

        steps.LoadLegacy(new Dictionary<string, JsonElement>
        {
            ["flyerflipper.resize"] = Json("""{"enabled":true,"maxWidth":320,"maxHeight":240}"""),
            ["flyerflipper.invert"] = Json("""{"enabled":"not a bool"}"""),
        });

        Assert.Equal(7, steps.Steps.Count);
        Assert.Equal(new ResizeOptions(true, 320, 240), SettingsOf<ResizeOptions>(steps.Steps[^1]).Current);
        Assert.Equal(new InvertOptions(), SettingsOf<InvertOptions>(steps.Steps[1]).Current); // invalid: defaults
    }

    // ---- The pipeline built from the steps --------------------------------------------------------

    private static ProcessedImage Image(byte blue, byte green, byte red)
    {
        var buffer = new ImageBuffer(new byte[] { blue, green, red, 255 }, 1, 1, 4, ImagePixelFormat.Bgra8888Premultiplied);
        return ProcessedImage.FromSource(new SourceImage(new ImageReference(TestPaths.File("flyers", "gig.png")), buffer));
    }

    [Fact]
    public void ThePipeline_RunsTheAvailableStepsInListOrder_ThenTheFixedStages()
    {
        using var steps = new PipelineSteps(BuiltInProcessorTypes.Create());
        steps.Load(
        [
            new(Guid.NewGuid(), ProcessorTypeIds.Resize, default),
            new(Guid.NewGuid(), "someplugin.sepia", default),
            new(Guid.NewGuid(), ProcessorTypeIds.Grayscale, default),
        ]);
        var tail = new RecordingProcessor(order: -1, "tail");
        using var pipeline = new ImageProcessingPipeline(steps, [tail]);

        Assert.Equal(
            [typeof(ResizeProcessor), typeof(GrayscaleProcessor), typeof(RecordingProcessor)],
            pipeline.Processors.Select(p => p.GetType()));
    }

    [Fact]
    public void ThePipeline_FollowsTheSteps_AndReportsListAndSettingsChanges()
    {
        using var steps = new PipelineSteps(BuiltInProcessorTypes.Create());
        using var pipeline = new ImageProcessingPipeline(steps, []);
        var changes = 0;
        pipeline.SettingsChanged += (_, _) => changes++;

        steps.Load(
        [
            new(Guid.NewGuid(), ProcessorTypeIds.Invert, Json("""{"enabled":true}""")),
            new(Guid.NewGuid(), ProcessorTypeIds.Invert, Json("""{"enabled":true}""")),
        ]);
        Assert.Equal(1, changes);
        var twice = pipeline.Process(Image(10, 20, 30)).Buffer.Pixels.ToArray();
        Assert.Equal(new byte[] { 10, 20, 30, 255 }, twice); // inverting twice gives the original back

        SettingsOf<InvertOptions>(steps.Steps[1]).Update(new InvertOptions(false));
        Assert.Equal(2, changes);
        Assert.Equal(new byte[] { 245, 235, 225, 255 }, pipeline.Process(Image(10, 20, 30)).Buffer.Pixels.ToArray());
    }
}
