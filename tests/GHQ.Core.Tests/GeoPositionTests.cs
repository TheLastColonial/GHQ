using GHQ.Core.Game;

namespace GHQ.Core.Tests;

public class GeoPositionTests
{
    [Theory]
    [InlineData(91, 0)]
    [InlineData(-91, 0)]
    [InlineData(0, 181)]
    [InlineData(0, -181)]
    [InlineData(double.NaN, 0)]
    public void Rejects_out_of_range_coordinates(double lat, double lng)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new GeoPosition(lat, lng));
    }

    [Fact]
    public void Accepts_valid_coordinates()
    {
        var p = new GeoPosition(50.55, 9.68);
        Assert.Equal(50.55, p.Latitude);
        Assert.Equal(9.68, p.Longitude);
    }
}
