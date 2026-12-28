using Avalonia.Controls;
using FlyerFlipper.Core.Pipeline;

namespace FlyerFlipper.UI.Processors;

/// <summary>
/// Makes the settings control for steps of one processor type (decision 32a). Lives in the UI layer because
/// it produces an Avalonia control (PLAN.md decision 15); a future native plugin would return a
/// <c>NativeControlHost</c>-based control here. The name and position come from the processor type.
/// </summary>
public interface IProcessorControlProvider
{
    /// <summary>The <see cref="IProcessorType.TypeId"/> this makes controls for.</summary>
    string TypeId { get; }

    /// <summary>
    /// Creates a step's settings control, bound to that step's <see cref="ProcessorInstance.Settings"/>.
    /// Called on the UI thread.
    /// </summary>
    Control CreateControl(IProcessorSettings settings);
}

/// <summary>
/// A provider for a type whose steps read a <see cref="ProcessorSettings{TOptions}"/>. The factory it is
/// registered with makes the control, so a processor doesn't need a provider class of its own.
/// </summary>
public sealed class ProcessorControlProvider<TOptions> : IProcessorControlProvider
    where TOptions : class
{
    private readonly Func<ProcessorSettings<TOptions>, Control> _create;

    public ProcessorControlProvider(string typeId, Func<ProcessorSettings<TOptions>, Control> create)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(typeId);
        ArgumentNullException.ThrowIfNull(create);
        TypeId = typeId;
        _create = create;
    }

    public string TypeId { get; }

    public Control CreateControl(IProcessorSettings settings)
        => _create(settings as ProcessorSettings<TOptions>
            ?? throw new ArgumentException($"'{TypeId}' controls need a {typeof(ProcessorSettings<TOptions>).Name}.", nameof(settings)));
}
