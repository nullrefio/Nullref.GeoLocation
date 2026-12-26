namespace Nullref.Geolocation.LocationService.Tests;

public class ListExtensionsTests
{
    [Fact]
    public void Also_List_RunsActionAndReturnsSameInstance()
    {
        // Arrange
        var list = new List<int> { 1, 2 };
        var seen = 0;

        // Act
        var result = list.Also(x => seen = x.Count);

        // Assert
        Assert.Same(list, result);
        Assert.Equal(2, seen);
    }
}
