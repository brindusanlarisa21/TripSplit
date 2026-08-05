namespace TripSplit.Service.DTOs;

public record RegisterDto(string Name, string Email, string Password);
public record LoginDto(string Email, string Password);
public record AuthResponseDto(string Token, string Name, string Email, bool EmailVerified);
public record ForgotPasswordDto(string Email);
public record ResetPasswordDto(string Token, string NewPassword);
public record VerifyEmailDto(string Token);
public record ResendVerificationDto(string Email);