using Microsoft.AspNetCore.Mvc;
using ExpenseManagement.Models;
using ExpenseManagement.Services;

namespace ExpenseManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ExpensesController : ControllerBase
{
    private readonly DatabaseService _dbService;
    private readonly ILogger<ExpensesController> _logger;

    public ExpensesController(DatabaseService dbService, ILogger<ExpensesController> logger)
    {
        _dbService = dbService;
        _logger = logger;
    }

    /// <summary>
    /// Get all expenses with optional filtering
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Expense>>> GetExpenses(
        [FromQuery] int? userId = null,
        [FromQuery] int? statusId = null,
        [FromQuery] string? filter = null)
    {
        var expenses = await _dbService.GetExpensesAsync(userId, statusId, filter);
        return Ok(expenses);
    }

    /// <summary>
    /// Get expense categories
    /// </summary>
    [HttpGet("categories")]
    public async Task<ActionResult<IEnumerable<ExpenseCategory>>> GetCategories()
    {
        var categories = await _dbService.GetCategoriesAsync();
        return Ok(categories);
    }

    /// <summary>
    /// Create a new expense
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<int>> CreateExpense([FromBody] CreateExpenseRequest request)
    {
        if (request.Amount <= 0)
        {
            return BadRequest("Amount must be greater than zero");
        }

        var expenseId = await _dbService.CreateExpenseAsync(
            request.UserId,
            request.CategoryId,
            request.Amount,
            request.ExpenseDate,
            request.Description
        );

        if (expenseId > 0)
        {
            return Ok(new { expenseId, message = "Expense created successfully" });
        }

        return StatusCode(500, "Failed to create expense");
    }

    /// <summary>
    /// Submit an expense for approval
    /// </summary>
    [HttpPost("{id}/submit")]
    public async Task<ActionResult> SubmitExpense(int id)
    {
        var success = await _dbService.SubmitExpenseAsync(id);
        
        if (success)
        {
            return Ok(new { message = "Expense submitted successfully" });
        }

        return StatusCode(500, "Failed to submit expense");
    }

    /// <summary>
    /// Approve an expense
    /// </summary>
    [HttpPost("{id}/approve")]
    public async Task<ActionResult> ApproveExpense(int id, [FromBody] ReviewRequest request)
    {
        var success = await _dbService.ApproveExpenseAsync(id, request.ReviewerId);
        
        if (success)
        {
            return Ok(new { message = "Expense approved successfully" });
        }

        return StatusCode(500, "Failed to approve expense");
    }

    /// <summary>
    /// Reject an expense
    /// </summary>
    [HttpPost("{id}/reject")]
    public async Task<ActionResult> RejectExpense(int id, [FromBody] ReviewRequest request)
    {
        var success = await _dbService.RejectExpenseAsync(id, request.ReviewerId);
        
        if (success)
        {
            return Ok(new { message = "Expense rejected successfully" });
        }

        return StatusCode(500, "Failed to reject expense");
    }
}

public class CreateExpenseRequest
{
    public int UserId { get; set; }
    public int CategoryId { get; set; }
    public decimal Amount { get; set; }
    public DateTime ExpenseDate { get; set; }
    public string? Description { get; set; }
}

public class ReviewRequest
{
    public int ReviewerId { get; set; }
}
