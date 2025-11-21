using Microsoft.Data.SqlClient;
using ExpenseManagement.Models;
using Azure.Identity;
using Azure.Core;

namespace ExpenseManagement.Services;

public class DatabaseService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<DatabaseService> _logger;
    private string? _lastError;
    private string? _lastErrorLocation;

    public DatabaseService(IConfiguration configuration, ILogger<DatabaseService> _logger)
    {
        _configuration = configuration;
        this._logger = _logger;
    }

    public string? GetLastError() => _lastError;
    public string? GetLastErrorLocation() => _lastErrorLocation;

    private async Task<SqlConnection> GetConnectionAsync()
    {
        try
        {
            var connectionString = _configuration.GetConnectionString("DefaultConnection");
            
            if (string.IsNullOrEmpty(connectionString))
            {
                throw new InvalidOperationException("Connection string not configured");
            }

            var connection = new SqlConnection(connectionString);
            
            // If using managed identity, get token
            var managedIdentityClientId = _configuration["ManagedIdentityClientId"];
            if (!string.IsNullOrEmpty(managedIdentityClientId))
            {
                var credential = new DefaultAzureCredential(new DefaultAzureCredentialOptions
                {
                    ManagedIdentityClientId = managedIdentityClientId
                });
                
                var tokenRequestContext = new TokenRequestContext(new[] { "https://database.windows.net/.default" });
                var token = await credential.GetTokenAsync(tokenRequestContext);
                connection.AccessToken = token.Token;
            }
            
            await connection.OpenAsync();
            return connection;
        }
        catch (Exception ex)
        {
            _lastError = ex.Message;
            _lastErrorLocation = $"{nameof(DatabaseService)}.{nameof(GetConnectionAsync)}";
            _logger.LogError(ex, "Database connection error");
            throw;
        }
    }

    private T HandleDatabaseError<T>(Exception ex, string methodName, T fallbackValue)
    {
        _lastError = ex.Message;
        _lastErrorLocation = $"{nameof(DatabaseService)}.{methodName}";
        _logger.LogError(ex, "Database operation error in {Method}", methodName);
        return fallbackValue;
    }

    // Get all expenses with filtering
    public async Task<List<Expense>> GetExpensesAsync(int? userId = null, int? statusId = null, string? filter = null)
    {
        try
        {
            var expenses = new List<Expense>();
            using var connection = await GetConnectionAsync();
            
            var query = @"
                SELECT e.ExpenseId, e.UserId, e.CategoryId, e.StatusId, e.AmountMinor, 
                       e.Currency, e.ExpenseDate, e.Description, e.SubmittedAt, 
                       e.ReviewedBy, e.ReviewedAt, e.CreatedAt,
                       u.UserName, c.CategoryName, s.StatusName
                FROM dbo.Expenses e
                JOIN dbo.Users u ON e.UserId = u.UserId
                JOIN dbo.ExpenseCategories c ON e.CategoryId = c.CategoryId
                JOIN dbo.ExpenseStatus s ON e.StatusId = s.StatusId
                WHERE (@UserId IS NULL OR e.UserId = @UserId)
                  AND (@StatusId IS NULL OR e.StatusId = @StatusId)
                  AND (@Filter IS NULL OR u.UserName LIKE '%' + @Filter + '%' 
                       OR c.CategoryName LIKE '%' + @Filter + '%'
                       OR e.Description LIKE '%' + @Filter + '%')
                ORDER BY e.ExpenseDate DESC";
            
            using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@UserId", (object?)userId ?? DBNull.Value);
            command.Parameters.AddWithValue("@StatusId", (object?)statusId ?? DBNull.Value);
            command.Parameters.AddWithValue("@Filter", (object?)filter ?? DBNull.Value);
            
            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                expenses.Add(new Expense
                {
                    ExpenseId = reader.GetInt32(0),
                    UserId = reader.GetInt32(1),
                    CategoryId = reader.GetInt32(2),
                    StatusId = reader.GetInt32(3),
                    AmountMinor = reader.GetInt32(4),
                    Currency = reader.GetString(5),
                    ExpenseDate = reader.GetDateTime(6),
                    Description = reader.IsDBNull(7) ? null : reader.GetString(7),
                    SubmittedAt = reader.IsDBNull(8) ? null : reader.GetDateTime(8),
                    ReviewedBy = reader.IsDBNull(9) ? null : reader.GetInt32(9),
                    ReviewedAt = reader.IsDBNull(10) ? null : reader.GetDateTime(10),
                    CreatedAt = reader.GetDateTime(11),
                    UserName = reader.GetString(12),
                    CategoryName = reader.GetString(13),
                    StatusName = reader.GetString(14)
                });
            }
            
            return expenses;
        }
        catch (Exception ex)
        {
            return HandleDatabaseError(ex, nameof(GetExpensesAsync), new List<Expense>
            {
                new Expense
                {
                    ExpenseId = 1,
                    CategoryName = "Travel",
                    AmountMinor = 12000,
                    ExpenseDate = DateTime.Today.AddDays(-5),
                    StatusName = "Submitted",
                    Description = "Dummy data - Database connection error",
                    UserName = "Sample User"
                }
            });
        }
    }

    // Get expense categories
    public async Task<List<ExpenseCategory>> GetCategoriesAsync()
    {
        try
        {
            var categories = new List<ExpenseCategory>();
            using var connection = await GetConnectionAsync();
            
            var query = "SELECT CategoryId, CategoryName, IsActive FROM dbo.ExpenseCategories WHERE IsActive = 1";
            using var command = new SqlCommand(query, connection);
            using var reader = await command.ExecuteReaderAsync();
            
            while (await reader.ReadAsync())
            {
                categories.Add(new ExpenseCategory
                {
                    CategoryId = reader.GetInt32(0),
                    CategoryName = reader.GetString(1),
                    IsActive = reader.GetBoolean(2)
                });
            }
            
            return categories;
        }
        catch (Exception ex)
        {
            return HandleDatabaseError(ex, nameof(GetCategoriesAsync), new List<ExpenseCategory>
            {
                new ExpenseCategory { CategoryId = 1, CategoryName = "Travel", IsActive = true },
                new ExpenseCategory { CategoryId = 2, CategoryName = "Meals", IsActive = true },
                new ExpenseCategory { CategoryId = 3, CategoryName = "Supplies", IsActive = true }
            });
        }
    }

    // Create new expense
    public async Task<int> CreateExpenseAsync(int userId, int categoryId, decimal amount, DateTime expenseDate, string? description)
    {
        try
        {
            using var connection = await GetConnectionAsync();
            
            var query = @"
                INSERT INTO dbo.Expenses (UserId, CategoryId, StatusId, AmountMinor, Currency, ExpenseDate, Description, CreatedAt)
                VALUES (@UserId, @CategoryId, 1, @AmountMinor, 'GBP', @ExpenseDate, @Description, SYSUTCDATETIME());
                SELECT CAST(SCOPE_IDENTITY() as int)";
            
            using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@UserId", userId);
            command.Parameters.AddWithValue("@CategoryId", categoryId);
            command.Parameters.AddWithValue("@AmountMinor", (int)(amount * 100));
            command.Parameters.AddWithValue("@ExpenseDate", expenseDate);
            command.Parameters.AddWithValue("@Description", (object?)description ?? DBNull.Value);
            
            var expenseId = (int)await command.ExecuteScalarAsync();
            return expenseId;
        }
        catch (Exception ex)
        {
            return HandleDatabaseError(ex, nameof(CreateExpenseAsync), -1);
        }
    }

    // Submit expense (change status from Draft to Submitted)
    public async Task<bool> SubmitExpenseAsync(int expenseId)
    {
        try
        {
            using var connection = await GetConnectionAsync();
            
            var query = @"
                UPDATE dbo.Expenses 
                SET StatusId = 2, SubmittedAt = SYSUTCDATETIME()
                WHERE ExpenseId = @ExpenseId AND StatusId = 1";
            
            using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@ExpenseId", expenseId);
            
            var rowsAffected = await command.ExecuteNonQueryAsync();
            return rowsAffected > 0;
        }
        catch (Exception ex)
        {
            return HandleDatabaseError(ex, nameof(SubmitExpenseAsync), false);
        }
    }

    // Approve expense
    public async Task<bool> ApproveExpenseAsync(int expenseId, int reviewerId)
    {
        try
        {
            using var connection = await GetConnectionAsync();
            
            var query = @"
                UPDATE dbo.Expenses 
                SET StatusId = 3, ReviewedBy = @ReviewerId, ReviewedAt = SYSUTCDATETIME()
                WHERE ExpenseId = @ExpenseId AND StatusId = 2";
            
            using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@ExpenseId", expenseId);
            command.Parameters.AddWithValue("@ReviewerId", reviewerId);
            
            var rowsAffected = await command.ExecuteNonQueryAsync();
            return rowsAffected > 0;
        }
        catch (Exception ex)
        {
            return HandleDatabaseError(ex, nameof(ApproveExpenseAsync), false);
        }
    }

    // Reject expense
    public async Task<bool> RejectExpenseAsync(int expenseId, int reviewerId)
    {
        try
        {
            using var connection = await GetConnectionAsync();
            
            var query = @"
                UPDATE dbo.Expenses 
                SET StatusId = 4, ReviewedBy = @ReviewerId, ReviewedAt = SYSUTCDATETIME()
                WHERE ExpenseId = @ExpenseId AND StatusId = 2";
            
            using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@ExpenseId", expenseId);
            command.Parameters.AddWithValue("@ReviewerId", reviewerId);
            
            var rowsAffected = await command.ExecuteNonQueryAsync();
            return rowsAffected > 0;
        }
        catch (Exception ex)
        {
            return HandleDatabaseError(ex, nameof(RejectExpenseAsync), false);
        }
    }
}
