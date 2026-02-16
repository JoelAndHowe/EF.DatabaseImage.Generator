using Microsoft.EntityFrameworkCore;
using DbImageBuilder.Abstractions.Options;

namespace DbImageBuilder.Abstractions;

public interface IContextFactory<TContext> where TContext : DbContext
{
    TContext Create(string connectionString);
}