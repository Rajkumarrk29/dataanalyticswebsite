using DataAnalytics.Data;

namespace DataAnalytics.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;
    private readonly IServiceProvider _services;

    public UnitOfWork(ApplicationDbContext context, IServiceProvider services)
    {
        _context = context;
        _services = services;
    }

    public IRepository<T> Repository<T>() where T : class => _services.GetRequiredService<IRepository<T>>();

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _context.SaveChangesAsync(cancellationToken);
}
