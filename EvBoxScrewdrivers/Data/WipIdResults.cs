using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EvBoxScrewdrivers.Data
{
    internal class WipIdResults
    {
        public int WipId { get; set; }
        public string SerialNumber { get; set; }
        public object Panel { get; set; }
        public string CustomerName { get; set; }
        public string MaterialName { get; set; }
    }
}
