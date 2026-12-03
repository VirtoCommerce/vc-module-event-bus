using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Moq;
using VirtoCommerce.EventBusModule.Core.Models;
using VirtoCommerce.EventBusModule.Core.Services;
using VirtoCommerce.EventBusModule.Data.Services;
using Xunit;

namespace VirtoCommerce.EventBusModule.Tests;

public class EventBusSubscriptionsServiceTests
{
    private const string EventId = "TestEvent";
    private const string ConnectionName = "TestConnection";

    [Fact]
    public async Task GetSubscriptionsByEventIdAsync_ReadsAllPages()
    {
        var subscriptions = CreateSubscriptions(250);
        List<int> requests = [];
        var service = CreateService(subscriptions, requests);

        var result = await service.GetSubscriptionsByEventIdAsync(EventId);

        Assert.Equal(subscriptions.Select(x => x.Name), result.Select(x => x.Name));
        AssertPagedRequests(requests);
    }

    [Fact]
    public async Task GetSubscriptionsByConnectionNameAsync_ReadsAllPages()
    {
        var subscriptions = CreateSubscriptions(250);
        List<int> requests = [];
        var service = CreateService(subscriptions, requests);

        var result = await service.GetSubscriptionsByConnectionNameAsync(ConnectionName);

        Assert.Equal(subscriptions.Select(x => x.Name), result.Select(x => x.Name));
        AssertPagedRequests(requests);
    }

    private static void AssertPagedRequests(List<int> requests)
    {
        Assert.True(requests.Count > 1);
        Assert.All(requests, x => Assert.NotEqual(int.MaxValue, x));
    }

    private static List<Subscription> CreateSubscriptions(int count)
    {
        return [.. Enumerable.Range(0, count).Select(x => new Subscription { Id = $"id-{x}", Name = $"subscription-{x}", ConnectionName = ConnectionName })];
    }

    private static EventBusSubscriptionsService CreateService(List<Subscription> subscriptions, List<int> requests)
    {
        var searchService = new Mock<ISubscriptionSearchService>();
        searchService
            .Setup(x => x.SearchAsync(It.IsAny<SubscriptionSearchCriteria>(), It.IsAny<bool>()))
            .ReturnsAsync((SubscriptionSearchCriteria criteria, bool _) =>
            {
                requests.Add(criteria.Take);

                return new SubscriptionSearchResult
                {
                    TotalCount = subscriptions.Count,
                    Results = [.. subscriptions.Skip(criteria.Skip).Take(criteria.Take)],
                };
            });

        var configurationService = new Mock<IEventBusReadConfigurationService>();
        configurationService.Setup(x => x.GetSubscriptionsByEventId(EventId)).Returns([]);
        configurationService.Setup(x => x.GetSubscriptions()).Returns([]);

        return new EventBusSubscriptionsService(searchService.Object, configurationService.Object);
    }
}
