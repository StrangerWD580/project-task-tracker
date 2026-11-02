using System;
using System.Collections.Concurrent;

namespace TaskTracker.Core.Infrastructure
{
    /// <summary>
    /// Легковесный DI-контейнер (инверсия управления IoC и внедрение зависимостей DIP).
    /// Поддерживает жизненные циклы Singleton и Transient.
    /// </summary>
    public class ServiceContainer
    {
        private readonly ConcurrentDictionary<Type, Func<ServiceContainer, object>> _registrations =
            new ConcurrentDictionary<Type, Func<ServiceContainer, object>>();
        private readonly ConcurrentDictionary<Type, object> _singletons =
            new ConcurrentDictionary<Type, object>();

        public void RegisterSingleton<TInterface>(TInterface instance)
        {
            _singletons[typeof(TInterface)] = instance;
            _registrations[typeof(TInterface)] = _ => instance;
        }

        public void RegisterSingleton<TInterface>(Func<ServiceContainer, TInterface> factory)
        {
            _registrations[typeof(TInterface)] = c => _singletons.GetOrAdd(typeof(TInterface), _ => factory(c));
        }

        public void RegisterTransient<TInterface>(Func<ServiceContainer, TInterface> factory)
        {
            _registrations[typeof(TInterface)] = c => factory(c);
        }

        public T Resolve<T>()
        {
            if (_registrations.TryGetValue(typeof(T), out var factory))
            {
                return (T)factory(this);
            }
            throw new InvalidOperationException($"Зависимость типа {typeof(T).FullName} не зарегистрирована в контейнере.");
        }
    }
}
