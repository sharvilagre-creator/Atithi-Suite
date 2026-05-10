using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Data;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class CommunicationRepository : ICommunicationRepository
{
    private readonly AppDbContext _context;

    public CommunicationRepository(AppDbContext context) => _context = context;

    public IQueryable<NotificationTemplate> NotificationTemplates => _context.NotificationTemplates;
    public IQueryable<Hotel> Hotels => _context.Hotels;

    public void AddNotificationTemplate(NotificationTemplate template) =>
        _context.NotificationTemplates.Add(template);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _context.SaveChangesAsync(cancellationToken);
}
