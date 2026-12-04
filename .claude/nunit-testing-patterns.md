# xUnit Testing Patterns

Patterns learned from building integration tests for tenancy agreement workflow services.

## Class Setup

```csharp
public class MyServiceTests : AbstractDbIntegrationTests
{
    public MyServiceTests(ITestOutputHelper testOutputHelper) : base(testOutputHelper) { }

    protected override void ConfigureServices(IServiceCollection serviceCollection)
    {
        base.ConfigureServices(serviceCollection);
        // Register mocks before base DI wires up the real implementations
        AccountingSystemMockHelper = new AccountingSystemMockHelper();
        AccountingSystemMockHelper.Setup(serviceCollection);

        MyMock = new Mock<IMyService>();
        _ = serviceCollection.AddScoped(x => MyMock.Object);
    }

    protected override void Configure()
    {
        base.Configure();
        Service = ServiceProvider.GetService<IMyService>();
    }

    private IMyService Service { get; set; }
    private Mock<IMyService> MyMock { get; set; }
    private AccountingSystemMockHelper AccountingSystemMockHelper { get; set; }
}
```
