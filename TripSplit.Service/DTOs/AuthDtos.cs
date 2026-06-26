namespace TripSplit.Service.DTOs;

public record RegisterDto(string Name, string Email, string Password);
public record LoginDto(string Email, string Password);
public record AuthResponseDto(string Token, string Name, string Email);
public record ForgotPasswordDto(string Email);
public record ResetPasswordDto(string Token, string NewPassword);