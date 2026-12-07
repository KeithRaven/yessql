using NetTopologySuite.Geometries;
using NetTopologySuite.IO;
using System;
using System.Collections.Generic;
using System.Globalization;
using YesSql.Sql;

namespace YesSql.Provider.SqlServer
{
    public class SqlServerDialect : BaseDialect
    {
        private static readonly Dictionary<DbTypeExtended, string> _columnTypes = new()
        {
            {DbTypeExtended.Guid, "UNIQUEIDENTIFIER"},
            {DbTypeExtended.Binary, "VARBINARY(8000)"},
            {DbTypeExtended.Time, "DATETIME"},
            {DbTypeExtended.Date, "DATETIME"},
            {DbTypeExtended.DateTime, "DATETIME" },
            {DbTypeExtended.DateTime2, "DATETIME2" },
            {DbTypeExtended.DateTimeOffset, "DATETIMEOFFSET" },
            {DbTypeExtended.Boolean, "BIT"},
            {DbTypeExtended.Byte, "TINYINT"},
            {DbTypeExtended.SByte, "SMALLINT"},
            {DbTypeExtended.Currency, "MONEY"},
            {DbTypeExtended.Decimal, "DECIMAL({0},{1})"},
            {DbTypeExtended.Double, "FLOAT(53)"},
            {DbTypeExtended.Int16, "SMALLINT"},
            {DbTypeExtended.UInt16, "SMALLINT"},
            {DbTypeExtended.Int32, "INT"},
            {DbTypeExtended.UInt32, "BIGINT"},
            {DbTypeExtended.Int64, "BIGINT"},
            {DbTypeExtended.UInt64, "NUMERIC(20)"},
            {DbTypeExtended.Single, "REAL"},
            {DbTypeExtended.AnsiStringFixedLength, "CHAR(1)"},
            {DbTypeExtended.AnsiString, "VARCHAR(255)"},
            {DbTypeExtended.StringFixedLength, "NCHAR(1)"},
            {DbTypeExtended.String, "NVARCHAR(255)"},
            {DbTypeExtended.Geography, "GEOGRAPHY"}
        };

        static SqlServerDialect()
        {
            _propertyTypes = new Dictionary<Type, DbTypeExtended>()
            {
                { typeof(object), DbTypeExtended.Binary },
                { typeof(byte[]), DbTypeExtended.Binary },
                { typeof(string), DbTypeExtended.String },
                { typeof(char), DbTypeExtended.StringFixedLength },
                { typeof(bool), DbTypeExtended.Boolean },
                { typeof(byte), DbTypeExtended.Byte },
                { typeof(sbyte), DbTypeExtended.SByte }, // not supported
                { typeof(short), DbTypeExtended.Int16 },
                { typeof(ushort), DbTypeExtended.UInt16 }, // not supported
                { typeof(int), DbTypeExtended.Int32 },
                { typeof(uint), DbTypeExtended.UInt32 },
                { typeof(long), DbTypeExtended.Int64 },
                { typeof(ulong), DbTypeExtended.UInt64 },
                { typeof(float), DbTypeExtended.Single },
                { typeof(double), DbTypeExtended.Double },
                { typeof(decimal), DbTypeExtended.Decimal },
                { typeof(DateTime), DbTypeExtended.DateTime },
                { typeof(DateTimeOffset), DbTypeExtended.DateTimeOffset },
                { typeof(Guid), DbTypeExtended.Guid },
                { typeof(TimeSpan), DbTypeExtended.Int64 },
                { typeof(NetTopologySuite.Geometries.Point), DbTypeExtended.Geography },
                { typeof(NetTopologySuite.Geometries.Polygon), DbTypeExtended.Geography },


                // Nullable types to prevent extra reflection on common ones
                { typeof(char?), DbTypeExtended.StringFixedLength },
                { typeof(bool?), DbTypeExtended.Boolean },
                { typeof(byte?), DbTypeExtended.Byte },
                { typeof(sbyte?), DbTypeExtended.Int16 },
                { typeof(short?), DbTypeExtended.Int16 },
                { typeof(ushort?), DbTypeExtended.UInt16 },
                { typeof(int?), DbTypeExtended.Int32 },
                { typeof(uint?), DbTypeExtended.UInt32 },
                { typeof(long?), DbTypeExtended.Int64 },
                { typeof(ulong?), DbTypeExtended.UInt64 },
                { typeof(float?), DbTypeExtended.Single },
                { typeof(double?), DbTypeExtended.Double },
                { typeof(decimal?), DbTypeExtended.Decimal },
                { typeof(DateTime?), DbTypeExtended.DateTime },
                { typeof(DateTimeOffset?), DbTypeExtended.DateTimeOffset },
                { typeof(Guid?), DbTypeExtended.Guid },
                { typeof(TimeSpan?), DbTypeExtended.Int64 } // Mapping TimeSpan to Ticks
            };
        }

        public SqlServerDialect()
        {
            AddTypeHandler<TimeSpan, long>(x => x.Ticks);

            Methods.Add("second", new TemplateFunction("datepart(second, {0})"));
            Methods.Add("minute", new TemplateFunction("datepart(minute, {0})"));
            Methods.Add("hour", new TemplateFunction("datepart(hour, {0})"));
            Methods.Add("now", new TemplateFunction("getUtcDate()"));

            AddTypeHandler<Point, string>(x => new WKTWriter().Write(x));
            AddTypeHandler<Polygon, string>(x => new WKTWriter().Write(x));
            // These are not necessary since SQL Server 2008 
            //Methods.Add("day", new TemplateFunction("datepart(day, {0})"));
            //Methods.Add("month", new TemplateFunction("datepart(month, {0})"));
            //Methods.Add("year", new TemplateFunction("datepart(year, {0})"));
        }

        public override string Name => "SqlServer";
        public override string IdentityColumnString => "[BIGINT] IDENTITY(1,1) primary key";
        public override string LegacyIdentityColumnString => "[INT] IDENTITY(1,1) primary key";
        public override string IdentitySelectString => "; select SCOPE_IDENTITY()";
        public override string IdentityLastId => "SCOPE_IDENTITY()";
        public override string RandomOrderByClause => "newid()";
        public override byte DefaultDecimalPrecision => 19;
        public override byte DefaultDecimalScale => 5;

        public override string GetTypeName(DbTypeExtended dbType, int? length, byte? precision, byte? scale)
        {
            if (length.HasValue)
            {
                if (length.Value > 4000)
                {
                    if (dbType == DbTypeExtended.String)
                    {
                        return "NVARCHAR(max)";
                    }

                    if (dbType == DbTypeExtended.AnsiString || dbType == DbTypeExtended.AnsiStringFixedLength)
                    {
                        return "VARCHAR(max)";
                    }

                    if (dbType == DbTypeExtended.Binary)
                    {
                        return "VARBINARY(max)";
                    }
                }
                else
                {
                    if (dbType == DbTypeExtended.String)
                    {
                        return $"NVARCHAR({length})";
                    }

                    if (dbType == DbTypeExtended.AnsiString)
                    {
                        return $"VARCHAR({length})";
                    }

                    if (dbType == DbTypeExtended.StringFixedLength)
                    {
                        return $"NCHAR({length})";
                    }

                    if (dbType == DbTypeExtended.AnsiStringFixedLength)
                    {
                        return $"CHAR({length})";
                    }

                    if (dbType == DbTypeExtended.Binary)
                    {
                        return $"VARBINARY({length})";
                    }
                }
            }

            if (_columnTypes.TryGetValue(dbType, out var value))
            {
                if (dbType == DbTypeExtended.Decimal)
                {
                    value = string.Format(value, precision ?? DefaultDecimalPrecision, scale ?? DefaultDecimalScale);
                }

                return value;
            }

            throw new Exception("DbType not found for: " + dbType);
        }

        public override void Page(ISqlBuilder sqlBuilder, string offset, string limit)
        {
            if (offset != null)
            {
                sqlBuilder.Trail(" OFFSET ");
                sqlBuilder.Trail(offset);
                sqlBuilder.Trail(" ROWS");

                if (limit != null)
                {
                    sqlBuilder.Trail(" FETCH NEXT ");
                    sqlBuilder.Trail(limit);
                    sqlBuilder.Trail(" ROWS ONLY");
                }
            }
            else if (limit != null)
            {
                // Insert LIMIT clause after the select with brackets for parameters
                sqlBuilder.InsertSelector(" ");
                sqlBuilder.InsertSelector("(" + limit + ")");
                sqlBuilder.InsertSelector("TOP ");
            }
        }

        public override string GetDropIndexString(string indexName, string tableName, string schema)
        {
            return "drop index if exists " + QuoteForColumnName(indexName) + " on " + QuoteForTableName(tableName, schema);
        }

        public override string QuoteForColumnName(string columnName)
        {
            return "[" + columnName + "]";
        }

        public override string QuoteForTableName(string tableName, string schema)
        {
            return string.IsNullOrEmpty(schema)
                ? $"[{tableName}]"
                : $"[{schema}].[{tableName}]"
                ;
        }

        public override string QuoteForAliasName(string aliasName)
        {
            return "[" + aliasName + "]";
        }

        public override void Concat(IStringBuilder builder, params Action<IStringBuilder>[] generators)
        {
            builder.Append("(");

            for (var i = 0; i < generators.Length; i++)
            {
                if (i > 0)
                {
                    builder.Append(" + ");
                }

                generators[i](builder);
            }

            builder.Append(")");
        }

        protected override string Quote(string value)
        {
            return "N" + SingleQuoteString + value.Replace(SingleQuoteString, DoubleSingleQuoteString) + SingleQuoteString;
        }

        public override string GetSqlValue(object value)
        {
            if (value == null)
            {
                return "null";
            }

            if (value is TimeSpan timeSpan)
            {
                return timeSpan.Ticks.ToString(CultureInfo.InvariantCulture);
            }

            return base.GetSqlValue(value);
        }

        public override bool SupportsIfExistsBeforeTableName => true;

        public override int MaxParametersPerCommand => 2098;

        public override string GetCreateSchemaString(string schema)
        {
            return $"IF NOT EXISTS ( SELECT * FROM sys.schemas WHERE name = N'{schema}' ) EXEC('CREATE SCHEMA [{schema}]');";
        }
    }
}
