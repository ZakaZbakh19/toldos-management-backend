using Microsoft.EntityFrameworkCore;
using ModularBackend.Domain.Entities;
using ModularBackend.Infrastructure.Persistence;

namespace ModularBackEnd.Test.Infrastructure
{
    public class ApplicationDbContextModelTests
    {
        [Fact]
        public void Model_CanBeBuilt_WithSqlServerProvider()
        {
            // Building the model opens no connection. It checks the EF Core configuration.
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlServer("Server=unused")
                .Options;
            using var context = new ApplicationDbContext(options);

            Assert.NotNull(context.Model.FindEntityType(typeof(Customer)));
        }
    }
}
