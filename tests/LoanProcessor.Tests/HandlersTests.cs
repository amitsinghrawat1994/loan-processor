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
    public class HandlersTests : IDisposable
    {
        private readonly DbContextOptions<LoanDbContext> _options;
        private readonly Mock<ILogger<ValidationHandler>> _validationLoggerMock;
        private readonly Mock<ILogger<CreditScoreHandler>> _creditScoreLoggerMock;
        private readonly Mock<ILogger<DuplicateCheckHandler>> _duplicateLoggerMock;
        private readonly Mock<ILogger<FraudCheckHandler>> _fraudLoggerMock;
        private readonly Mock<ILogger<IncomeVerificationHandler>> _incomeLoggerMock;
        private readonly Mock<ILogger<UnderwritingHandler>> _underwritingLoggerMock;
        private readonly Mock<ICreditScoreService> _creditScoreServiceMock;
        private LoanDbContext? _context;

        public HandlersTests()
        {
            _options = new DbContextOptionsBuilder<LoanDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;
            _validationLoggerMock = new Mock<ILogger<ValidationHandler>>();
            _creditScoreLoggerMock = new Mock<ILogger<CreditScoreHandler>>();
            _duplicateLoggerMock = new Mock<ILogger<DuplicateCheckHandler>>();
            _fraudLoggerMock = new Mock<ILogger<FraudCheckHandler>>();
            _incomeLoggerMock = new Mock<ILogger<IncomeVerificationHandler>>();
            _underwritingLoggerMock = new Mock<ILogger<UnderwritingHandler>>();
            _creditScoreServiceMock = new Mock<ICreditScoreService>();
        }

        public void Dispose()
        {
            _context?.Dispose();
        }

        [Fact]
        public async Task ValidationHandler_ValidApplication_ReturnsContinue()
        {
            // Arrange
            _context = new LoanDbContext(_options);
            var application = new LoanApplication { Id = Guid.NewGuid(), ApplicantName = "John Doe", SSN = "123456789", Amount = 10000 };
            _context.LoanApplications.Add(application);
            await _context.SaveChangesAsync();
            var handler = new ValidationHandler(_context, _validationLoggerMock.Object);

            // Act
            var result = await handler.HandleAsync(application);

            // Assert
            Assert.True(result.ContinueChain);
            Assert.Equal(LoanStatus.Validated, result.UpdatedStatus);
        }

        [Fact]
        public async Task ValidationHandler_InvalidName_ReturnsReject()
        {
            // Arrange
            _context = new LoanDbContext(_options);
            var application = new LoanApplication { Id = Guid.NewGuid(), ApplicantName = "", SSN = "123456789", Amount = 10000 };
            _context.LoanApplications.Add(application);
            await _context.SaveChangesAsync();
            var handler = new ValidationHandler(_context, _validationLoggerMock.Object);

            // Act
            var result = await handler.HandleAsync(application);

            // Assert
            Assert.False(result.ContinueChain);
            Assert.Equal(LoanStatus.Rejected, result.UpdatedStatus);
            Assert.Contains("Validation failed", result.Reason);
        }

        [Fact]
        public async Task ValidationHandler_InvalidSSN_ReturnsReject()
        {
            // Arrange
            _context = new LoanDbContext(_options);
            var application = new LoanApplication { Id = Guid.NewGuid(), ApplicantName = "John Doe", SSN = "", Amount = 10000 };
            _context.LoanApplications.Add(application);
            await _context.SaveChangesAsync();
            var handler = new ValidationHandler(_context, _validationLoggerMock.Object);

            // Act
            var result = await handler.HandleAsync(application);

            // Assert
            Assert.False(result.ContinueChain);
            Assert.Equal(LoanStatus.Rejected, result.UpdatedStatus);
        }

        [Fact]
        public async Task ValidationHandler_InvalidAmount_ReturnsReject()
        {
            // Arrange
            _context = new LoanDbContext(_options);
            var application = new LoanApplication { Id = Guid.NewGuid(), ApplicantName = "John Doe", SSN = "123456789", Amount = 0 };
            _context.LoanApplications.Add(application);
            await _context.SaveChangesAsync();
            var handler = new ValidationHandler(_context, _validationLoggerMock.Object);

            // Act
            var result = await handler.HandleAsync(application);

            // Assert
            Assert.False(result.ContinueChain);
            Assert.Equal(LoanStatus.Rejected, result.UpdatedStatus);
        }

        [Fact]
        public async Task CreditScoreHandler_HighScore_ReturnsContinue()
        {
            // Arrange
            _context = new LoanDbContext(_options);
            var application = new LoanApplication { Id = Guid.NewGuid(), ApplicantName = "John Doe", SSN = "123456789", Amount = 10000 };
            _creditScoreServiceMock.Setup(s => s.GetCreditScoreAsync("123456789", It.IsAny<CancellationToken>())).ReturnsAsync(800m);
            var handler = new CreditScoreHandler(_context, _creditScoreServiceMock.Object, _creditScoreLoggerMock.Object);

            // Act
            var result = await handler.HandleAsync(application);

            // Assert
            Assert.True(result.ContinueChain);
            Assert.Equal(800m, application.CreditScore);
        }

        [Fact]
        public async Task CreditScoreHandler_LowScore_ReturnsReject()
        {
            // Arrange
            _context = new LoanDbContext(_options);
            var application = new LoanApplication { Id = Guid.NewGuid(), ApplicantName = "John Doe", SSN = "123456789", Amount = 10000 };
            _context.LoanApplications.Add(application);
            await _context.SaveChangesAsync();
            _creditScoreServiceMock.Setup(s => s.GetCreditScoreAsync("123456789", It.IsAny<CancellationToken>())).ReturnsAsync(400m);
            var handler = new CreditScoreHandler(_context, _creditScoreServiceMock.Object, _creditScoreLoggerMock.Object);

            // Act
            var result = await handler.HandleAsync(application);

            // Assert
            Assert.False(result.ContinueChain);
            Assert.Equal(LoanStatus.Rejected, result.UpdatedStatus);
            Assert.Contains("too low", result.Reason);
        }

        [Fact]
        public async Task DuplicateCheckHandler_NoDuplicate_ReturnsContinue()
        {
            // Arrange
            _context = new LoanDbContext(_options);
            var application = new LoanApplication { Id = Guid.NewGuid(), ApplicantName = "John Doe", SSN = "123456789", Amount = 10000 };
            var handler = new DuplicateCheckHandler(_context, _duplicateLoggerMock.Object);

            // Act
            var result = await handler.HandleAsync(application);

            // Assert
            Assert.True(result.ContinueChain);
        }

        [Fact]
        public async Task DuplicateCheckHandler_DuplicateFound_ReturnsReject()
        {
            // Arrange
            _context = new LoanDbContext(_options);
            var existingApplication = new LoanApplication { Id = Guid.NewGuid(), ApplicantName = "Jane Doe", SSN = "123456789", Amount = 5000 };
            _context.LoanApplications.Add(existingApplication);
            await _context.SaveChangesAsync();

            var application = new LoanApplication { Id = Guid.NewGuid(), ApplicantName = "John Doe", SSN = "123456789", Amount = 10000 };
            _context.LoanApplications.Add(application);
            await _context.SaveChangesAsync();
            var handler = new DuplicateCheckHandler(_context, _duplicateLoggerMock.Object);

            // Act
            var result = await handler.HandleAsync(application);

            // Assert
            Assert.False(result.ContinueChain);
            Assert.Equal(LoanStatus.Rejected, result.UpdatedStatus);
            Assert.Contains("Duplicate", result.Reason);
        }

        [Fact]
        public async Task FraudCheckHandler_NoFraud_ReturnsContinue()
        {
            // Arrange
            _context = new LoanDbContext(_options);
            var application = new LoanApplication { Id = Guid.NewGuid(), ApplicantName = "John Doe", SSN = "123456789", Amount = 10000 };
            var handler = new FraudCheckHandler(_context, _fraudLoggerMock.Object);

            // Act
            var result = await handler.HandleAsync(application);

            // Assert
            Assert.True(result.ContinueChain);
        }

        [Fact]
        public async Task FraudCheckHandler_FraudDetected_ReturnsReject()
        {
            // Arrange
            _context = new LoanDbContext(_options);
            var application = new LoanApplication { Id = Guid.NewGuid(), ApplicantName = "John Doe", SSN = "000123456", Amount = 10000 };
            _context.LoanApplications.Add(application);
            await _context.SaveChangesAsync();
            var handler = new FraudCheckHandler(_context, _fraudLoggerMock.Object);

            // Act
            var result = await handler.HandleAsync(application);

            // Assert
            Assert.False(result.ContinueChain);
            Assert.Equal(LoanStatus.Rejected, result.UpdatedStatus);
            Assert.Contains("Fraud", result.Reason);
        }

        [Fact]
        public async Task IncomeVerificationHandler_SufficientIncome_ReturnsContinue()
        {
            // Arrange
            _context = new LoanDbContext(_options);
            var application = new LoanApplication { Id = Guid.NewGuid(), ApplicantName = "John Doe", SSN = "123456789", Amount = 10000, AnnualIncome = 150000 };
            var handler = new IncomeVerificationHandler(_context, _incomeLoggerMock.Object);

            // Act
            var result = await handler.HandleAsync(application);

            // Assert
            Assert.True(result.ContinueChain);
        }

        [Fact]
        public async Task IncomeVerificationHandler_InsufficientIncome_ReturnsReject()
        {
            // Arrange
            _context = new LoanDbContext(_options);
            var application = new LoanApplication { Id = Guid.NewGuid(), ApplicantName = "John Doe", SSN = "123456789", Amount = 100000, AnnualIncome = 50000 };
            _context.LoanApplications.Add(application);
            await _context.SaveChangesAsync();
            var handler = new IncomeVerificationHandler(_context, _incomeLoggerMock.Object);

            // Act
            var result = await handler.HandleAsync(application);

            // Assert
            Assert.False(result.ContinueChain);
            Assert.Equal(LoanStatus.Rejected, result.UpdatedStatus);
            Assert.Contains("income", result.Reason);
        }

        [Fact]
        public async Task UnderwritingHandler_HighScoreLowAmount_ReturnsApproved()
        {
            // Arrange
            _context = new LoanDbContext(_options);
            var application = new LoanApplication { Id = Guid.NewGuid(), ApplicantName = "John Doe", SSN = "123456789", Amount = 40000, CreditScore = 750 };
            _context.LoanApplications.Add(application);
            await _context.SaveChangesAsync();
            var handler = new UnderwritingHandler(_context, _underwritingLoggerMock.Object);

            // Act
            var result = await handler.HandleAsync(application);

            // Assert
            Assert.False(result.ContinueChain);
            Assert.Equal(LoanStatus.Approved, result.UpdatedStatus);
            Assert.Contains("Automated approval", result.Reason);
        }

        [Fact]
        public async Task UnderwritingHandler_LowScore_ReturnsUnderReview()
        {
            // Arrange
            _context = new LoanDbContext(_options);
            var application = new LoanApplication { Id = Guid.NewGuid(), ApplicantName = "John Doe", SSN = "123456789", Amount = 40000, CreditScore = 650 };
            _context.LoanApplications.Add(application);
            await _context.SaveChangesAsync();
            var handler = new UnderwritingHandler(_context, _underwritingLoggerMock.Object);

            // Act
            var result = await handler.HandleAsync(application);

            // Assert
            Assert.False(result.ContinueChain);
            Assert.Equal(LoanStatus.UnderReview, result.UpdatedStatus);
            Assert.Contains("manual underwriting", result.Reason);
        }
    }
}