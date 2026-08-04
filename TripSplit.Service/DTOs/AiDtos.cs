namespace TripSplit.Service.DTOs;

public record AiChatMessageDto(string Role, string Content);
public record AiChatRequestDto(string Message, List<AiChatMessageDto>? History);
public record AiChatResponseDto(string Reply);
public record AiHistoryMessageDto(int Id, string Role, string Content, DateTime CreatedAt);
