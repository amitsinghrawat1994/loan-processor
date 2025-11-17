using LoanProcessor.Data;
using LoanProcessor.Entities;
using LoanProcessor.Handlers;
using LoanProcessor.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace LoanProcessor.Tests
{
    public class HandlerOrderingAndErrorHandlingTests : IDisposable
    {
        private readonly DbContextOptions<LoanDbContext> _options;
        private readonly Mock<ILogger<LoanProcessingService>> _loggerMock;
        private LoanDbContext? _context;

        public HandlerOrderingAndErrorHandlingTests()
        {
            _options = new DbContextOptionsBuilder<LoanDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;
            _loggerMock = new Mock<ILogger<LoanProcessingService>>();
        }

        public void Dispose()
        {
            _context?.Dispose();
        }

        private class TestOrderedHandler : ILoanHandler, IOrderedLoanHandler
        {
            private readonly Func<LoanApplication, Task<HandlerResult>> _action;
            public int Order { get; }
            private readonly List<string> _log;
            private readonly string _label;

            public TestOrderedHandler(int order, string label, List<string> log, Func<LoanApplication, Task<HandlerResult>> action)
            {
                Order = order;
                _action = action;
                _log = log;
                _label = label;
            }

            public Task<HandlerResult> HandleAsync(LoanApplication application, CancellationToken ct = default)
            {
                _log.Add(_label);
                return _action(application);
            }
        }

        [Fact]
        public async Task ProcessAsync_HandlersRunInOrderByOrderProperty()
        {
            _context = new LoanDbContext(_options);
            var application = new LoanApplication { Id = Guid.NewGuid(), ApplicantName = "John", SSN = "111222333", Amount = 1000 };
            _context.LoanApplications.Add(application);
            await _context.SaveChangesAsync();

            var invoked = new List<string>();
            var h1 = new TestOrderedHandler(50, "50", invoked, app => Task.FromResult(new HandlerResult(true)));
            var h2 = new TestOrderedHandler(10, "10", invoked, app => Task.FromResult(new HandlerResult(true)));
            var h3 = new TestOrderedHandler(20, "20", invoked, app => Task.FromResult(new HandlerResult(true)));

            var handlers = new List<ILoanHandler> { h1, h2, h3 };
            var service = new LoanProcessingService(handlers, _context, _loggerMock.Object);

            var result = await service.ProcessAsync(application.Id);

            Assert.NotNull(result);
            // Expect order: h2 (10), h3 (20), h1 (50)
            Assert.Equal(3, handlers.Count);
            Assert.Equal(new List<string> { "10", "20", "50" }, invoked);
        }

        [Fact]
        public async Task ProcessAsync_HandlerThrows_ExceptionHandledAndApplicationRejected()
        {
            _context = new LoanDbContext(_options);
            var application = new LoanApplication { Id = Guid.NewGuid(), ApplicantName = "John", SSN = "111222333", Amount = 1000 };
            _context.LoanApplications.Add(application);
            await _context.SaveChangesAsync();

            var invoked = new List<string>();
            var handler1 = new TestOrderedHandler(0, "h1", invoked, app => Task.FromResult(new HandlerResult(true)));
            var handlerThatThrows = new TestOrderedHandler(1, "throw", invoked, app => throw new InvalidOperationException("boom"));
            var handler3 = new TestOrderedHandler(2, "h3", invoked, app => Task.FromResult(new HandlerResult(true)));

            var handlers = new List<ILoanHandler> { handler1, handlerThatThrows, handler3 };
            var service = new LoanProcessingService(handlers, _context, _loggerMock.Object);

            var result = await service.ProcessAsync(application.Id);

            Assert.NotNull(result);
            Assert.Equal(LoanStatus.Rejected, result.Status);
            Assert.Contains("Handler exception", result.DecisionReason);
            Assert.Equal(new List<string> { "h1", "throw" }, invoked);
        }
    }
}
