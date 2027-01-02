using System.Security.Cryptography;
using System.Text;
using BuildMore.Application.WhatsApp;

namespace BuildMore.Tests.Application.WhatsApp;

public class WhatsAppWebhookTests
{
    private const string Secret = "app-secret";

    private const string Notification = """
        {"object":"whatsapp_business_account","entry":[{"id":"1","changes":[{"field":"messages","value":{
          "messaging_product":"whatsapp","metadata":{"phone_number_id":"77"},
          "contacts":[{"profile":{"name":"Test"},"wa_id":"995500000001"}],
          "messages":[
            {"from":"995500000001","id":"wamid.A","timestamp":"1","type":"text","text":{"body":"ვის მართებს?"}},
            {"from":"995500000001","id":"wamid.B","timestamp":"2","type":"audio","audio":{"id":"9"}},
            {"from":"995500000001","id":"wamid.D","timestamp":"3","type":"interactive","context":{"id":"wamid.X"},
             "interactive":{"type":"button_reply","button_reply":{"id":"draft:confirm:1:2","title":"თანხმობა"}}}]}}]},
          {"id":"1","changes":[{"field":"messages","value":{"statuses":[{"id":"wamid.C","status":"read"}]}}]}]}
        """;

    private readonly WhatsAppWebhook _webhook = new(new WhatsAppSettings { VerifyToken = "check-me", AppSecret = Secret });

    [Fact]
    public void Verify_ReturnsTheChallenge_OnlyForTheRightToken()
    {
        Assert.Equal("123", _webhook.Verify("subscribe", "check-me", "123"));
        Assert.Null(_webhook.Verify("subscribe", "wrong", "123"));
        Assert.Null(_webhook.Verify("unsubscribe", "check-me", "123"));
        Assert.Null(new WhatsAppWebhook(new WhatsAppSettings()).Verify("subscribe", "", "123"));
    }

    [Fact]
    public void IsSigned_AcceptsOnlyTheAppSecretsSignature()
    {
        var body = Encoding.UTF8.GetBytes(Notification);
        var signature = "sha256=" + Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(Secret), body));

        Assert.True(_webhook.IsSigned(body, signature));
        Assert.False(_webhook.IsSigned([.. body, 32], signature));
        Assert.False(_webhook.IsSigned(body, "sha256=00"));
        Assert.False(_webhook.IsSigned(body, "sha256=not-hex"));
        Assert.False(_webhook.IsSigned(body, null));
    }

    [Fact]
    public void Read_TakesTheMessages_AndSkipsReceipts()
    {
        var messages = _webhook.Read(Encoding.UTF8.GetBytes(Notification));

        Assert.Equal(
            [("wamid.A", "995500000001", "text", "ვის მართებს?", null, null), ("wamid.B", "995500000001", "audio", null, "9", null),
                ("wamid.D", "995500000001", "interactive", null, null, "draft:confirm:1:2")],
            messages.Select(m => (m.Id, m.From, m.Type, m.Text, m.AudioId, m.ButtonId)));
        Assert.Empty(_webhook.Read("not json"u8.ToArray()));
        Assert.Empty(_webhook.Read("""{"entry":"x"}"""u8.ToArray()));
    }
}
