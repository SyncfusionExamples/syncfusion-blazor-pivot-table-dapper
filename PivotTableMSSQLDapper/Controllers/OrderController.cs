using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Dapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Syncfusion.Blazor.Data;
using Syncfusion.Blazor;

namespace PivotTableMSSQLDapper.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class OrderController : ControllerBase
    {
        private readonly string connectionString;

        public OrderController(IConfiguration configuration)
        {
            connectionString = configuration.GetConnectionString("SQLServer") ?? throw new InvalidOperationException("The SQL Server connection string is not configured.");
        }

        [HttpPost]
        public object Post([FromBody] DataManagerRequest request)
        {
            _ = request;

            List<Order> orders = GetOrderData();

            return new
            {
                result = orders,
                count = orders.Count
            };
        }

        private List<Order> GetOrderData()
        {
            const string query = @"
                SELECT OrderID, CustomerName, EmployeeID, Freight, ShipCity
                FROM Orders
                ORDER BY OrderID";

            using SqlConnection connection = new(connectionString);

            return connection.Query<Order>(query).ToList();
        }

        [HttpPost("Insert")]
        public IActionResult Insert([FromBody] CRUDModel<Order> value)
        {
            if (value.Value is not Order order)
            {
                return BadRequest();
            }

            const string query = @"
                INSERT INTO Orders
                (
                    CustomerName, EmployeeID, Freight, ShipCity
                )
                VALUES
                (
                    @CustomerName, EmployeeID, Freight, ShipCity
                );";

            using SqlConnection connection = new(connectionString);

            connection.Execute(query, order);

            return Ok(order);
        }

        [HttpPost("Update")]
        public IActionResult Update([FromBody] CRUDModel<Order> value)
        {
            if (value.Value is not Order order ||
                !order.OrderID.HasValue)
            {
                return BadRequest();
            }

            const string query = @"
                UPDATE Orders
                SET
                    CustomerName = @CustomerName,
                    EmployeeID = @EmployeeID,
                    Freight = @Freight,
                    ShipCity = @ShipCity
                WHERE OrderID = @OrderID";

            using SqlConnection connection = new(connectionString);

            int rowsAffected = connection.Execute(query, order);

            return rowsAffected == 0 ? NotFound() : Ok(order);
        }

        [HttpPost("Delete")]
        public IActionResult Delete([FromBody] CRUDModel<Order> value)
        {
            if (!int.TryParse(value.Key?.ToString(), out int orderId))
            {
                return BadRequest();
            }

            const string query = @"
                DELETE FROM Orders
                WHERE OrderID = @OrderID";

            using SqlConnection connection = new(connectionString);

            int rowsAffected = connection.Execute(query, new { OrderID = orderId });

            return rowsAffected == 0 ? NotFound() : NoContent();
        }

        public class Order
        {
            [Key]
            public int? OrderID { get; set; }

            public string? CustomerName { get; set; }

            public int? EmployeeID { get; set; }

            public decimal? Freight { get; set; }

            public string? ShipCity { get; set; }
        }

        public class CRUDModel<T> where T : class
        {
            [JsonPropertyName("action")]
            public string? Action { get; set; }

            [JsonPropertyName("keyColumn")]
            public string? KeyColumn { get; set; }

            [JsonPropertyName("key")]
            public object? Key { get; set; }

            [JsonPropertyName("value")]
            public T? Value { get; set; }

            [JsonPropertyName("added")]
            public List<T>? Added { get; set; }

            [JsonPropertyName("changed")]
            public List<T>? Changed { get; set; }

            [JsonPropertyName("deleted")]
            public List<T>? Deleted { get; set; }

            [JsonPropertyName("params")]
            public IDictionary<string, object>? Params { get; set; }
        }
    }
}