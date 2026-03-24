using Confluent.Kafka;
using JasperFx.Core;
using Microsoft.Extensions.Options;
using Microsoft.Graph;
using Microsoft.Graph.Models;
using System.Net.Mail;

namespace FinBeat.Notify.Consumer.TeamsEmail;

internal sealed class GraphEmailSender(GraphServiceClient graphClient, ILogger<GraphEmailSender> logger)
    : IEmailSender
{
    public async Task SendAsync(string from, string to, string subject, string body, Dictionary<string, string> attachments = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(to))
        {
            throw new ArgumentException("Recipient address is required.", nameof(to));
        }

        var attachmentsForMail = new List<Microsoft.Graph.Models.Attachment>();
        if (attachments != null)
        {
            foreach (var attachment in attachments)
            {
                if (Guid.TryParse(attachment.Value, out var _))
                {
                    var fileData = await LoadFile($"https://files-manager-pak-test.htz-k8s.2pp.dev/file/content/{attachment.Value}");
                    attachmentsForMail.Add(new FileAttachment
                    {
                        ContentBytes = fileData.DocData,
                        ContentType = fileData.ContentType,
                        ContentId = fileData.Name.Replace($".{fileData.Extension}", ""),
                        Name = fileData.Name,
                        OdataType = "#microsoft.graph.fileAttachment"
                    });
                }
                else
                {
                    attachmentsForMail.Add(new FileAttachment
                    {
                        ContentBytes = Convert.FromBase64String(attachment.Value),
                        ContentType = "application/pdf",
                        ContentId = attachment.Key,
                        Name = attachment.Key,
                        OdataType = "#microsoft.graph.fileAttachment"
                    });
                }
            }
        }

        var message = new Message
        {
            Subject = subject,
            Body = new ItemBody
            {
                ContentType = BodyType.Text,
                Content = body
            },
            ToRecipients =
            [
                new Recipient
                {
                    EmailAddress = new EmailAddress
                    {
                        Address = to
                    }
                }
            ]
        };

        if (attachmentsForMail.Count > 0)
        {
            message.Attachments = attachmentsForMail;
            message.HasAttachments = true;
        }

        logger.LogInformation("Sending Graph email to {EmailRecipient} from {GraphSender}.", to, from);

        var requestBody = new Microsoft.Graph.Users.Item.SendMail.SendMailPostRequestBody
        {
            Message = message,
            SaveToSentItems = true
        };

        await graphClient.Users[from].SendMail.PostAsync(requestBody, cancellationToken: cancellationToken);
    }

    private static async Task<FileData> LoadFile(string link)
    {
        var result = new FileData();
        using var client = new HttpClient();
        var response = await client.GetAsync(link);
        response.EnsureSuccessStatusCode();
        using (var ms = new MemoryStream())
        {
            var dispositionHeader = response.Content.Headers.GetValues("Content-Disposition");
            var contentType = response.Content.Headers.GetValues("Content-Type").FirstOrDefault();
            var fileName = dispositionHeader.First().Split(';')[1].Replace("filename=", string.Empty, StringComparison.InvariantCulture).Replace("\"", "", StringComparison.InvariantCulture).Trim();

            await response.Content.CopyToAsync(ms);
            result.DocData = ms.ToArray();
            result.Name = fileName;
            result.Extension = fileName.Split('.').Last();
            result.ContentType = contentType;

            return result;
        }
    }
}
