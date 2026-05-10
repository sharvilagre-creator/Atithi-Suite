using AtithiSuite.Core.Entities;

namespace AtithiSuite.Core.Interfaces;

public interface ICommunicationRepository
{
    IQueryable<NotificationTemplate> NotificationTemplates { get; }
    IQueryable<Hotel> Hotels { get; }

    void AddNotificationTemplate(NotificationTemplate template);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
