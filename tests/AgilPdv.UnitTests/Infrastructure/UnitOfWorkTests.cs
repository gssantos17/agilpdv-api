using System.Data;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Infrastructure.Database;
using Moq;

namespace AgilPdv.UnitTests.Infrastructure;

public class UnitOfWorkTests
{
    [Fact]
    public void BeginTransaction_OpensConnectionAndReturnsTransaction()
    {
        var (unitOfWork, connection, transaction) = CreateUnitOfWork();

        var result = unitOfWork.BeginTransaction();

        Assert.IsAssignableFrom<ITransactionContext>(result);
        Assert.IsNotAssignableFrom<IDbTransaction>(result);
        connection.Verify(item => item.Open(), Times.Once);
        connection.Verify(item => item.BeginTransaction(), Times.Once);

        unitOfWork.Dispose();
    }

    [Fact]
    public void Commit_DelegatesToTransaction()
    {
        var (unitOfWork, _, transaction) = CreateUnitOfWork();
        unitOfWork.BeginTransaction();

        unitOfWork.Commit();

        transaction.Verify(item => item.Commit(), Times.Once);
        unitOfWork.Dispose();
    }

    [Fact]
    public void Rollback_DelegatesToTransaction()
    {
        var (unitOfWork, _, transaction) = CreateUnitOfWork();
        unitOfWork.BeginTransaction();

        unitOfWork.Rollback();

        transaction.Verify(item => item.Rollback(), Times.Once);
        unitOfWork.Dispose();
    }

    private static (
        UnitOfWork UnitOfWork,
        Mock<IDbConnection> Connection,
        Mock<IDbTransaction> Transaction) CreateUnitOfWork()
    {
        var connectionFactory = new Mock<IDbConnectionFactory>();
        var connection = new Mock<IDbConnection>();
        var transaction = new Mock<IDbTransaction>();

        connectionFactory
            .Setup(factory => factory.CriarConexao())
            .Returns(connection.Object);
        connection
            .Setup(item => item.BeginTransaction())
            .Returns(transaction.Object);

        return (
            new UnitOfWork(connectionFactory.Object),
            connection,
            transaction);
    }
}
