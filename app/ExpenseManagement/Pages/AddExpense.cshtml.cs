using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ExpenseManagement.Models;
using ExpenseManagement.Services;
using System.ComponentModel.DataAnnotations;

namespace ExpenseManagement.Pages;

public class AddExpenseModel : PageModel
{
    private readonly DatabaseService _dbService;
    private readonly ILogger<AddExpenseModel> _logger;

    [BindProperty]
    [Required]
    [Range(0.01, 1000000, ErrorMessage = "Amount must be between £0.01 and £1,000,000")]
    public decimal Amount { get; set; }

    [BindProperty]
    [Required]
    public DateTime ExpenseDate { get; set; } = DateTime.Today;

    [BindProperty]
    [Required]
    public int CategoryId { get; set; }

    [BindProperty]
    public string? Description { get; set; }

    public List<ExpenseCategory> Categories { get; set; } = new();
    public string? Message { get; set; }
    public bool IsSuccess { get; set; }

    public AddExpenseModel(DatabaseService dbService, ILogger<AddExpenseModel> logger)
    {
        _dbService = dbService;
        _logger = logger;
    }

    public async Task OnGetAsync()
    {
        Categories = await _dbService.GetCategoriesAsync();
        
        // Check for database errors
        var error = _dbService.GetLastError();
        if (!string.IsNullOrEmpty(error))
        {
            TempData["ErrorMessage"] = error;
            TempData["ErrorLocation"] = _dbService.GetLastErrorLocation();
        }
    }

    public async Task<IActionResult> OnPostAsync()
    {
        Categories = await _dbService.GetCategoriesAsync();

        if (!ModelState.IsValid)
        {
            return Page();
        }

        // Default user ID - in a real app, this would come from authentication
        int userId = 1;

        var expenseId = await _dbService.CreateExpenseAsync(
            userId, 
            CategoryId, 
            Amount, 
            ExpenseDate, 
            Description
        );

        if (expenseId > 0)
        {
            Message = "Expense created successfully!";
            IsSuccess = true;
            
            // Reset form
            Amount = 0;
            ExpenseDate = DateTime.Today;
            CategoryId = 0;
            Description = null;
            ModelState.Clear();
        }
        else
        {
            Message = "Failed to create expense. Please try again.";
            IsSuccess = false;
        }

        return Page();
    }
}
