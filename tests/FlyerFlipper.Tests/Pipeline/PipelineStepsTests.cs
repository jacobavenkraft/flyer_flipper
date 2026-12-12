using System.Text.Json;
using FlyerFlipper.Core.Imaging;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.Core.Settings;
using FlyerFlipper.Core.Source;
using FlyerFlipper.Imaging.Processors;
using FlyerFlipper.Tests.TestSupport;

namespace FlyerFlipper.Tests.Pipeline;

/// <summary>The pipeline as a list of steps (decision 32, Slices 18a and 18b).</summary>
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
    public void TheDefaultPipeline_IsOneStepPerTypeInDefaultOrder_AllOff_WithDistinctIds()
    {
        using var steps = new PipelineSteps(BuiltInProcessorTypes.Create().Reverse());

        Assert.Equal(
            [ProcessorTypeIds.ChannelMap, ProcessorTypeIds.Invert, ProcessorTypeIds.Grayscale, ProcessorTypeIds.Flip,
             ProcessorTypeIds.Rotate, ProcessorTypeIds.Warp, ProcessorTypeIds.Resize],
            steps.Steps.Select(s => s.TypeId));
        Assert.Equal(7, steps.Steps.Select(s => s.Id).Distinct().Count());
        Assert.All(steps.Steps, s => Assert.True(s.IsAvailable && !s.IsEnabled));
    }

    [Fact]
    public void Loading_ReplacesTheSteps_InTheSavedOrder_AndAllowsSeveralOfOneType()
    {
        using var steps = new PipelineSteps(BuiltInProcessorTypes.Create());
        var old = steps.Steps;
        var raised = new List<string>();
        steps.StepsChanged += (_, _) => raised.Add("steps");
        steps.OutputChanged += (_, _) => raised.Add("output");
        steps.Changed += (_, _) => raised.Add("changed");
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();

        steps.Load(
        [
            new(first, ProcessorTypeIds.Warp, true, Json("""{"intensityDegrees":90}""")),
            new(second, ProcessorTypeIds.Warp, false, Json("""{"intensityDegrees":-90}""")),
        ]);

        Assert.Equal([first, second], steps.Steps.Select(s => s.Id));
        Assert.Equal([true, false], steps.Steps.Select(s => s.IsEnabled));
        Assert.Equal(90, SettingsOf<WarpOptions>(steps.Steps[0]).Current.IntensityDegrees);
        Assert.Equal(-90, SettingsOf<WarpOptions>(steps.Steps[1]).Current.IntensityDegrees);
        Assert.Equal(["steps", "output", "changed"], raised);
        Assert.DoesNotContain(old[0], steps.Steps);
    }

    [Theory]
    [InlineData(null, """{"enabled":true}""", true)]   // written by Slice 18a: on/off still in the options
    [InlineData(null, """{"enabled":"yes"}""", false)] // not a boolean: off
    [InlineData(null, "{}", false)]
    [InlineData(false, """{"enabled":true}""", false)] // the step's own on/off wins
    [InlineData(true, "{}", true)]
    public void ASavedStepsOnOff_IsItsOwn_OrElseReadFromItsOptions(bool? enabled, string options, bool expected)
    {
        using var steps = new PipelineSteps(BuiltInProcessorTypes.Create());

        steps.Load([new(Guid.NewGuid(), ProcessorTypeIds.Grayscale, enabled, Json(options))]);

        Assert.Equal(expected, Assert.Single(steps.Steps).IsEnabled);
    }

    [Fact]
    public void TurningAStepOnOrOff_RaisesOutputChangedAndChanged_ButNotStepsChanged()
    {
        using var steps = new PipelineSteps(BuiltInProcessorTypes.Create());
        var raised = new List<string>();
        steps.StepsChanged += (_, _) => raised.Add("steps");
        steps.OutputChanged += (_, _) => raised.Add("output");
        steps.Changed += (_, _) => raised.Add("changed");
        var grayscale = steps.Steps.Single(s => s.TypeId == ProcessorTypeIds.Grayscale);

        grayscale.IsEnabled = true;
        grayscale.IsEnabled = true; // no change
        grayscale.IsEnabled = false;

        Assert.Equal(["output", "changed", "output", "changed"], raised);
    }

    [Fact]
    public void EditingAStepThatIsOff_IsSaved_ButDoesNotChangeTheOutput()
    {
        using var steps = new PipelineSteps(BuiltInProcessorTypes.Create());
        var output = 0;
        var changed = 0;
        steps.OutputChanged += (_, _) => output++;
        steps.Changed += (_, _) => changed++;
        var resize = steps.Steps.Single(s => s.TypeId == ProcessorTypeIds.Resize);

        SettingsOf<ResizeOptions>(resize).Update(new ResizeOptions(300, 200));
        Assert.Equal((0, 1), (output, changed));

        resize.IsEnabled = true;
        SettingsOf<ResizeOptions>(resize).Update(new ResizeOptions(320, 200));
        Assert.Equal((2, 3), (output, changed));
    }

    [Fact]
    public void StepsThatWereReplaced_NoLongerRaiseAnything()
    {
        using var steps = new PipelineSteps(BuiltInProcessorTypes.Create());
        var oldResize = steps.Steps.Single(s => s.TypeId == ProcessorTypeIds.Resize);
        var oldSettings = SettingsOf<ResizeOptions>(oldResize);
        steps.LoadLegacy(null);
        var raised = 0;
        steps.OutputChanged += (_, _) => raised++;
        steps.Changed += (_, _) => raised++;

        oldSettings.Update(new ResizeOptions(300, 200));
        oldResize.IsEnabled = true;

        Assert.Equal(0, raised);
    }

    [Fact]
    public void Capture_WritesEachStepsIdTypeOnOffAndOptions()
    {
        using var steps = new PipelineSteps(BuiltInProcessorTypes.Create());
        var resize = steps.Steps.Single(s => s.TypeId == ProcessorTypeIds.Resize);
        resize.IsEnabled = true;
        SettingsOf<ResizeOptions>(resize).Update(new ResizeOptions(300, 200));

        var captured = steps.Capture();

        Assert.Equal(steps.Steps.Select(s => (s.Id, s.TypeId, (bool?)s.IsEnabled)), captured.Select(c => (c.Id, c.Type, c.Enabled)));
        var saved = captured.Single(c => c.Id == resize.Id);
        Assert.True(saved.Enabled);
        Assert.Equal(300, saved.Options.GetProperty("maxWidth").GetInt32());
        Assert.False(saved.Options.TryGetProperty("enabled", out _)); // on/off is no longer the processor's
    }

    [Fact]
    public void AStepOfAnUnknownType_IsKeptButUnavailable_AndItsOnOffAndOptionsSurvive()
    {
        using var steps = new PipelineSteps(BuiltInProcessorTypes.Create());
        var id = Guid.NewGuid();

        steps.Load([new PipelineStepSettings(id, "someplugin.sepia", true, Json("""{"strength":0.4}"""))]);

        var step = Assert.Single(steps.Steps);
        Assert.False(step.IsAvailable);
        Assert.False(step.Runs);
        Assert.Equal("someplugin.sepia", step.DisplayName);
        var captured = Assert.Single(steps.Capture());
        Assert.Equal((id, "someplugin.sepia", (bool?)true), (captured.Id, captured.Type, captured.Enabled));
        Assert.Equal(0.4, captured.Options.GetProperty("strength").GetDouble());
    }

    [Fact]
    public void ASavedStepWithNoType_IsDropped()
    {
        using var steps = new PipelineSteps(BuiltInProcessorTypes.Create());

        steps.Load([new PipelineStepSettings(Guid.NewGuid(), "", true, default), new PipelineStepSettings(Guid.NewGuid(), ProcessorTypeIds.Flip, null, default)]);

        Assert.Equal([ProcessorTypeIds.Flip], steps.Steps.Select(s => s.TypeId));
        Assert.Equal(new FlipOptions(), SettingsOf<FlipOptions>(steps.Steps[0]).Current); // no options: defaults
        Assert.False(steps.Steps[0].IsEnabled);
    }

    [Fact]
    public void LoadingLegacySettings_KeepsEachTypesOptionsAndOnOff_InDefaultOrder()
    {
        using var steps = new PipelineSteps(BuiltInProcessorTypes.Create());

        steps.LoadLegacy(new Dictionary<string, JsonElement>
        {
            ["flyerflipper.resize"] = Json("""{"enabled":true,"maxWidth":320,"maxHeight":240}"""),
            ["flyerflipper.invert"] = Json("""{"enabled":"not a bool"}"""),
            ["someplugin.sepia"] = Json("""{"enabled":true,"strength":0.4}"""),
        });

        Assert.Equal(8, steps.Steps.Count);
        Assert.Equal(new ResizeOptions(320, 240), SettingsOf<ResizeOptions>(steps.Steps[6]).Current);
        Assert.True(steps.Steps[6].IsEnabled);
        Assert.False(steps.Steps[1].IsEnabled); // invert: not a boolean, so off
        Assert.Equal(["flyerflipper.resize", "someplugin.sepia"], steps.Steps.Where(s => s.IsEnabled).Select(s => s.TypeId));
    }

    // ---- The pipeline built from the steps --------------------------------------------------------

    private static ProcessedImage Image(byte blue, byte green, byte red)
    {
        var buffer = new ImageBuffer(new byte[] { blue, green, red, 255 }, 1, 1, 4, ImagePixelFormat.Bgra8888Premultiplied);
        return ProcessedImage.FromSource(new SourceImage(new ImageReference(TestPaths.File("flyers", "gig.png")), buffer));
    }

    [Fact]
    public void ThePipeline_RunsTheStepsThatAreOnInListOrder_ThenTheFixedStages()
    {
        using var steps = new PipelineSteps(BuiltInProcessorTypes.Create());
        steps.Load(
        [
            new(Guid.NewGuid(), ProcessorTypeIds.Resize, true, default),
            new(Guid.NewGuid(), "someplugin.sepia", true, default),
            new(Guid.NewGuid(), ProcessorTypeIds.Invert, false, default),
            new(Guid.NewGuid(), ProcessorTypeIds.Grayscale, true, default),
        ]);
        var tail = new RecordingProcessor(order: -1, "tail");
        using var pipeline = new ImageProcessingPipeline(steps, [tail]);

        Assert.Equal(
            [typeof(ResizeProcessor), typeof(GrayscaleProcessor), typeof(RecordingProcessor)],
            pipeline.Processors.Select(p => p.GetType()));
    }

    [Fact]
    public void ThePipeline_FollowsTheSteps_AndReportsListAndOnOffChanges()
    {
        using var steps = new PipelineSteps(BuiltInProcessorTypes.Create());
        using var pipeline = new ImageProcessingPipeline(steps, []);
        var changes = 0;
        pipeline.SettingsChanged += (_, _) => changes++;

        steps.Load(
        [
            new(Guid.NewGuid(), ProcessorTypeIds.Invert, true, Json("{}")),
            new(Guid.NewGuid(), ProcessorTypeIds.Invert, true, Json("{}")),
        ]);
        Assert.Equal(1, changes);
        var twice = pipeline.Process(Image(10, 20, 30)).Buffer.Pixels.ToArray();
        Assert.Equal(new byte[] { 10, 20, 30, 255 }, twice); // inverting twice gives the original back

        steps.Steps[1].IsEnabled = false;
        Assert.Equal(2, changes);
        Assert.Equal(new byte[] { 245, 235, 225, 255 }, pipeline.Process(Image(10, 20, 30)).Buffer.Pixels.ToArray());
    }

    [Fact]
    public void ThePipeline_IgnoresEditsToAStepThatIsOff()
    {
        using var steps = new PipelineSteps(BuiltInProcessorTypes.Create());
        using var pipeline = new ImageProcessingPipeline(steps, []);
        var changes = 0;
        pipeline.SettingsChanged += (_, _) => changes++;

        SettingsOf<WarpOptions>(steps.Steps.Single(s => s.TypeId == ProcessorTypeIds.Warp)).Update(new WarpOptions(intensityDegrees: 45));

        Assert.Equal(0, changes);
        Assert.Empty(pipeline.Processors);
    }
}
