using System.ComponentModel.DataAnnotations;

namespace ChatApp.Application.DTOs;

public class SendMessageRequest
{
    [Required]
    public Guid ReceiverId { get; set; }

    [Required]
    [StringLength(4000, MinimumLength = 1, ErrorMessage = "Message must be between 1 and 4000 characters")]
    public string Content { get; set; } = string.Empty;
}
