using Microsoft.EntityFrameworkCore;

namespace Presentkort.Shared.Persistence;

/// <summary>
/// Base for every module's DbContext: the context uses the scope's shared connection and joins the
/// <see cref="UnitOfWork"/>'s transaction. Each module maps only tables carrying its own prefix.
/// </summary>
public abstract class ModuleDbContext : DbContext
{
    protected ModuleDbContext(DbContextOptions options, UnitOfWork unitOfWork)
        : base(options)
    {
        unitOfWork.Enlist(this);
    }
}
