using Xunit;

namespace RapidClustering.Tests;

public class OutlierScoresTests
{
    private const double Precision = 1e-9;

    [Fact]
    public void ComparesTheDistanceOfAnItemWithTheDensestPartOfItsGroup()
    {
        double[] values = [50, 51, 52, 53, 1000, 10, 11, 12, 13];

        var scores = Hdbscan.Cluster(values, 3, Gap).OutlierScores;

        Assert.Equal(1 - (2.0 / 948), scores[4], Precision);
        Assert.All(scores.Where((_, item) => item != 4), score => Assert.Equal(0, score));
    }

    [Fact]
    public void ComparesAnItemWithTheGroupNextToItOnly()
    {
        double[] dense = [0, 1, 2, 3, 4, 10];
        double[] sparse = [1000, 1010, 1020, 1030, 1040, 1055];

        var scores = Hdbscan.Cluster(dense.Concat(sparse), 3, Gap, new HdbscanOptions { MinSamples = 2 }).OutlierScores;

        Assert.Equal(1 - (1.0 / 6), scores[5], Precision);
        Assert.Equal(1 - (10.0 / 15), scores[11], Precision);
    }

    [Fact]
    public void GivesAScoreToTheItemsOfAClusterToo()
    {
        var result = Hdbscan.Cluster(RandomVectors.Create(1, 600, 2, 5), 10);

        var scoresInsideClusters = result.OutlierScores.Where((_, item) => result.Assignments[item] >= 0).ToArray();
        Assert.Contains(scoresInsideClusters, score => score > 0.3);
        Assert.Contains(scoresInsideClusters, score => score == 0);
        Assert.All(result.OutlierScores, score => Assert.InRange(score, 0, 1));
    }

    [Fact]
    public void GivesTheHighestScoresToTheItemsAddedFarFromTheGroups()
    {
        float[][] vectors = [[500, 500], .. RandomVectors.Create(2, 600, 2, 5), [-400, 90], [50, 900]];

        var scores = Hdbscan.Cluster(vectors, 10).OutlierScores;

        var highest = scores.Index().OrderByDescending(score => score.Item).Take(3).Select(score => score.Index);
        Assert.Equal([0, 601, 602], highest.Order());
    }

    [Fact]
    public void DoesNotDependOnTheOrderOfTheItems()
    {
        var vectors = RandomVectors.CreateOnGrid(7, 800, 2, 6);
        var order = Enumerable.Range(0, vectors.Length).ToArray();
        new Random(1).Shuffle(order);

        var scores = Hdbscan.Cluster(vectors, 8).OutlierScores;
        var scoresAfterShuffle = Hdbscan.Cluster(order.Select(item => vectors[item]), 8).OutlierScores;

        Assert.Equal(order.Select(item => scores[item]), scoresAfterShuffle);
    }

    [Fact]
    public void GivesTheLargestScoreToAnItemNextToEqualItems()
    {
        double[] values = [5, 5, 5, 5, 90, 90, 90, 90, 7];

        var scores = Hdbscan.Cluster(values, 3, Gap).OutlierScores;

        Assert.Equal([0, 0, 0, 0, 0, 0, 0, 0, 1], scores);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(30)]
    public void GivesZeroWhenNoItemDiffersOrThereAreTooFew(int itemCount)
    {
        var scores = Hdbscan.Cluster(new double[itemCount], 5, Gap).OutlierScores;

        Assert.Equal(new double[itemCount], scores);
    }

    private static double Gap(double a, double b) => Math.Abs(a - b);
}
