namespace F1Portal.Api.Common.Extensions;

public interface IEndpointGroup
{
    void Map(IEndpointRouteBuilder app);
}

public static class EndpointExtensions
{
    public static WebApplication MapEndpoints(this WebApplication app)
    {
        var groups = typeof(Program).Assembly
            .GetTypes()
            .Where(t => t is { IsAbstract: false, IsInterface: false } && typeof(IEndpointGroup).IsAssignableFrom(t))
            .Select(Activator.CreateInstance)
            .Cast<IEndpointGroup>();

        foreach (var group in groups)
        {
            group.Map(app);
        }

        return app;
    }
}
