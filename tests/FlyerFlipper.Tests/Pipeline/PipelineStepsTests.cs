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
    public void TheBuiltInTypes_KeepTheirIdsNamesAndMenuOrder()
    {
        var types = RegisteredProcessorTypes.Create();

        Assert.Equal(
            [
                ("flyerflipper.channelmap", "Channels"), ("flyerflipper.invert", "Invert"), ("flyerflipper.grayscale", "Grayscale"),
                ("flyerflipper.flip", "Flip"), ("flyerflipper.rotate", "Rotate"), ("flyerflipper.warp", "Warp"),
                ("flyerflipper.resize", "Resize"), ("flyerflipper.grain", "Grain"),
                ("flyerflipper.glitchbands", "Glitch bands"), ("flyerflipper.blockdisplacement", "Block displacement"),
                ("flyerflipper.paletteremap", "Palette remap"),
            ],
            types.Select(t => (t.TypeId, t.DisplayName)));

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
        var type = new ProcessorType<GrayscaleOptions>("someone.else", "Else", static () => new GrayscaleOptions(), static s => new GrayscaleProcessor(s));

        Assert.Throws<InvalidOperationException>(() => type.CreateInstance());
    }

    [Fact]
    public void ATypeRegisteredTwice_IsRejected()
    {
        var types = RegisteredProcessorTypes.Create();

        Assert.Throws<ArgumentException>(() => new PipelineSteps([.. types, types[0]], DefaultPipeline.TypeIds));
    }

    [Fact]
    public void ADefaultPipeline_NamingAnUnregisteredType_IsRejected()
        => Assert.Throws<ArgumentException>(() => new PipelineSteps(RegisteredProcessorTypes.Create(), ["nobody.nothing"]));

    [Fact]
    public void LoadingLegacySettings_KeepsARegisteredTypeOutsideTheDefaultPipeline()
    {
        using var steps = new PipelineSteps(RegisteredProcessorTypes.Create(), [ProcessorTypeIds.Resize]);

        steps.LoadLegacy(new Dictionary<string, JsonElement> { ["flyerflipper.flip"] = Json("""{"enabled":true,"horizontal":true}""") });

        Assert.Equal([ProcessorTypeIds.Resize, ProcessorTypeIds.Flip], steps.Steps.Select(s => s.TypeId));
        Assert.True(steps.Steps[1].IsAvailable && steps.Steps[1].IsEnabled);
    }

    [Fact]
    public void TheDefaultPipeline_IsTheOriginalSevenInDefaultOrder_AllOff_WithDistinctIds()
    {
        using var steps = new PipelineSteps(RegisteredProcessorTypes.Create().Reverse(), DefaultPipeline.TypeIds);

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
        using var steps = new PipelineSteps(RegisteredProcessorTypes.Create(), DefaultPipeline.TypeIds);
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
        using var steps = new PipelineSteps(RegisteredProcessorTypes.Create(), DefaultPipeline.TypeIds);

        steps.Load([new(Guid.NewGuid(), ProcessorTypeIds.Grayscale, enabled, Json(options))]);

        Assert.Equal(expected, Assert.Single(steps.Steps).IsEnabled);
    }

    [Fact]
    public void TurningAStepOnOrOff_RaisesOutputChangedAndChanged_ButNotStepsChanged()
    {
        using var steps = new PipelineSteps(RegisteredProcessorTypes.Create(), DefaultPipeline.TypeIds);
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
        using var steps = new PipelineSteps(RegisteredProcessorTypes.Create(), DefaultPipeline.TypeIds);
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
    public void EditingAStepThatHasNoEffect_IsSaved_ButDoesNotChangeTheOutput()
    {
        var red = new RgbColor(200, 16, 32);
        Check(ProcessorTypeIds.Warp, new WarpOptions(intensityDegrees: 0), new WarpOptions(radiusPercent: 50, intensityDegrees: 0));
        Check(ProcessorTypeIds.Grain, new GrainOptions(amountPercent: 0), new GrainOptions(amountPercent: 0, seed: 2));
        Check(ProcessorTypeIds.GlitchBands, new GlitchBandsOptions(coveragePercent: 0), new GlitchBandsOptions(coveragePercent: 0, seed: 2));
        Check(
            ProcessorTypeIds.BlockDisplacement,
            new BlockDisplacementOptions(coveragePercent: 0),
            new BlockDisplacementOptions(coveragePercent: 0, seed: 2));
        Check(ProcessorTypeIds.PaletteRemap, new PaletteRemapOptions([new(red)]), new PaletteRemapOptions([new(red, new RgbColor(1, 2, 3), keep: true)]));

        static void Check<T>(string typeId, T withoutEffect, T edited)
            where T : class
        {
            using var steps = new PipelineSteps(RegisteredProcessorTypes.Create(), [typeId]);
            var step = Assert.Single(steps.Steps);
            step.IsEnabled = true;
            SettingsOf<T>(step).Update(withoutEffect);
            var output = 0;
            var changed = 0;
            steps.OutputChanged += (_, _) => output++;
            steps.Changed += (_, _) => changed++;

            SettingsOf<T>(step).Update(edited);

            Assert.Equal((typeId, 0, 1), (typeId, output, changed));
        }
    }

    [Fact]
    public void StepsThatWereReplaced_NoLongerRaiseAnything()
    {
        using var steps = new PipelineSteps(RegisteredProcessorTypes.Create(), DefaultPipeline.TypeIds);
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
        using var steps = new PipelineSteps(RegisteredProcessorTypes.Create(), DefaultPipeline.TypeIds);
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
    public void DerivedOptionValues_AreNotSaved_AndOnesInAnOlderFile_AreDropped()
    {
        using var steps = new PipelineSteps(RegisteredProcessorTypes.Create(), DefaultPipeline.TypeIds);
        // As written before the derived values were left out: every one of them in the file.
        IReadOnlyList<PipelineStepSettings> older =
        [
            new(Guid.NewGuid(), ProcessorTypeIds.ChannelMap, true, Json("""{"red":"Blue","green":"Green","blue":"Red","hasEffect":true}""")),
            new(Guid.NewGuid(), ProcessorTypeIds.Rotate, true, Json("""{"angle":"Clockwise90","hasEffect":true,"swapsDimensions":true}""")),
            new(Guid.NewGuid(), ProcessorTypeIds.Warp, true, Json("""{"intensityDegrees":90,"hasEffect":true}""")),
            new(Guid.NewGuid(), ProcessorTypeIds.Flip, true, Json("""{"mirrorHorizontally":true,"hasEffect":true}""")),
        ];

        var normalized = steps.Normalize(older);
        steps.Load(older);
        var captured = steps.Capture();

        foreach (var options in normalized.Concat(captured).Select(s => s.Options))
        {
            Assert.False(options.TryGetProperty("hasEffect", out _), options.GetRawText());
            Assert.False(options.TryGetProperty("swapsDimensions", out _), options.GetRawText());
        }

        Assert.Equal("Clockwise90", captured[1].Options.GetProperty("angle").GetString()); // the real options survive
        // The presets' edited mark compares a preset, normalized, with the captured steps: an older preset still matches.
        Assert.Equal(captured.Select(s => s.Type), normalized.Select(s => s.Type));
        Assert.All(normalized.Zip(captured), p => Assert.True(JsonElement.DeepEquals(p.First.Options, p.Second.Options)));
    }

    [Fact]
    public void AStepOfAnUnknownType_IsKeptButUnavailable_AndItsOnOffAndOptionsSurvive()
    {
        using var steps = new PipelineSteps(RegisteredProcessorTypes.Create(), DefaultPipeline.TypeIds);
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
        using var steps = new PipelineSteps(RegisteredProcessorTypes.Create(), DefaultPipeline.TypeIds);

        steps.Load([new PipelineStepSettings(Guid.NewGuid(), "", true, default), new PipelineStepSettings(Guid.NewGuid(), ProcessorTypeIds.Flip, null, default)]);

        Assert.Equal([ProcessorTypeIds.Flip], steps.Steps.Select(s => s.TypeId));
        Assert.Equal(new FlipOptions(), SettingsOf<FlipOptions>(steps.Steps[0]).Current); // no options: defaults
        Assert.False(steps.Steps[0].IsEnabled);
    }

    [Fact]
    public void LoadingLegacySettings_KeepsEachTypesOptionsAndOnOff_InDefaultOrder()
    {
        using var steps = new PipelineSteps(RegisteredProcessorTypes.Create(), DefaultPipeline.TypeIds);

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
        using var steps = new PipelineSteps(RegisteredProcessorTypes.Create(), DefaultPipeline.TypeIds);
        steps.Load(
        [
            new(Guid.NewGuid(), ProcessorTypeIds.Resize, true, default),
            new(Guid.NewGuid(), "someplugin.sepia", true, default),
            new(Guid.NewGuid(), ProcessorTypeIds.Invert, false, default),
            new(Guid.NewGuid(), ProcessorTypeIds.Grayscale, true, default),
        ]);
        var tail = new RecordingProcessor("tail");
        using var pipeline = new ImageProcessingPipeline(steps, [tail]);

        Assert.Equal(
            [typeof(ResizeProcessor), typeof(GrayscaleProcessor), typeof(RecordingProcessor)],
            pipeline.Processors.Select(p => p.GetType()));
    }

    [Fact]
    public void ThePipeline_FollowsTheSteps_AndReportsListAndOnOffChanges()
    {
        using var steps = new PipelineSteps(RegisteredProcessorTypes.Create(), DefaultPipeline.TypeIds);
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
        using var steps = new PipelineSteps(RegisteredProcessorTypes.Create(), DefaultPipeline.TypeIds);
        using var pipeline = new ImageProcessingPipeline(steps, []);
        var changes = 0;
        pipeline.SettingsChanged += (_, _) => changes++;

        SettingsOf<WarpOptions>(steps.Steps.Single(s => s.TypeId == ProcessorTypeIds.Warp)).Update(new WarpOptions(intensityDegrees: 45));

        Assert.Equal(0, changes);
        Assert.Empty(pipeline.Processors);
    }

    // ---- Moving steps (Slice 18c) ----------------------------------------------------------------

    private static string[] TypesOf(PipelineSteps steps) => [.. steps.Steps.Select(s => s.TypeId)];

    [Fact]
    public void Move_PutsTheStepAtTheIndex_KeepingEveryStepAsItIs()
    {
        using var steps = new PipelineSteps(RegisteredProcessorTypes.Create(), DefaultPipeline.TypeIds);
        var before = steps.Steps.ToArray();
        var resize = before[^1];
        var settings = SettingsOf<ResizeOptions>(resize);
        settings.Update(new ResizeOptions(320, 240));

        Assert.True(steps.Move(resize.Id, 0));

        Assert.Equal([resize, .. before[..^1]], steps.Steps);
        Assert.Same(settings, resize.Instance!.Settings); // the same step, not a copy
        Assert.Equal(new ResizeOptions(320, 240), settings.Current);
        Assert.Equal(resize.Id, steps.Capture()[0].Id); // saved in the new order

        Assert.True(steps.Move(resize.Id, 3));
        Assert.Equal(resize, steps.Steps[3]);
        Assert.Equal(before.Length, steps.Steps.Count);
    }

    [Fact]
    public void Move_OfAnUnknownStep_OrToWhereItIs_ChangesAndRaisesNothing()
    {
        using var steps = new PipelineSteps(RegisteredProcessorTypes.Create(), DefaultPipeline.TypeIds);
        var order = TypesOf(steps);
        var raised = 0;
        steps.StepsChanged += (_, _) => raised++;
        steps.Changed += (_, _) => raised++;

        Assert.False(steps.Move(Guid.NewGuid(), 0));
        Assert.False(steps.Move(steps.Steps[2].Id, 2));

        Assert.Equal(order, TypesOf(steps));
        Assert.Equal(0, raised);
    }

    [Fact]
    public void Move_OutOfRange_Throws()
    {
        using var steps = new PipelineSteps(RegisteredProcessorTypes.Create(), DefaultPipeline.TypeIds);

        Assert.Throws<ArgumentOutOfRangeException>(() => steps.Move(steps.Steps[0].Id, steps.Steps.Count));
        Assert.Throws<ArgumentOutOfRangeException>(() => steps.Move(steps.Steps[0].Id, -1));
    }

    [Fact]
    public void Move_ReprocessesOnlyWhenTheStepsThatRunChangeOrder()
    {
        using var steps = new PipelineSteps(RegisteredProcessorTypes.Create(), DefaultPipeline.TypeIds);
        var (flip, rotate, resize) = (steps.Steps[3], steps.Steps[4], steps.Steps[6]);
        Assert.Equal((ProcessorTypeIds.Flip, ProcessorTypeIds.Rotate, ProcessorTypeIds.Resize), (flip.TypeId, rotate.TypeId, resize.TypeId));
        rotate.IsEnabled = true;
        resize.IsEnabled = true;
        var (listChanges, outputChanges, saves) = (0, 0, 0);
        steps.StepsChanged += (_, _) => listChanges++;
        steps.OutputChanged += (_, _) => outputChanges++;
        steps.Changed += (_, _) => saves++;

        steps.Move(flip.Id, 6);    // an off step: the same images
        steps.Move(resize.Id, 4);  // past Warp, which is off: still Rotate then Resize
        Assert.Equal((2, 0, 2), (listChanges, outputChanges, saves));

        steps.Move(resize.Id, 0);  // now before Rotate
        Assert.Equal((3, 1, 3), (listChanges, outputChanges, saves));
    }

    private static ProcessedImage Image(int width, int height)
    {
        var buffer = new ImageBuffer(new byte[width * height * 4], width, height, width * 4, ImagePixelFormat.Bgra8888Premultiplied);
        return ProcessedImage.FromSource(new SourceImage(new ImageReference(TestPaths.File("flyers", "gig.png")), buffer));
    }

    [Fact]
    public void ThePipeline_FollowsAMove_AndTheOrderChangesTheResult()
    {
        using var steps = new PipelineSteps(RegisteredProcessorTypes.Create(), DefaultPipeline.TypeIds);
        var rotate = steps.Steps.Single(s => s.TypeId == ProcessorTypeIds.Rotate);
        var resize = steps.Steps.Single(s => s.TypeId == ProcessorTypeIds.Resize);
        SettingsOf<RotateOptions>(rotate).Update(new RotateOptions(RotationAngle.Clockwise90));
        SettingsOf<ResizeOptions>(resize).Update(new ResizeOptions(maxWidth: 100, maxHeight: 1000));
        rotate.IsEnabled = true;
        resize.IsEnabled = true;
        using var pipeline = new ImageProcessingPipeline(steps, []);
        var changes = 0;
        pipeline.SettingsChanged += (_, _) => changes++;

        // Rotate, then fit 100 wide: 400x200 turns to 200x400, then shrinks to 100x200.
        var rotateFirst = pipeline.Process(Image(400, 200)).Buffer;
        Assert.Equal((100, 200), (rotateFirst.Width, rotateFirst.Height));

        steps.Move(resize.Id, 0);

        // Fit 100 wide first: 400x200 shrinks to 100x50, then turns to 50x100.
        Assert.Equal(1, changes);
        Assert.Equal([resize.Instance!.Processor, rotate.Instance!.Processor], pipeline.Processors);
        var resizeFirst = pipeline.Process(Image(400, 200)).Buffer;
        Assert.Equal((50, 100), (resizeFirst.Width, resizeFirst.Height));
    }

    // ---- Adding, duplicating, removing, renaming (Slice 18d) -------------------------------------

    private static string[] NamesOf(PipelineSteps steps) => [.. steps.Steps.Select(s => s.DisplayName)];

    private static PipelineStep StepOf(PipelineSteps steps, string typeId) => steps.Steps.First(s => s.TypeId == typeId);

    [Fact]
    public void Add_PutsANewStepOfTheTypeAtTheIndex_TurnedOn_WithDefaultOptions()
    {
        using var steps = new PipelineSteps(RegisteredProcessorTypes.Create(), DefaultPipeline.TypeIds);
        steps.Load([]);
        var (listChanges, outputChanges, saves) = (0, 0, 0);
        steps.StepsChanged += (_, _) => listChanges++;
        steps.OutputChanged += (_, _) => outputChanges++;
        steps.Changed += (_, _) => saves++;

        var warp = steps.Add(ProcessorTypeIds.Warp, 0);
        var invert = steps.Add(ProcessorTypeIds.Invert, 0);

        Assert.Equal([invert, warp], steps.Steps);
        Assert.True(warp.IsEnabled);
        Assert.Equal(new WarpOptions(), SettingsOf<WarpOptions>(warp).Current);
        Assert.Equal("Warp", warp.DisplayName);
        Assert.Null(warp.Label);
        Assert.NotEqual(warp.Id, invert.Id);
        Assert.Equal((2, 2, 2), (listChanges, outputChanges, saves));
    }

    [Fact]
    public void Add_OfAnUnknownType_OrOutOfRange_Throws()
    {
        using var steps = new PipelineSteps(RegisteredProcessorTypes.Create(), DefaultPipeline.TypeIds);

        Assert.Throws<ArgumentException>(() => steps.Add("someplugin.sepia", 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => steps.Add(ProcessorTypeIds.Warp, steps.Steps.Count + 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => steps.Add(ProcessorTypeIds.Warp, -1));
    }

    [Fact]
    public void NewStepsOfATypeAlreadyThere_AreNumbered_WithTheLowestFreeNumber()
    {
        using var steps = new PipelineSteps(RegisteredProcessorTypes.Create(), DefaultPipeline.TypeIds); // has one Warp

        var warp2 = steps.Add(ProcessorTypeIds.Warp, 0);
        var warp3 = steps.Add(ProcessorTypeIds.Warp, 0);
        Assert.Equal(("Warp 2", "Warp 3"), (warp2.DisplayName, warp3.DisplayName));

        steps.Remove(warp2.Id);
        Assert.Equal("Warp 2", steps.Add(ProcessorTypeIds.Warp, 0).DisplayName);

        // A renamed step frees its name: a new Warp is plain "Warp" again once nothing shows that name.
        steps.Steps.Single(s => s.DisplayName == "Warp").Label = "Ripple";
        Assert.Equal("Warp", steps.Add(ProcessorTypeIds.Warp, 0).DisplayName);
    }

    [Fact]
    public void Duplicate_CopiesTheStepJustAfterIt_AsAStepOfItsOwn()
    {
        using var steps = new PipelineSteps(RegisteredProcessorTypes.Create(), DefaultPipeline.TypeIds);
        var warp = StepOf(steps, ProcessorTypeIds.Warp);
        SettingsOf<WarpOptions>(warp).Update(new WarpOptions(intensityDegrees: 45));
        warp.IsEnabled = true;
        var index = steps.Steps.ToList().IndexOf(warp);
        var outputChanges = 0;
        steps.OutputChanged += (_, _) => outputChanges++;

        var copy = steps.Duplicate(warp.Id)!;

        Assert.Same(copy, steps.Steps[index + 1]);
        Assert.NotEqual(warp.Id, copy.Id);
        Assert.True(copy.IsEnabled);
        Assert.Equal("Warp 2", copy.DisplayName);
        Assert.Equal(new WarpOptions(intensityDegrees: 45), SettingsOf<WarpOptions>(copy).Current);
        Assert.Equal(1, outputChanges); // a second Warp now runs

        // Its own settings: changing the copy leaves the original alone.
        SettingsOf<WarpOptions>(copy).Update(new WarpOptions(intensityDegrees: 90));
        Assert.Equal(new WarpOptions(intensityDegrees: 45), SettingsOf<WarpOptions>(warp).Current);
    }

    [Fact]
    public void Duplicate_OfAStepThatIsOff_DoesNotReprocess_AndOfAnUnknownOrUnavailableStep_DoesNothing()
    {
        using var steps = new PipelineSteps(RegisteredProcessorTypes.Create(), DefaultPipeline.TypeIds);
        var outputChanges = 0;
        steps.OutputChanged += (_, _) => outputChanges++;

        Assert.False(steps.Duplicate(StepOf(steps, ProcessorTypeIds.Flip).Id)!.IsEnabled);
        Assert.Equal(0, outputChanges);

        steps.Load([new(Guid.NewGuid(), "someplugin.sepia", true, default)]);
        Assert.Null(steps.Duplicate(steps.Steps[0].Id));
        Assert.Null(steps.Duplicate(Guid.NewGuid()));
        Assert.Single(steps.Steps);
    }

    [Fact]
    public void Remove_TakesTheStepOut_AndStopsListeningToIt()
    {
        using var steps = new PipelineSteps(RegisteredProcessorTypes.Create(), DefaultPipeline.TypeIds);
        var rotate = StepOf(steps, ProcessorTypeIds.Rotate);
        var count = steps.Steps.Count;
        var (outputChanges, saves) = (0, 0);
        steps.OutputChanged += (_, _) => outputChanges++;
        steps.Changed += (_, _) => saves++;

        Assert.True(steps.Remove(rotate.Id));
        Assert.Equal(count - 1, steps.Steps.Count);
        Assert.DoesNotContain(rotate, steps.Steps);
        Assert.Equal((0, 1), (outputChanges, saves)); // it was off: the same images

        rotate.IsEnabled = true;
        rotate.Label = "Gone";
        Assert.Equal((0, 1), (outputChanges, saves));

        Assert.False(steps.Remove(rotate.Id));
    }

    [Fact]
    public void Remove_OfAStepThatRuns_Reprocesses_AndThePipelineDropsIt()
    {
        using var steps = new PipelineSteps(RegisteredProcessorTypes.Create(), DefaultPipeline.TypeIds);
        var invert = StepOf(steps, ProcessorTypeIds.Invert);
        invert.IsEnabled = true;
        using var pipeline = new ImageProcessingPipeline(steps, []);
        Assert.Single(pipeline.Processors);
        var changes = 0;
        pipeline.SettingsChanged += (_, _) => changes++;

        steps.Remove(invert.Id);

        Assert.Equal(1, changes);
        Assert.Empty(pipeline.Processors);
    }

    [Theory]
    [InlineData("Big warp", "Big warp", "Big warp")]
    [InlineData("  Big warp  ", "Big warp", "Big warp")]
    [InlineData("", null, "Warp")]
    [InlineData("   ", null, "Warp")]
    [InlineData("Warp", null, "Warp")] // the type's own name is no label
    public void Label_IsTrimmed_AndBlankOrTheTypesNameMeansNone(string typed, string? label, string shown)
    {
        using var steps = new PipelineSteps(RegisteredProcessorTypes.Create(), DefaultPipeline.TypeIds);
        var warp = StepOf(steps, ProcessorTypeIds.Warp);
        warp.Label = "Something";

        warp.Label = typed;

        Assert.Equal(label, warp.Label);
        Assert.Equal(shown, warp.DisplayName);
    }

    [Fact]
    public void Renaming_IsSaved_ButDoesNotReprocess()
    {
        using var steps = new PipelineSteps(RegisteredProcessorTypes.Create(), DefaultPipeline.TypeIds);
        var warp = StepOf(steps, ProcessorTypeIds.Warp);
        warp.IsEnabled = true;
        var (outputChanges, saves, labelChanges) = (0, 0, 0);
        steps.OutputChanged += (_, _) => outputChanges++;
        steps.Changed += (_, _) => saves++;
        warp.LabelChanged += (_, _) => labelChanges++;

        warp.Label = "Ripple";
        warp.Label = "Ripple "; // the same once trimmed

        Assert.Equal((0, 1, 1), (outputChanges, saves, labelChanges));
    }

    [Fact]
    public void Labels_AreSavedAndLoaded_AndAStepWithoutOneSavesNone()
    {
        using var steps = new PipelineSteps(RegisteredProcessorTypes.Create(), DefaultPipeline.TypeIds);
        var copy = steps.Duplicate(StepOf(steps, ProcessorTypeIds.Warp).Id)!;
        StepOf(steps, ProcessorTypeIds.Resize).Label = "Shrink";

        var saved = steps.Capture();
        Assert.Equal("Warp 2", saved.Single(s => s.Id == copy.Id).Label);
        Assert.Null(saved.Single(s => s.Type == ProcessorTypeIds.Invert).Label);

        using var restored = new PipelineSteps(RegisteredProcessorTypes.Create(), DefaultPipeline.TypeIds);
        restored.Load(saved);

        Assert.Equal(NamesOf(steps), NamesOf(restored));
        Assert.Contains("Shrink", NamesOf(restored));
    }
}
