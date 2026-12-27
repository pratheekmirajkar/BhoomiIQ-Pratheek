using System.Net.Http.Json;
using System.Text.Encodings.Web;

namespace BhoomiIQ;
public interface IEmailSender
{
    Task Send(string to,string subject,string message,string link,CancellationToken ct);
}
public sealed class BrevoEmail(HttpClient client,IConfiguration config) : IEmailSender
{
    public async Task Send(string to,string subject,string message,string link,CancellationToken ct)
    {
        var key=config["Email:ApiKey"];
        var email=config["Email:SenderEmail"];
        if(string.IsNullOrWhiteSpace(key)||string.IsNullOrWhiteSpace(email)) throw new InvalidOperationException("Transactional email is not configured.");
        using var req=new HttpRequestMessage(HttpMethod.Post,"https://api.brevo.com/v3/smtp/email");
        req.Headers.Add("api-key",key);
        var e=HtmlEncoder.Default;
        req.Content=JsonContent.Create(new { sender=new { name="BhoomiIQ",email }, to=new[]{new{email=to}},subject,
            htmlContent=$"<h2>BhoomiIQ</h2><p>{e.Encode(message)}</p><p><a href=\"{e.Encode(link)}\">Continue securely</a></p><p>If you did not request this, ignore this email.</p>" });
        using var response=await client.SendAsync(req,ct);
        if(!response.IsSuccessStatusCode) throw new HttpRequestException($"Email provider rejected request ({(int)response.StatusCode}).");
    }
}
