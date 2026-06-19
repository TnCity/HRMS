using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HRMS.BLL.AI
{
    public class OllamaRequest
    {
        public string model { get; set; }
        public string prompt { get; set; }
        public bool stream { get; set; }
    }
}
