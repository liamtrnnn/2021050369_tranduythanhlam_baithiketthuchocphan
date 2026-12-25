namespace QuanLyKetQua.Web.Application.Abstractions;

/// <summary>Yêu cầu GHI dữ liệu.</summary>
public interface ICommand<TResult>;

/// <summary>Yêu cầu ĐỌC dữ liệu.</summary>
public interface IQuery<TResult>;

public interface ICommandHandler<in TCommand, TResult> where TCommand : ICommand<TResult>
{
    Task<TResult> Handle(TCommand command);
}

public interface IQueryHandler<in TQuery, TResult> where TQuery : IQuery<TResult>
{
    Task<TResult> Handle(TQuery query);
}

public interface IDispatcher
{
    Task<TResult> Send<TResult>(ICommand<TResult> command);
    Task<TResult> Query<TResult>(IQuery<TResult> query);
}

/// <summary>Tìm đúng handler trong DI theo kiểu của command/query.</summary>
public class Dispatcher(IServiceProvider services) : IDispatcher
{
    public Task<TResult> Send<TResult>(ICommand<TResult> command)
    {
        dynamic handler = services.GetRequiredService(
            typeof(ICommandHandler<,>).MakeGenericType(command.GetType(), typeof(TResult)));
        return handler.Handle((dynamic)command);
    }

    public Task<TResult> Query<TResult>(IQuery<TResult> query)
    {
        dynamic handler = services.GetRequiredService(
            typeof(IQueryHandler<,>).MakeGenericType(query.GetType(), typeof(TResult)));
        return handler.Handle((dynamic)query);
    }
}

public static class CqrsRegistration
{
    public static IServiceCollection AddCqrs(this IServiceCollection services)
    {
        services.AddScoped<IDispatcher, Dispatcher>();

        var handlers =
            from type in typeof(CqrsRegistration).Assembly.GetTypes()
            where type is { IsClass: true, IsAbstract: false }
            from contract in type.GetInterfaces()
            where contract.IsGenericType
                  && (contract.GetGenericTypeDefinition() == typeof(ICommandHandler<,>)
                      || contract.GetGenericTypeDefinition() == typeof(IQueryHandler<,>))
            select (contract, type);

        foreach (var (contract, type) in handlers)
            services.AddScoped(contract, type);

        return services;
    }
}
