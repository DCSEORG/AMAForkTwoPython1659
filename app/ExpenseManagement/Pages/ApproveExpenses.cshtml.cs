using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ExpenseManagement.Models;
using ExpenseManagement.Services;

namespace ExpenseManagement.Pages;

public class ApproveExpensesModel : PageModel
{
    private readonly DatabaseService _dbService;
    private readonly ILogger<ApproveExpensesModel> _logger;

    public List<Expense> PendingExpenses { get; set; } = new();
    public string? Message { get; set; }
    public bool IsSuccess { get; set; }

    public ApproveExpensesModel(DatabaseService dbService, ILogger<ApproveExpensesModel> logger)
    {
        _dbService = dbService;
        _logger = logger;
    }

    public async Task OnGetAsync()
    {
        // Status 2 = Submitted
        PendingExpenses = await _dbService.GetExpensesAsync(statusId: 2);
        
        // Check for database errors
        var error = _dbService.GetLastError();
        if (!string.IsNullOrEmpty(error))
        {
            TempData["ErrorMessage"] = error;
            TempData["ErrorLocation"] = _dbService.GetLastErrorLocation();
        }
    }

    public async Task<IActionResult> OnPostAsync(int expenseId, string action)
    {
        // Default reviewer ID - in a real app, this would come from authentication
        int reviewerId = 2;

        bool success = false;

        if (action == "approve")
        {
            success = await _dbService.ApproveExpenseAsync(expenseId, reviewerId);
            Message = success ? "Expense approved successfully!" : "Failed to approve expense.";
        }
        else if (action == "reject")
        {
            success = await _dbService.RejectExpenseAsync(expenseId, reviewerId);
            Message = success ? "Expense rejected successfully!" : "Failed to reject expense.";
        }

        IsSuccess = success;

        // Reload pending expenses
        PendingExpenses = await _dbService.GetExpensesAsync(statusId: 2);

        return Page();
    }
}
