using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Vcc.Nolvus.Api.Installer.Services
{
    public static class ParametersBuilder
    {

        public static string GetQueryStringFromParameters(Dictionary<string, object> Parameters)
        {
            StringBuilder Builder = new StringBuilder();

            Builder.Append("?");

            CultureInfo Culture = new CultureInfo("en-US");

            Culture.DateTimeFormat.DateSeparator = "-";

            int Counter = 0;

            foreach(KeyValuePair<string, object> Item in Parameters)
            {
                Builder.Append(Item.Key);
                Builder.Append("=");

                string Value;

                if (Item.Value is double)
                {
                    Value = System.Convert.ToDouble(Item.Value).ToString(Culture);
                }
                else if (Item.Value is DateTime)
                {
                    Value = System.Convert.ToDateTime(Item.Value).ToString(Culture);
                }
                else
                {
                    Value = System.Convert.ToString(Item.Value, Culture);
                }

                Builder.Append(Uri.EscapeDataString(Value ?? string.Empty));

                if ( Counter != Parameters.Values.Count - 1)
                {
                    Builder.Append("&");
                }
                
                Counter++;
            }

            return Builder.ToString();
        }
    }
}
