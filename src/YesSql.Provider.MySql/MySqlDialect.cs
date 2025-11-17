using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using YesSql.Sql;
using YesSql.Utils;

namespace YesSql.Provider.MySql
{
    public sealed class MySqlDialect : BaseDialect
    {
        private static readonly Dictionary<DbTypeExtended, string> _columnTypes = new Dictionary<DbTypeExtended, string>
        {
            {DbTypeExtended.Guid, "char(36)"},
            {DbTypeExtended.Binary, "varbinary(8000)"},
            {DbTypeExtended.Time, "time"},
            {DbTypeExtended.Date, "datetime"},
            {DbTypeExtended.DateTime, "datetime" },
            {DbTypeExtended.DateTime2, "datetime" },
            {DbTypeExtended.DateTimeOffset, "varchar(255)" },
            {DbTypeExtended.Boolean, "bit"},
            {DbTypeExtended.Byte, "tinyint unsigned"},
            {DbTypeExtended.SByte, "tinyint unsigned"},
            {DbTypeExtended.Decimal, "decimal({0}, {1})"},
            {DbTypeExtended.Double, "double"},
            {DbTypeExtended.Single, "float"},
            {DbTypeExtended.Int16, "smallint"},
            {DbTypeExtended.UInt16, "smallint unsigned"},
            {DbTypeExtended.Int32, "int"},
            {DbTypeExtended.UInt32, "int unsigned"},
            {DbTypeExtended.Int64, "bigint"},
            {DbTypeExtended.UInt64, "bigint unsigned"},
            {DbTypeExtended.AnsiStringFixedLength, "char"},
            {DbTypeExtended.AnsiString, "varchar(127)"},
            {DbTypeExtended.StringFixedLength, "char"},
            {DbTypeExtended.String, "varchar(255)"},
        };

        static MySqlDialect()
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

        public MySqlDialect()
        {
            AddTypeHandler<TimeSpan, long>(x => x.Ticks);
            AddTypeHandler<DateTimeOffset, string>(x => x.ToString("O"));
            Methods.Add("now", new TemplateFunction("UTC_TIMESTAMP()"));
        }

        public override string Name => "MySql";
        public override string IdentitySelectString => "; select LAST_INSERT_ID()";
        public override string IdentityLastId => "LAST_INSERT_ID()";
        public override string IdentityColumnString => "bigint AUTO_INCREMENT primary key";
        public override string LegacyIdentityColumnString => "int AUTO_INCREMENT primary key";
        public override string RandomOrderByClause => "rand()";
        public override bool SupportsIfExistsBeforeTableName => true;

        public override string GetTypeName(DbTypeExtended dbType, int? length, byte? precision, byte? scale)
        {
            if (length.HasValue)
            {
                if (dbType == DbTypeExtended.Binary)
                {
                    if (length < 256)
                    {
                        return "TINYBLOB";
                    }

                    if (length < 65536)
                    {
                        return "BLOB";
                    }

                    if (length < 16777216)
                    {
                        return "MEDIUMBLOB";
                    }

                    return "LONGBLOB";
                }

                if (length.Value > 4000)
                {
                    if (dbType == DbTypeExtended.String)
                    {
                        // Mysql uses up to 4 bytes per Unicode char depends on Encoding, so 65536/4 and 16MB/4 make sense
                        return length.Value >= 16384 ?
                            length.Value >= 4194304 ? "LONGTEXT" : "MEDIUMTEXT" : "TEXT";
                    }

                    if (dbType == DbTypeExtended.AnsiString)
                    {
                        // Mysql uses up to 4 bytes per Unicode char depends on Encoding, so 65536/4 and 16MB/4 make sense
                        return length.Value >= 16384 ?
                            length.Value >= 4194304 ? "LONGTEXT" : "MEDIUMTEXT" : "TEXT";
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
            // https://dev.mysql.com/doc/refman/8.0/en/identifier-length.html
            // MySql limits identifiers to 64 char.
            if (name.Length >= 64)
            {
                return HashHelper.HashName("FK_", name);
            }

            return name;
        }

        public override string FormatIndexName(string name)
        {
            // https://dev.mysql.com/doc/refman/8.0/en/identifier-length.html
            // MySql limits identifiers to 64 char.
            if (name.Length >= 64)
            {
                return HashHelper.HashName("IDX_FK_", name);
            }

            return name;
        }

        public override string GetDropForeignKeyConstraintString(string name)
        {
            return " drop foreign key " + FormatKeyName(name);
        }

        public override string GetAddForeignKeyConstraintString(string name, string[] srcColumns, string destQuotedTable, string[] destColumns, bool primaryKey)
        {
            var sql = base.GetAddForeignKeyConstraintString(name, srcColumns, destQuotedTable, destColumns, primaryKey);

            var res = new StringBuilder(sql);

            res.Append(" on delete cascade ")
                .Append(" on update cascade ");

            return res.ToString();
        }

        public override string DefaultValuesInsert => "VALUES()";

        public override byte DefaultDecimalPrecision => 65;

        public override byte DefaultDecimalScale => 30;

        public override void Page(ISqlBuilder sqlBuilder, string offset, string limit)
        {
            if (offset != null && limit == null)
            {
                limit = "-1";
            }

            if (limit != null)
            {
                sqlBuilder.Trail(" LIMIT ");

                // c.f. https://stackoverflow.com/questions/255517/mysql-offset-infinite-rows
                sqlBuilder.Trail(limit == "-1" ? "18446744073709551610" : limit);

                if (offset != null)
                {
                    sqlBuilder.Trail(" OFFSET ");
                    sqlBuilder.Trail(offset);
                }
            }
        }

        public override string GetDropIndexString(string indexName, string tableName, string schema)
        {
            // This is dependent on version of MySql < v10.1.4 does not support IF EXISTS
            return "drop index " + QuoteForColumnName(indexName) + " on " + QuoteForTableName(tableName, schema);
        }

        public override string QuoteForColumnName(string columnName)
        {
            return "`" + columnName + "`";
        }

        public override string QuoteForTableName(string tableName, string schema)
        {
            return "`" + tableName + "`";
        }

        public override string QuoteForAliasName(string aliasName)
        {
            return "`" + aliasName + "`";
        }

        public override void Concat(IStringBuilder builder, params Action<IStringBuilder>[] generators)
        {
            builder.Append("concat(");

            for (var i = 0; i < generators.Length; i++)
            {
                if (i > 0)
                {
                    builder.Append(", ");
                }

                generators[i](builder);
            }

            builder.Append(")");
        }

        public override string GetSqlValue(object value)
        {
            if (value == null)
            {
                return "null";
            }

            if (value.GetType() == typeof(TimeSpan))
            {
                return ((TimeSpan)value).Ticks.ToString(CultureInfo.InvariantCulture);
            }

            return base.GetSqlValue(value);
        }

        public override string GetCreateSchemaString(string schema)
        {
            // MySQL doesn't support schemas

            return null;
        }
    }
}
