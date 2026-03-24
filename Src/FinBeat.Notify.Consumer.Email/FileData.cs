using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FinBeat.Notify.Consumer.TeamsEmail
{
    internal class FileData
    {
        public byte[] DocData { get; set; }
        public string Name { get; set; }
        public string Extension { get; set; }
        public string ContentType { get; set; }
    }
}
