using System.Text;
using System.Text.Json;

namespace PMS.WhatsApp.Tests.Fixtures;

/// <summary>
/// Factory methods that build WhatsApp Cloud API webhook payloads (JSON strings).
/// </summary>
public static class WebhookPayloads
{
    public static StringContent TextMessage(string from, string body)
    {
        var payload = new
        {
            entry = new[]
            {
                new
                {
                    changes = new[]
                    {
                        new
                        {
                            value = new
                            {
                                messages = new[]
                                {
                                    new
                                    {
                                        from,
                                        type = "text",
                                        text = new { body }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        };
        return ToJsonContent(payload);
    }

    public static StringContent ButtonReply(string from, string buttonId, string buttonTitle)
    {
        var payload = new
        {
            entry = new[]
            {
                new
                {
                    changes = new[]
                    {
                        new
                        {
                            value = new
                            {
                                messages = new object[]
                                {
                                    new
                                    {
                                        from,
                                        type = "interactive",
                                        interactive = new
                                        {
                                            type = "button_reply",
                                            button_reply = new { id = buttonId, title = buttonTitle }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        };
        return ToJsonContent(payload);
    }

    public static StringContent ListReply(string from, string listId, string listTitle)
    {
        var payload = new
        {
            entry = new[]
            {
                new
                {
                    changes = new[]
                    {
                        new
                        {
                            value = new
                            {
                                messages = new object[]
                                {
                                    new
                                    {
                                        from,
                                        type = "interactive",
                                        interactive = new
                                        {
                                            type = "list_reply",
                                            list_reply = new { id = listId, title = listTitle }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        };
        return ToJsonContent(payload);
    }

    public static StringContent StatusNotification(string messageId = "wamid.xxx", string status = "delivered")
    {
        var payload = new
        {
            entry = new[]
            {
                new
                {
                    changes = new[]
                    {
                        new
                        {
                            value = new
                            {
                                statuses = new[]
                                {
                                    new { id = messageId, status }
                                }
                            }
                        }
                    }
                }
            }
        };
        return ToJsonContent(payload);
    }

    private static StringContent ToJsonContent(object payload)
    {
        var json = JsonSerializer.Serialize(payload);
        return new StringContent(json, Encoding.UTF8, "application/json");
    }
}
