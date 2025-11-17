using System;
using System.Collections.Generic;
using System.Globalization;
using YesSql.Sql;
using YesSql.Utils;

namespace YesSql.Provider.PostgreSql
{
    public sealed class PostgreSqlDialect : BaseDialect
    {
        private static readonly Dictionary<DbTypeExtended, string> _columnTypes = new Dictionary<DbTypeExtended, string>
        {
            {DbTypeExtended.Guid, "uuid"},
            {DbTypeExtended.Binary, "bytea"},
            {DbTypeExtended.Date, "date"},
            {DbTypeExtended.Time, "time"},
            {DbTypeExtended.DateTime, "timestamp" },
            {DbTypeExtended.DateTime2, "timestamp" },
            {DbTypeExtended.DateTimeOffset, "timestamptz" },
            {DbTypeExtended.Boolean, "boolean"},
            {DbTypeExtended.Byte, "int2"},
            {DbTypeExtended.SByte, "int2"},
            {DbTypeExtended.Decimal, "decimal({0}, {1})"},
            {DbTypeExtended.Single, "float4"},
            {DbTypeExtended.Double, "float8"},
            {DbTypeExtended.Int16, "int2"},
            {DbTypeExtended.Int32, "int4"},
            {DbTypeExtended.Int64, "int8"},
            {DbTypeExtended.UInt16, "int2"},
            {DbTypeExtended.UInt32, "int4"},
            {DbTypeExtended.UInt64, "int8"},
            {DbTypeExtended.AnsiStringFixedLength, "char(1)"},
            {DbTypeExtended.AnsiString, "varchar(255)"},
            {DbTypeExtended.StringFixedLength, "char(1)"},
            {DbTypeExtended.String, "varchar(255)"},
            {DbTypeExtended.Currency, "decimal(16,4)"}
        };

        static PostgreSqlDialect()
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
                { typeof(TimeSpan), DbTypeExtended.Int64 }, // stored as ticks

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
                { typeof(TimeSpan?), DbTypeExtended.Int64 }
            };
        }

        public PostgreSqlDialect()
        {
            AddTypeHandler<TimeSpan, long>(x => x.Ticks);

            // DateTimes needs to be stored as Utc in timesstamp fields since npgsql 6.0.
            // Can represents a Date & Time without TZ. Utc is forced by keeps the original date and time values.
            AddTypeHandler<DateTime, DateTime>(x => x.Kind != DateTimeKind.Utc ? new DateTime(x.Ticks, DateTimeKind.Utc) : x);

            // DateTimeOffset are stored as Utc DateTimes in timesstamptz fields
            // Represents a moment in time
            AddTypeHandler<DateTimeOffset, DateTime>(x => x.UtcDateTime);

            Methods.Add("second", new TemplateFunction("extract(second from {0})"));
            Methods.Add("minute", new TemplateFunction("extract(minute from {0})"));
            Methods.Add("hour", new TemplateFunction("extract(hour from {0})"));
            Methods.Add("day", new TemplateFunction("extract(day from {0})"));
            Methods.Add("month", new TemplateFunction("extract(month from {0})"));
            Methods.Add("year", new TemplateFunction("extract(year from {0})"));
            Methods.Add("now", new TemplateFunction("now() at time zone 'utc'"));
        }

        public override string Name => "PostgreSql";
        public override string InOperator(string values) => " = any(array[" + values + "])";
        public override string NotInOperator(string values) => " <> all(array[" + values + "])";
        public override string IdentitySelectString => "RETURNING";
        public override string IdentityLastId => $"lastval()";
        public override string IdentityColumnString => "BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY";
        public override string LegacyIdentityColumnString => "INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY";
        public override string RandomOrderByClause => "random()";
        public override bool SupportsIfExistsBeforeTableName => true;
        public override bool PrefixIndex => true;
        public override string GetTypeName(DbTypeExtended dbType, int? length, byte? precision, byte? scale)
        {
            if (length.HasValue)
            {
                if (length.Value > 4000)
                {
                    if (dbType == DbTypeExtended.String)
                    {
                        return "text";
                    }

                    if (dbType == DbTypeExtended.AnsiString)
                    {
                        return "text";
                    }
                }
                else
                {
                    if (dbType == DbTypeExtended.String)
                    {
                        return "varchar(" + length + ")";
                    }

                    if (dbType == DbTypeExtended.AnsiString)
                    {
                        return "varchar(" + length + ")";
                    }
                }
            }

            if (_columnTypes.TryGetValue(dbType, out string value))
            {
                if (dbType == DbTypeExtended.Decimal)
                {
                    value = string.Format(value, precision ?? DefaultDecimalPrecision, scale ?? DefaultDecimalScale);
                }

                return value;
            }

            throw new Exception("DbType not found for: " + dbType);
        }

        public override string FormatKeyName(string name)
        {
            // https://www.postgresql.org/docs/current/sql-syntax-lexical.html#SQL-SYNTAX-IDENTIFIERS
            // Postgres limits identifiers to NAMEDATALEN-1 char, where NAMEDATALEN is 64.
            if (name.Length >= 63)
            {
                return HashHelper.HashName("FK_", name);
            }

            return name;
        }

        public override string FormatIndexName(string name)
        {
            // https://www.postgresql.org/docs/current/sql-syntax-lexical.html#SQL-SYNTAX-IDENTIFIERS
            // Postgres limits identifiers to NAMEDATALEN-1 char, where NAMEDATALEN is 64.
            if (name.Length >= 63)
            {
                return HashHelper.HashName("IDX_FK_", name);
            }

            return name;
        }
        public override string GetDropForeignKeyConstraintString(string name)
        {
            return " drop foreign key " + name;
        }

        public override string DefaultValuesInsert => "DEFAULT VALUES";

        public override void Page(ISqlBuilder sqlBuilder, string offset, string limit)
        {
            sqlBuilder.Trail(" limit ");

            if (offset != null && limit == null)
            {
                sqlBuilder.Trail(" all");
            }

            if (limit != null)
            {
                sqlBuilder.Trail(limit);
            }

            if (offset != null)
            {
                sqlBuilder.Trail(" offset ");
                sqlBuilder.Trail(offset);
            }
        }

        public override string GetDropIndexString(string indexName, string tableName, string schema)
        {
            return "drop index if exists " + QuoteForColumnName(indexName);
        }

        public override string QuoteForColumnName(string columnName)
        {
            return QuoteString + columnName + QuoteString;
        }

        public override string QuoteForTableName(string tableName, string schema)
        {
            return string.IsNullOrEmpty(schema)
                ? $"{QuoteString}{tableName}{QuoteString}"
                : $"{QuoteString}{schema}{QuoteString}.{QuoteString}{tableName}{QuoteString}"
                ;
        }

        public override string QuoteForAliasName(string aliasName)
        {
            return QuoteString + aliasName + QuoteString;
        }

        public override string CascadeConstraintsString => " cascade ";

        public override byte DefaultDecimalPrecision => 19;

        public override byte DefaultDecimalScale => 5;

        public override string GetSqlValue(object value)
        {
            if (value == null)
            {
                return "null";
            }

            var type = value.GetType();

            if (type == typeof(TimeSpan))
            {
                return ((TimeSpan)value).Ticks.ToString(CultureInfo.InvariantCulture);
            }

            if (type == typeof(DateTimeOffset))
            {
                return base.GetSqlValue(((DateTimeOffset)value).UtcDateTime);
            }

            switch (Convert.GetTypeCode(value))
            {
                case TypeCode.Boolean:
                    return (bool)value ? "TRUE" : "FALSE";
                default:
                    return base.GetSqlValue(value);
            }
        }

        public override string GetCreateSchemaString(string schema)
        {
            return $"CREATE SCHEMA IF NOT EXISTS {QuoteForColumnName(schema)}";
        }
    }
}
