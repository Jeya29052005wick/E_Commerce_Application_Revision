using Microsoft.EntityFrameworkCore;
using E_Commerce_Application_Revision.Data;
using Xunit;

namespace E_Commerce_Application_Revision.Tests
{
    public class ApplicationDbContextTests
    {
        [Fact]
        public async Task CanConnectToDatabase()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlServer(
                    "Server=localhost\\SQLEXPRESS;Database=EcommerceDb;Trusted_Connection=True;TrustServerCertificate=True;")
                .Options;

            using var context = new ApplicationDbContext(options);

            var canConnect = await context.Database.CanConnectAsync();

            Assert.True(canConnect);
        }
    }
}