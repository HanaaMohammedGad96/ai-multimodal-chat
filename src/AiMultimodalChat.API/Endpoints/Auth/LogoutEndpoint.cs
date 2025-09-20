using FastEndpoints;
using Microsoft.AspNetCore.Identity;
using AiMultimodalChat.Core.Entities;

namespace AiMultimodalChat.API.Endpoints.Auth;

public class LogoutEndpoint : EndpointWithoutRequest
{
    private readonly SignInManager<User> _signInManager;

    public LogoutEndpoint(SignInManager<User> signInManager)
    {
        _signInManager = signInManager;
    }

    public override void Configure()
    {
        Post("/auth/logout");
        AuthSchemes("Bearer");
        Roles("User", "Admin");
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        await _signInManager.SignOutAsync();
        await SendOkAsync(ct);
    }
}