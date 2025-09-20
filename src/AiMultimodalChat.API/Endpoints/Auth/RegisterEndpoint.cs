using AiMultimodalChat.Core.DTOs;
using AiMultimodalChat.Core.Entities;
using Microsoft.AspNetCore.Identity;
using FastEndpoints;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using AiMultimodalChat.Infrastructure.Data;

namespace AiMultimodalChat.API.Endpoints.Auth;

public class RegisterEndpoint : Endpoint<RegisterDto, object>
{
    private readonly UserManager<User> _userManager;
    private readonly ApplicationDbContext _context;
    private readonly IConfiguration _configuration;

    public RegisterEndpoint(UserManager<User> userManager, ApplicationDbContext context, IConfiguration configuration)
    {
        _userManager = userManager;
        _context = context;
        _configuration = configuration;
    }

    public override void Configure()
    {
        Post("/auth/register");
        AllowAnonymous();
    }

    public override async Task HandleAsync(RegisterDto req, CancellationToken ct)
    {
        if (await _userManager.FindByEmailAsync(req.Email) != null)
        {
            ThrowError("User already exists");
            return;
        }

        var user = new User
        {
            UserName = req.Email,
            Email = req.Email,
            FirstName = req.FirstName,
            LastName = req.LastName,
            EmailConfirmed = true // For demo purposes
        };

        var result = await _userManager.CreateAsync(user, req.Password);

        if (result.Succeeded)
        {
            // Create default conversation for the user
            var conversation = new Conversation
            {
                UserId = user.Id,
                Title = "Welcome to AI Chat"
            };

            _context.Conversations.Add(conversation);
            await _context.SaveChangesAsync(ct);

            var token = await GenerateJwtToken(user);
            await SendOkAsync(new { 
                token, 
                user = new { user.Id, user.Email, user.FirstName, user.LastName } 
            }, ct);
        }
        else
        {
            ThrowError("Registration failed");
        }
    }

    private async Task<string> GenerateJwtToken(User user)
    {
        var jwtSettings = _configuration.GetSection("JwtSettings");
        var secretKey = jwtSettings["SecretKey"] ?? throw new ArgumentException("JWT SecretKey not configured");

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Email, user.Email ?? ""),
            new(ClaimTypes.Name, $"{user.FirstName} {user.LastName}".Trim()),
            new("firstName", user.FirstName ?? ""),
            new("lastName", user.LastName ?? "")
        };

        var roles = await _userManager.GetRolesAsync(user);
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: jwtSettings["Issuer"],
            audience: jwtSettings["Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddDays(7),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}