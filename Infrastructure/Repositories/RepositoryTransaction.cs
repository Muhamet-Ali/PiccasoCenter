using Microsoft.EntityFrameworkCore.Storage;
using System.Data;
using System.Data.Common;

namespace Infrastructure.Repositories
{
    // ADO sözleşmesi korunurken EF'nin CurrentTransaction kaydı da temizlenir.
    internal sealed class RepositoryTransaction : DbTransaction
    {
        private readonly IDbContextTransaction _transaction;
        public RepositoryTransaction(IDbContextTransaction transaction) { _transaction = transaction; }
        public override IsolationLevel IsolationLevel => _transaction.GetDbTransaction().IsolationLevel;
        protected override DbConnection? DbConnection => _transaction.GetDbTransaction().Connection;
        public override void Commit() => _transaction.Commit();
        public override void Rollback() => _transaction.Rollback();
        public override Task CommitAsync(CancellationToken cancellationToken = default) => _transaction.CommitAsync(cancellationToken);
        public override Task RollbackAsync(CancellationToken cancellationToken = default) => _transaction.RollbackAsync(cancellationToken);
        protected override void Dispose(bool disposing) { if (disposing) _transaction.Dispose(); base.Dispose(disposing); }
        public override ValueTask DisposeAsync() => _transaction.DisposeAsync();
    }
}
