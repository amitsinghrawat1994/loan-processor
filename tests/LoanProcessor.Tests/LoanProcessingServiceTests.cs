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
    public class LoanProcessingServiceTests : IDisposable
    {
        private readonly DbContextOptions<LoanDbContext> _options;
        private readonly Mock<ILogger<LoanProcessingService>> _loggerMock;
        private LoanDbContext? _context;

        public LoanProcessingServiceTests()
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

        [Fact]
        public async Task ProcessAsync_ApplicationNotFound_ReturnsNull()
        {
            // Arrange
            _context = new LoanDbContext(_options);
            var service = new LoanProcessingService(new List<ILoanHandler>(), _context, _loggerMock.Object);

            // Act
            var result = await service.ProcessAsync(Guid.NewGuid());

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public async Task ProcessAsync_AllHandlersContinue_ReturnsApplication()
        {
            // Arrange
            _context = new LoanDbContext(_options);
            var application = new LoanApplication { Id = Guid.NewGuid(), ApplicantName = "John Doe", SSN = "123456789", Amount = 10000 };
            _context.LoanApplications.Add(application);
            await _context.SaveChangesAsync();

            var handler1Mock = new Mock<ILoanHandler>();
            handler1Mock.Setup(h => h.HandleAsync(application, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new HandlerResult(true));

            var handler2Mock = new Mock<ILoanHandler>();
            handler2Mock.Setup(h => h.HandleAsync(application, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new HandlerResult(true));

            var handlers = new List<ILoanHandler> { handler1Mock.Object, handler2Mock.Object };
            var service = new LoanProcessingService(handlers, _context, _loggerMock.Object);

            // Act
            var result = await service.ProcessAsync(application.Id);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(application.Id, result.Id);
            handler1Mock.Verify(h => h.HandleAsync(application, It.IsAny<CancellationToken>()), Times.Once);
            handler2Mock.Verify(h => h.HandleAsync(application, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ProcessAsync_HandlerStopsChain_StopsProcessing()
        {
            // Arrange
            _context = new LoanDbContext(_options);
            var application = new LoanApplication { Id = Guid.NewGuid(), ApplicantName = "John Doe", SSN = "123456789", Amount = 10000 };
            _context.LoanApplications.Add(application);
            await _context.SaveChangesAsync();

            var handler1Mock = new Mock<ILoanHandler>();
            handler1Mock.Setup(h => h.HandleAsync(It.IsAny<LoanApplication>(), It.IsAny<CancellationToken>()))
                .Callback<LoanApplication, CancellationToken>((app, ct) =>
                {
                    app.Status = LoanStatus.Rejected;
                    app.DecisionReason = "Failed";
                    app.UpdatedAt = DateTime.UtcNow;
                })
                .ReturnsAsync(new HandlerResult(false, LoanStatus.Rejected, "Failed"));

            var handler2Mock = new Mock<ILoanHandler>();
            // This should not be called

            var handlers = new List<ILoanHandler> { handler1Mock.Object, handler2Mock.Object };
            var service = new LoanProcessingService(handlers, _context, _loggerMock.Object);

            // Act
            var result = await service.ProcessAsync(application.Id);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(LoanStatus.Rejected, result.Status);
            Assert.Equal("Failed", result.DecisionReason);
            handler1Mock.Verify(h => h.HandleAsync(It.IsAny<LoanApplication>(), It.IsAny<CancellationToken>()), Times.Once);
            handler2Mock.Verify(h => h.HandleAsync(It.IsAny<LoanApplication>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task ProcessAsync_HandlerUpdatesStatus_SavesToDatabase()
        {
            // Arrange
            _context = new LoanDbContext(_options);
            var application = new LoanApplication { Id = Guid.NewGuid(), ApplicantName = "John Doe", SSN = "123456789", Amount = 10000 };
            _context.LoanApplications.Add(application);
            await _context.SaveChangesAsync();

            var handlerMock = new Mock<ILoanHandler>();
            handlerMock.Setup(h => h.HandleAsync(It.IsAny<LoanApplication>(), It.IsAny<CancellationToken>()))
                .Callback<LoanApplication, CancellationToken>((app, ct) =>
                {
                    app.Status = LoanStatus.Approved;
                    app.DecisionReason = "Approved";
                    app.UpdatedAt = DateTime.UtcNow;
                })
                .ReturnsAsync(new HandlerResult(false, LoanStatus.Approved, "Approved"));

            var handlers = new List<ILoanHandler> { handlerMock.Object };
            var service = new LoanProcessingService(handlers, _context, _loggerMock.Object);

            // Act
            var result = await service.ProcessAsync(application.Id);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(LoanStatus.Approved, result!.Status);
            Assert.Equal("Approved", result.DecisionReason);
            Assert.NotNull(result.UpdatedAt);
        }
    }
}