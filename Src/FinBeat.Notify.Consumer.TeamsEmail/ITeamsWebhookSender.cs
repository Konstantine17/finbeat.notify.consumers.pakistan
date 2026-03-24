using FinBeat.Notify.Events;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FinBeat.Notify.Consumer.TeamsEmail
{
    public interface ITeamsWebhookSender
    {
        Task SendAsync(EmailMessageEvent evt, string renderedMessage, CancellationToken ct);
    }
}
