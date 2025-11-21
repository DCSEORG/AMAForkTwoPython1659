using Azure.AI.OpenAI;
using Azure.Identity;
using OpenAI.Chat;
using System.ClientModel;

namespace ExpenseManagement.Services;

public class OpenAIService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<OpenAIService> _logger;
    private readonly bool _genAIEnabled;
    private ChatClient? _chatClient;

    public OpenAIService(IConfiguration configuration, ILogger<OpenAIService> logger)
    {
        _configuration = configuration;
        _logger = logger;
        _genAIEnabled = _configuration.GetValue<bool>("GenAIEnabled");

        if (_genAIEnabled)
        {
            InitializeClient();
        }
    }

    private void InitializeClient()
    {
        try
        {
            var endpoint = _configuration["OpenAI__Endpoint"];
            var deploymentName = _configuration["OpenAI__DeploymentName"];
            var managedIdentityClientId = _configuration["ManagedIdentityClientId"];

            if (string.IsNullOrEmpty(endpoint) || string.IsNullOrEmpty(deploymentName))
            {
                _logger.LogWarning("OpenAI configuration not found");
                return;
            }

            var credential = new DefaultAzureCredential(new DefaultAzureCredentialOptions
            {
                ManagedIdentityClientId = managedIdentityClientId
            });

            var azureClient = new AzureOpenAIClient(new Uri(endpoint), credential);
            _chatClient = azureClient.GetChatClient(deploymentName);
            
            _logger.LogInformation("OpenAI client initialized successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize OpenAI client");
        }
    }

    public async Task<string> GetChatResponseAsync(string userMessage, List<ChatMessage>? history = null)
    {
        if (!_genAIEnabled || _chatClient == null)
        {
            return "⚠️ GenAI services are not deployed. This is a dummy response. " +
                   "To enable AI-powered chat, run the deploy-with-chat.sh script to deploy Azure OpenAI resources.";
        }

        try
        {
            var messages = new List<ChatMessage>
            {
                new SystemChatMessage(@"You are an AI assistant for an Expense Management System. 
You can help users with:
- Creating new expenses
- Viewing expense lists
- Checking expense status
- Approving expenses (for managers)
- Getting expense reports

Be helpful, concise, and professional.")
            };

            if (history != null)
            {
                messages.AddRange(history);
            }

            messages.Add(new UserChatMessage(userMessage));

            var response = await _chatClient.CompleteChatAsync(messages);
            
            return response.Value.Content[0].Text;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting chat response");
            return $"❌ Error communicating with AI service: {ex.Message}";
        }
    }

    public async Task<string> GetChatResponseWithFunctionCallingAsync(
        string userMessage, 
        List<ChatMessage>? history,
        Dictionary<string, Func<string, Task<string>>> availableFunctions)
    {
        if (!_genAIEnabled || _chatClient == null)
        {
            return "⚠️ GenAI services are not deployed. This is a dummy response. " +
                   "To enable AI-powered chat with function calling, run the deploy-with-chat.sh script.";
        }

        try
        {
            var messages = new List<ChatMessage>
            {
                new SystemChatMessage(@"You are an AI assistant for an Expense Management System with access to the following functions:
- get_expenses: Retrieve expenses from the database
- create_expense: Create a new expense
- submit_expense: Submit an expense for approval
- approve_expense: Approve a submitted expense (manager only)

When users ask about expenses or want to perform actions, use the appropriate function.")
            };

            if (history != null)
            {
                messages.AddRange(history);
            }

            messages.Add(new UserChatMessage(userMessage));

            // For now, return a simplified response
            // Full function calling implementation would require more complex handling
            var response = await _chatClient.CompleteChatAsync(messages);
            
            return response.Value.Content[0].Text;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting chat response with function calling");
            return $"❌ Error: {ex.Message}";
        }
    }
}
