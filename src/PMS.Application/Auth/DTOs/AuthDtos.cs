namespace PMS.Application.Auth.DTOs;

public record LoginRequest(string Email);
public record WhatsAppLookupRequest(string PhoneNumber);
public record WhatsAppLookupResponse(Guid Id, string Email, string FullName, bool HasPinSetup, bool IsPinLocked);
public record PinSetupRequest(Guid EmployeeId, string Pin);
public record PinSetupResponse(bool Success, string Message);
public record PinVerifyRequest(Guid EmployeeId, string Pin);
public record PinVerifyResponse(bool Success, string? Token, string Message);
