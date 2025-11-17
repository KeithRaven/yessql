using NetTopologySuite.Geometries;

namespace YesSql.Tests.Models
{
    public class Place
    {
        public string Name { get; set; }
        public Point Point { get; set; }
    }
}
