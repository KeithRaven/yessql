using System;
using System.Collections.Generic;
using YesSql.Sql;

namespace YesSql.Provider.Sqlite
{
    public sealed class SqliteDialect : BaseDialect
    {
        private static readonly Dictionary<DbTypeExtended, string> _columnTypes = new Dictionary<DbTypeExtended, string>
        {
            { DbTypeExtended.Binary, "BLOB" },
            { DbTypeExtended.Byte, "TINYINT" },
            { DbTypeExtended.Int16, "SMALLINT" },
            { DbTypeExtended.Int32, "INT" },
            { DbTypeExtended.Int64, "BIGINT" },
            { DbTypeExtended.SByte, "INTEGER" },
            { DbTypeExtended.UInt16, "INTEGER" },
            { DbTypeExtended.UInt32, "INTEGER" },
            { DbTypeExtended.UInt64, "INTEGER" },
            { DbTypeExtended.Currency, "NUMERIC" },
            { DbTypeExtended.Decimal, "NUMERIC" },
            { DbTypeExtended.Double, "DOUBLE" },
            { DbTypeExtended.Single, "DOUBLE" },
            { DbTypeExtended.VarNumeric, "NUMERIC" },
            { DbTypeExtended.AnsiString, "TEXT COLLATE NOCASE" },
            { DbTypeExtended.String, "TEXT COLLATE NOCASE" },
            { DbTypeExtended.AnsiStringFixedLength, "TEXT COLLATE NOCASE" },
            { DbTypeExtended.StringFixedLength, "TEXT COLLATE NOCASE" },
            { DbTypeExtended.Date, "DATE" },
            { DbTypeExtended.DateTime, "DATETIME" },
            { DbTypeExtended.DateTime2, "DATETIME" },
            { DbTypeExtended.DateTimeOffset, "TEXT" },
            { DbTypeExtended.Time, "TIME" },
            { DbTypeExtended.Boolean, "BOOL" },
            { DbTypeExtended.Guid, "UNIQUEIDENTIFIER" }
        };

        static SqliteDialect()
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
                { typeof(TimeSpan), DbTypeExtended.Time },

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
                { typeof(TimeSpan?), DbTypeExtended.Time }
            };
        }

        public SqliteDialect()
        {
            // Add type handlers for cross-type DateTime/DateTimeOffset compatibility
            // Convert DateTimeOffset to DateTime for consistent storage and comparison
            AddTypeHandler<DateTimeOffset, DateTime>(x => x.UtcDateTime);

            Methods.Add("second", new TemplateFunction("cast(strftime('%S', {0}) as int)"));
            Methods.Add("minute", new TemplateFunction("cast(strftime('%M', {0}) as int)"));
            Methods.Add("hour", new TemplateFunction("cast(strftime('%H', {0}) as int)"));
            Methods.Add("day", new TemplateFunction("cast(strftime('%d', {0}) as int)"));
            Methods.Add("month", new TemplateFunction("cast(strftime('%m', {0}) as int)"));
            Methods.Add("year", new TemplateFunction("cast(strftime('%Y', {0}) as int)"));
            Methods.Add("now", new TemplateFunction("DATETIME('now')"));
        }

        public override string Name => "Sqlite";

        public override string IdentityColumnString => "integer primary key autoincrement";
        public override string LegacyIdentityColumnString => "integer primary key autoincrement";
        public override string IdentitySelectString => "; select last_insert_rowid()";
        public override string IdentityLastId => "last_insert_rowid()";

        public override string RandomOrderByClause => "random()";

        public override byte DefaultDecimalPrecision => 19;

        public override byte DefaultDecimalScale => 5;

        public override string GetTypeName(DbTypeExtended dbType, int? length, byte? precision, byte? scale)
        {
            if (_columnTypes.TryGetValue(dbType, out var value))
            {
                return value;
            }

            throw new Exception("DbType not found for: " + dbType);
        }

        public override void Page(ISqlBuilder sqlBuilder, string offset, string limit)
        {
            sqlBuilder.ClearTrail();

            // If offset is defined without limit, use -1 as limit is mandatory on Sqlite
            if (offset != null && limit == null)
            {
                limit = "-1";
            }

            if (limit != null)
            {
                sqlBuilder.Trail(" LIMIT ");
                sqlBuilder.Trail(limit);
            }

            if (offset != null)
            {
                sqlBuilder.Trail(" OFFSET ");
                sqlBuilder.Trail(offset);
            }
        }

        public override string GetDropIndexString(string indexName, string tableName, string schema)
        {
            return "drop index if exists " + QuoteForColumnName(indexName);
        }

        public override string QuoteForColumnName(string columnName)
        {
            return "[" + columnName + "]";
        }

        public override string QuoteForTableName(string tableName, string schema)
        {
            return "[" + tableName + "]";
        }

        public override string QuoteForAliasName(string aliasName)
        {
            return aliasName;
        }

        public override bool SupportsIfExistsBeforeTableName => true;

        public override string GetCreateSchemaString(string schema)
        {
            return null;
        }

        public override IEnumerable<(string aggregate, string alias)> GetAggregateOrders(IList<string> select, IList<string> orderBy)
        {
            // Most databases (MySql, PostgreSql and SqlServer) require all ordered fields to be part of the select when GROUP BY (or DISTINCT) is used

            var result = new List<(string, string)>();

            var index = 1;

            for (var i = 0; i < orderBy.Count; i++)
            {
                var o = orderBy[i];
                var next = i + 1 < orderBy.Count ? orderBy[i + 1].Trim() : null;
                var trimmed = o.Trim();
                var alias = QuoteForAliasName("order_" + index++);

                // Each order segment can be a field name, or a punctuation, so we filter out the punctuations 
                if (trimmed != "," && trimmed != "DESC" && trimmed != "ASC")
                {
                    // Don't aggregate the order field in Sqlite
                    var aggregate = $"{o} AS {alias}";

                    if (next == "DESC" || next == "ASC")
                    {
                        alias += " " + next;
                    }

                    result.Add((aggregate, alias));
                }
            }

            return result;
        }
    }
}
