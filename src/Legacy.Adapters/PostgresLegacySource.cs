using Npgsql;
using Shared.Contracts;
using System;
using System.Collections.Generic;

namespace Legacy.Adapters
{
    /// <summary>Компонент 1: извлечение заказов из PostgreSQL legacy-системы (глава 3.2).</summary>
    public sealed class PostgresLegacySource : ILegacySource
    {
        private readonly string _connectionString;

        public PostgresLegacySource(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ArgumentException("Legacy PostgreSQL connection string is required.", nameof(connectionString));
            }

            _connectionString = connectionString;
        }

        public IReadOnlyList<LegacyOrder> GetChangedOrders(DateTime sinceUtc)
        {
            var orders = new List<LegacyOrder>();

            using (var connection = new NpgsqlConnection(_connectionString))
            {
                connection.Open();
                using (var command = new NpgsqlCommand(@"
select
    o.id,
    c.full_name as customer_name,
    o.amount,
    o.status_code,
    o.created_date,
    o.created_date_utc
from orders o
inner join customers c on c.id = o.customer_id
where o.created_date_utc > @since_utc
order by o.created_date_utc",
                    connection))
                {
                    command.Parameters.AddWithValue("since_utc", sinceUtc);
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            orders.Add(new LegacyOrder
                            {
                                Id = reader.GetInt32(0),
                                CustomerName = reader.GetString(1),
                                Amount = reader.GetDecimal(2),
                                StatusCode = reader.GetInt32(3),
                                CreatedDate = reader.GetString(4),
                                CreatedDateUtc = DateTime.SpecifyKind(reader.GetDateTime(5), DateTimeKind.Utc)
                            });
                        }
                    }
                }
            }

            return orders;
        }
    }
}
