using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using SM.Application.Services;
using SM.Domain.Entities;
using SM.Infrastructure.Persistence;
using Xunit;

namespace SM.Application.Tests;

public class ArchitectureTests
{
    private static XElement Project(string project)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "VenueBooking.slnx")))
            dir = dir.Parent;
        Assert.NotNull(dir);
        return XElement.Load(Path.Combine(dir.FullName, "src", project, project + ".csproj"));
    }

    [Fact]
    public void Domain_HasNoExternalPackagesOrProjects()
    {
        var project = Project("SM.Domain");
        Assert.Empty(project.Descendants().Where(e => e.Name.LocalName is
            "ProjectReference" or "PackageReference" or "FrameworkReference" or "Reference"));
        Assert.All(typeof(VenueSlot).Assembly.GetReferencedAssemblies(),
            a => Assert.StartsWith("System.", a.Name));
    }

    [Fact]
    public void Application_OnlyReferencesDomain_AndNotEntityFramework()
    {
        var project = Project("SM.Application");
        var reference = Assert.Single(project.Descendants("ProjectReference"));
        var relative = reference.Attribute("Include")!.Value.Replace('\\', '/');
        Assert.Equal("../SM.Domain/SM.Domain.csproj", relative);
        Assert.DoesNotContain(project.Descendants().Attributes("Include"),
            a => a.Value.Contains("EntityFramework", StringComparison.OrdinalIgnoreCase));
        Assert.All(typeof(ReservationService).Assembly.GetReferencedAssemblies(),
            a => Assert.True(a.Name == "SM.Domain" || a.Name!.StartsWith("System.", StringComparison.Ordinal), a.Name));
    }

    [Fact]
    public void SqlServer_MapsRosterToJson_AndTranslatesMembershipWithoutOpeningDatabase()
    {
        // GenerateCreateScript / ToQueryString only inspect the model and SQL translator.
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=ModelCheck;Integrated Security=True")
            .Options;
        using var db = new ApplicationDbContext(options);
        var ddl = db.Database.GenerateCreateScript();
        Assert.Contains("[Participants] nvarchar(max)", ddl);
        Assert.DoesNotContain("CREATE TABLE [Participant", ddl);
        var sql = db.Reservations.Where(r => r.Participants.Any(p => p.UserId == "c")).ToQueryString();
        Assert.Contains("OPENJSON", sql);
        Assert.Contains("Participants", sql);
        Assert.Contains("userId", sql);
    }
}
