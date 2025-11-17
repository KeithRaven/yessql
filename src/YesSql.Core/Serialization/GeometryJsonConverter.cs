using NetTopologySuite.Geometries;
using NetTopologySuite.IO;
using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace YesSql.Serialization
{

    public class GeometryJsonConverter : JsonConverter<Geometry>
    {
        public static readonly GeometryJsonConverter Instance = new();

        private readonly GeoJsonReader _reader = new GeoJsonReader();
        private readonly GeoJsonWriter _writer = new GeoJsonWriter();


        public override bool CanConvert(Type typeToConvert)
        {
            return typeToConvert.IsAssignableTo(typeof(Geometry));
        }
        public override Geometry Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var geoJson = reader.GetString();
            if (string.IsNullOrEmpty(geoJson))
            {
                throw new JsonException("Invalid GeoJSON string.");
            }

            return _reader.Read<Geometry>(geoJson);
        }

        public override void Write(Utf8JsonWriter writer, Geometry value, JsonSerializerOptions options)
        {
            if (value == null)
            {
                writer.WriteNullValue();
            }
            else
            {
                var geoJson = _writer.Write(value);
                writer.WriteStringValue(geoJson);
            }
        }
    }

}
