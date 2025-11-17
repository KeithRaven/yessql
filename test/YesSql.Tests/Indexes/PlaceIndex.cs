using NetTopologySuite.Geometries;
using YesSql.Indexes;
using YesSql.Tests.Models;

namespace YesSql.Tests.Indexes
{
    public class PlaceIndex : MapIndex
    {
        public string Name { get; set; }
        public Point Point { get; set; }
    }

    public class PlaceIndexProvider : IndexProvider<Place>
    {
        public override void Describe(DescribeContext<Place> context)
        {
            context
                .For<PlaceIndex>()
                .Map(place => new PlaceIndex
                {
                    Name = place.Name,
                    Point = place.Point
                });
        }
    }
}
