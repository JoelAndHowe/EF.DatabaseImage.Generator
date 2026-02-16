using System.Threading.Tasks;
using System.Threading;

namespace DbImageBuilder.Abstractions;

/// <summary>
/// Interface used for any pre-image generation checks that we want to make. (For example,
/// is Docker currently running)
/// </summary>
public interface IPreflightCheck
{
    /// <summary>
    /// A name for the check, that we can use for logging.
    /// </summary>
    string Name { get; }
    /// <summary>
    /// The actual implementation of the 'check' itself.
    /// </summary>
    /// <param name="ct">Cancellation token to track if we want to stop it running.</param>
    /// <returns>A task that can be run, asynchronously.</returns>
    Task CheckAsync(CancellationToken ct = default);
}
