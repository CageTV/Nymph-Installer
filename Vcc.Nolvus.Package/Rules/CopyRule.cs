using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml;

namespace Vcc.Nolvus.Package.Rules
{
    public abstract class CopyRule : Rule
    {
        public string Source { get; set; } = string.Empty;
        public int Destination { get; set; } = 0;
        public string DestinationDirectory { get; set; } = string.Empty;
        public bool CopyToRoot
        {
            get { return this.DestinationDirectory == string.Empty; }
        }

        public override void Load(XmlNode Node)
        {
            base.Load(Node);
            Source = NormalizePath(FixEncoding(Node["Source"].InnerText));
            Destination = System.Convert.ToInt16(Node["Destination"].InnerText);
            DestinationDirectory = NormalizePath(Node["DestinationDirectory"].InnerText);
        }

        /* The long path API (\\?\ paths) does not turn "/" into "\", so "SKSE/Plugins" would be read as one
           folder name and creating it fails with "The system cannot find the path specified". */
        protected static string NormalizePath(string Value)
        {
            return string.IsNullOrEmpty(Value) ? Value : Value.Replace('/', '\\');
        }

        /* Older packages store UTF-8 names read back as Windows-1252 ("Ã©" for "é"); undo that only when it
           really is that case, so correctly written names with accents are kept as they are. */
        protected static string FixEncoding(string Value)
        {
            if (string.IsNullOrEmpty(Value) || Value.All(c => c < 128))
            {
                return Value;
            }

            try
            {
                var Ansi = Encoding.GetEncoding("Windows-1252", EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);
                var Utf8 = new UTF8Encoding(false, true);

                return Utf8.GetString(Ansi.GetBytes(Value));
            }
            catch (Exception)
            {
                return Value;
            }
        }

        public override bool IsPriority
        {
            get
            {
                return true;
            }
        }        
    }
}
