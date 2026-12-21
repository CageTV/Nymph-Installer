using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Net;
using System.Drawing;

namespace Vcc.Nolvus.Api.Installer.Library
{
    public interface INolvusOptionChoiceDTO : IInstallerApiDTO
    {        
        bool Beta { get; }
        string Value { get; }
        /* Optional display data sent by nymphnerds.com (used by the visual preset screen). */
        string Name { get; }
        string Description { get; }
        string Image { get; }
        string DisplayName { get; }
        /* "Option=Value": the choice is only offered when that option has that value (e.g. "Shader=Open Shaders"). */
        string Requires { get; }
    }

    public class NolvusOptionChoiceObject : InstallerApiObject
    {        
        public bool Beta { get; set; }
        public string Value { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string Image { get; set; }
        public string Requires { get; set; }
        public string DisplayName { get { return string.IsNullOrWhiteSpace(Name) ? Value : Name; } }
    }

    public class NolvusOptionChoiceDTO : NolvusOptionChoiceObject, INolvusOptionChoiceDTO
    {
        public string Id { get; set; }
    }
}
