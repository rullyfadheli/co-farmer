namespace CoFarmer.Models.Auth;

public class AuthPageViewModel
{
    public string ActiveTab { get; set; } = "login";

    public string? ReturnUrl { get; set; }

    public LoginRequestDto Login { get; set; } = new();

    public RegisterRequestDto Register { get; set; } = new();
}