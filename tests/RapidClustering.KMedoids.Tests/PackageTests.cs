using System.Reflection;
using Xunit;

namespace RapidClustering.Tests;

public class PackageTests
{
    [Fact]
    public void KMedoidsAssemblyLoads()
    {
        var assembly = Assembly.Load("RapidClustering.KMedoids");

        Assert.Equal("RapidClustering.KMedoids", assembly.GetName().Name);
    }
}
