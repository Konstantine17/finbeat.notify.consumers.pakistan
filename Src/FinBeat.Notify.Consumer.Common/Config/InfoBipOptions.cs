using Infobip.Api.Client;

namespace FinBeat.Notify.Consumer.Common.Config;

public class InfoBipOptions 
{
    public const string SectionName = "InfoBip";
    public string BasePath { get; set; }
    public string ApiKey { get; set; }
    public string DefaultSender { get; set; }
    public string CallbackUrl { get; set; }
    
    public Configuration ToConfiguration()
    {
        return new Configuration
        {
            BasePath = BasePath,
            ApiKey =  ApiKey
        };
    }
}
