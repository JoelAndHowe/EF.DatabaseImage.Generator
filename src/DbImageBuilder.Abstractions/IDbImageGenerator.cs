using Microsoft.EntityFrameworkCore;
using DbImageBuilder.Abstractions.Options;
using System.Threading;
using System.Threading.Tasks;

namespace DbImageBuilder.Abstractions;

/// <summary>
/// Interface used for an implementation of an Image Generator.
/// </summary>
public interface IDbImageGenerator<TContext> where TContext : DbContext
{
    Task GenerateAsync(CancellationToken ct = default);
}