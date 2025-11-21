using Microsoft.AspNetCore.Mvc.RazorPages;
using ExpenseManagement.Models;
using ExpenseManagement.Services;

namespace ExpenseManagement.Pages;

public class IndexModel : PageModel
{
    private readonly DatabaseService _dbService;
    private readonly ILogger<IndexModel> _logger;

    public List<Expense> Expenses { get; set; } = new();

    public IndexModel(DatabaseService dbService, ILogger<IndexModel> logger)
    {
        _dbService = dbService;
        _logger = logger;
    }

    public async Task OnGetAsync()
    {
        Expenses = await _dbService.GetExpensesAsync();
        
        // Check for database errors
        var error = _dbService.GetLastError();
        if (!string.IsNullOrEmpty(error))
        {
            TempData["ErrorMessage"] = error;
            TempData["ErrorLocation"] = _dbService.GetLastErrorLocation();
        }
    }
}
