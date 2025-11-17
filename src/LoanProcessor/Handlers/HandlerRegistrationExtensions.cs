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

            // Historically, we were relying on registration order. With IOrderedLoanHandler available handlers can also
            // apply explicit Order; when ServiceProvider resolves IEnumerable<ILoanHandler> it preserves registration order
            // but LoanProcessingService should use IOrderedLoanHandler to sort handlers if present. Registration order is still respected for types without Order.

            return services;
        }
    }
}
