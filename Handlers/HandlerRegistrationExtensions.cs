using Microsoft.Extensions.DependencyInjection;
using System;
using System.Linq;

namespace LoanProcessor.Handlers
{
    public static class HandlerRegistrationExtensions
    {
        /// <summary>
        /// Registers the given handler types as ILoanHandler in the supplied order. The DI 'IEnumerable<ILoanHandler>'
        /// will preserve this registration order (the sequence in which AddScoped is called), so it's the simplest
        /// way to control the pipeline order without changing individual handler code.
        /// </summary>
        public static IServiceCollection AddOrderedLoanHandlers(this IServiceCollection services, params Type[] orderedHandlerTypes)
        {
            if (orderedHandlerTypes == null || orderedHandlerTypes.Length == 0) return services;

            foreach (var t in orderedHandlerTypes)
            {
                if (!typeof(ILoanHandler).IsAssignableFrom(t))
                {
                    throw new ArgumentException($"Type {t.FullName} must implement ILoanHandler");
                }
                // register as ILoanHandler; the order matters—the registration happens in this sequence
                services.AddScoped(typeof(ILoanHandler), t);
            }

            return services;
        }

        /// <summary>
        /// Alternate overload that accepts handler types generically.
        /// Example: services.AddOrderedLoanHandlers(typeof(ValidationHandler), typeof(DuplicateCheckHandler))
        /// </summary>
        public static IServiceCollection AddOrderedLoanHandlers<T1>(this IServiceCollection services)
            where T1 : class, ILoanHandler
        {
            return services.AddScoped<ILoanHandler, T1>();
        }
    }
}
