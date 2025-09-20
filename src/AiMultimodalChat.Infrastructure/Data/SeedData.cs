using AiMultimodalChat.Core.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace AiMultimodalChat.Infrastructure.Data;

public static class SeedData
{
    public static async Task SeedAsync(ApplicationDbContext context, UserManager<User> userManager, RoleManager<IdentityRole> roleManager)
    {
        // Ensure database is created
        await context.Database.EnsureCreatedAsync();

        // Seed AI Models
        await SeedAiModelsAsync(context);

        // Seed default admin user
        await SeedDefaultUserAsync(userManager,roleManager);
    }

    private static async Task SeedAiModelsAsync(ApplicationDbContext context)
    {
        if (await context.AiModels.AnyAsync())
            return;

        var models = new List<AiModel>
        {
            new AiModel
            {
                Name = "GPT-4",
                ModelId = "gpt-4",
                Provider = ModelProvider.OpenAI,
                Description = "Most capable GPT-4 model, great for complex tasks",
                CostPerToken = 0.00003m,
                MaxTokens = 8192,
                Capabilities = JsonSerializer.Serialize(new[] { "Text", "Multimodal" })
            },
            new AiModel
            {
                Name = "GPT-4 Turbo",
                ModelId = "gpt-4-turbo",
                Provider = ModelProvider.OpenAI,
                Description = "Faster and cheaper GPT-4 model with latest knowledge",
                CostPerToken = 0.00001m,
                MaxTokens = 128000,
                Capabilities = JsonSerializer.Serialize(new[] { "Text", "Multimodal" })
            },
            new AiModel
            {
                Name = "GPT-3.5 Turbo",
                ModelId = "gpt-3.5-turbo",
                Provider = ModelProvider.OpenAI,
                Description = "Fast and efficient model for most tasks",
                CostPerToken = 0.000002m,
                MaxTokens = 16384,
                Capabilities = JsonSerializer.Serialize(new[] { "Text" })
            },
            new AiModel
            {
                Name = "Claude 3 Sonnet",
                ModelId = "claude-3-sonnet-20240229",
                Provider = ModelProvider.Anthropic,
                Description = "Balanced performance and cost, great for analysis",
                CostPerToken = 0.000015m,
                MaxTokens = 200000,
                Capabilities = JsonSerializer.Serialize(new[] { "Text", "Image", "Multimodal" })
            },
            new AiModel
            {
                Name = "Claude 3 Haiku",
                ModelId = "claude-3-haiku-20240307",
                Provider = ModelProvider.Anthropic,
                Description = "Fast and efficient for simple tasks",
                CostPerToken = 0.00000025m,
                MaxTokens = 200000,
                Capabilities = JsonSerializer.Serialize(new[] { "Text", "Image", "Multimodal" })
            },
            new AiModel
            {
                Name = "Gemini Pro",
                ModelId = "gemini-pro",
                Provider = ModelProvider.Google,
                Description = "Google's advanced language model",
                CostPerToken = 0.000001m,
                MaxTokens = 30720,
                Capabilities = JsonSerializer.Serialize(new[] { "Text", "Multimodal" })
            },
            new AiModel
            {
                Name = "DeepSeek Chat",
                ModelId = "deepseek-chat",
                Provider = ModelProvider.DeepSeek,
                Description = "Open source alternative with strong reasoning",
                CostPerToken = 0.0000014m,
                MaxTokens = 4096,
                Capabilities = JsonSerializer.Serialize(new[] { "Text" })
            },
            new AiModel
            {
                Name = "DALL-E 3",
                ModelId = "dall-e-3",
                Provider = ModelProvider.OpenAI,
                Description = "Advanced image generation model",
                CostPerToken = 0.040m, // Per image
                MaxTokens = 1,
                Capabilities = JsonSerializer.Serialize(new[] { "Image" })
            }
        };

        context.AiModels.AddRange(models);
        await context.SaveChangesAsync();
    }

    private static async Task SeedDefaultUserAsync(UserManager<User> userManager, RoleManager<IdentityRole> roleManager)
    {
        const string adminEmail = "admin@aimultimodalchat.com";
        const string adminRole = "Admin";

        // Ensure the Admin role exists
        if (!await roleManager.RoleExistsAsync(adminRole))
        {
            await roleManager.CreateAsync(new IdentityRole(adminRole));
        }

        var adminUser = await userManager.FindByEmailAsync(adminEmail);
        if (adminUser == null)
        {
            adminUser = new User
            {
                UserName = adminEmail,
                Email = adminEmail,
                FirstName = "Admin",
                LastName = "User",
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(adminUser, "Admin123!");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(adminUser, adminRole);
            }
        }
    }
}
