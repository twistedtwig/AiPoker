using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace AiPoker.Web.Tests.Components;

public abstract class ComponentTestBase
{
    private bool _isRendererConfigured;

    protected BunitContext Context { get; private set; } = null!;

    protected FakeTimeProvider TimeProvider { get; private set; } = null!;

    [SetUp]
    public void SetUpContext()
    {
        _isRendererConfigured = false;
        Context = new BunitContext();
        TimeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));
        Context.Services.AddSingleton<TimeProvider>(TimeProvider);
    }

    [TearDown]
    public void TearDownContext()
    {
        Context.Dispose();
    }

    /// <summary>Signs a test user in (call before rendering). Pass <c>SystemAdmin</c> as a role for an administrator.</summary>
    protected void SignInAs(string name, params string[] roles)
    {
        var authorization = Context.AddAuthorization();
        authorization.SetAuthorized(name);
        authorization.SetRoles(roles);
    }

    protected void SignOut()
    {
        Context.AddAuthorization().SetNotAuthorized();
    }

    /// <summary>Renders as an interactive server component. Register services before the first render.</summary>
    protected IRenderedComponent<TComponent> Render<TComponent>(Action<ComponentParameterCollectionBuilder<TComponent>>? parameterBuilder = null)
        where TComponent : IComponent
    {
        if (!_isRendererConfigured)
        {
            Context.JSInterop.Mode = JSRuntimeMode.Loose;
            Context.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
            _isRendererConfigured = true;
        }

        return Context.Render(parameterBuilder ?? (_ => { }));
    }
}
