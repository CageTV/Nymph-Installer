using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using System.Threading.Tasks;
using IniParser;
using IniParser.Model;
using Vcc.Nolvus.Core.Interfaces;

namespace Vcc.Nolvus.Services.Settings
{
    public class SettingsService : ISettingsService
    {
        public const string IniFile = "NymphInstaller.ini";
        public const string ProcessSection = "Process";
        public const string Count = "Count";
        public const string Retry = "Retry";
        public const string EThreshold = "ErrorsThreshold";
        public const string MiscSection = "Misc";
        public const string ForceAntiAliasing = "ForceAA";
        public const string Interval = "RefreshInterval";
        public const string Browser = "Browser";
        public const string LogSeverity = "LogSeverity";
        public const string DevSection = "Dev";
        public const string DebugEnabled = "Debug";

        public const string DefaultIniTemplate = @"[Path]
GamePath={0}

[Nexus]
ApiKey={1}
UserAgent=Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/86.0.4240.75 Safari/537.36

[Nymph]
Version=v1
SiteUrl=https://nymphnerds.com/
ApiUrl=https://nymphnerds.com/
Token=
SiteEmail=
SitePassword=
SiteSession=
UserAgent=Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/86.0.4240.75 Safari/537.36 Edge/18.19582

[Process]
Count = {2}
Retry = 3
ErrorsThreshold = 50

[Misc]
ForceAA=False
RefreshInterval=10
";

        private static string IniPath
        {
            get
            {
                return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, IniFile);
            }
        }

        public void StoreIniValue(string Section, string Parameter, string Value)
        {
            var Parser = new FileIniDataParser();

            IniData Data = Parser.ReadFile(IniPath);

            Data[Section][Parameter] = Value;

            Parser.WriteFile(IniPath, Data);
        }

        public void StoreIniValue(string File, string Section, string Parameter, string Value)
        {
            var Parser = new FileIniDataParser();

            IniData Data = Parser.ReadFile(File);

            Data[Section][Parameter] = Value;

            Parser.WriteFile(File, Data);
        }

        public string GetIniValue(string Section, string Parameter)
        {
            var Parser = new FileIniDataParser();

            IniData Data = Parser.ReadFile(IniPath);

            return Data[Section][Parameter];
        }

        public string GetIniValue(string File, string Section, string Parameter)
        {
            var Parser = new FileIniDataParser();

            IniData Data = Parser.ReadFile(File);

            return Data[Section][Parameter];
        }

        public FileIniDataParser GetIniParser()
        {
            return new FileIniDataParser();            
        }

        public bool IniKeyExists(string Section, string Key)
        {
            var Parser = new FileIniDataParser();

            IniData Data = Parser.ReadFile(IniPath);

            var _Section = Data.Sections.Where(x => x.SectionName == Section).FirstOrDefault();

            if (_Section != null)
            {
                return _Section.Keys.Where(x => x.KeyName == Key).FirstOrDefault() != null;
            }
            else
            {
                return false;
            }
        }

        public int ProcessCount
        {
            get
            {
                try
                {
                    var p = System.Convert.ToInt16(GetIniValue(ProcessSection, Count));
                    return p == 0 ? Environment.ProcessorCount : p;
                }
                catch
                {
                    return Environment.ProcessorCount;
                }
            }

            set
            {
                StoreIniValue(ProcessSection, Count, value.ToString());
            }
        }

        public int RetryCount
        {
            get
            {
                try
                {
                    var r = System.Convert.ToInt16(GetIniValue(ProcessSection, Retry));
                    return r == 0 ? 3 : r;
                }
                catch
                {
                    return 3;
                }
            }
        }

        public bool ForceAA
        {
            get
            {
                try
                {
                    return System.Convert.ToBoolean(GetIniValue(MiscSection, ForceAntiAliasing));

                }
                catch
                {
                    return false;
                }
            }
        }

        public int RefreshInterval
        {
            get
            {
                try
                {
                    var r = System.Convert.ToInt16(GetIniValue(MiscSection, Interval));
                    return r == 0 || r > 1000 ? 10 : r;
                }
                catch
                {
                    return 10;
                }
            }
        }

        public int ErrorsThreshold
        {
            get
            {
                try
                {
                    var r = System.Convert.ToInt16(GetIniValue(ProcessSection, EThreshold));
                    return r > 100 ? 50 : r;
                }
                catch
                {
                    return 50;
                }
            }
        }

        public string BrowserLogSeverity
        {
            get
            {
                try
                {
                    var l = GetIniValue(Browser, LogSeverity);

                    return l == null ? "Error" : l;
                }
                catch
                {
                    return "Error";
                }
            }
        }

        public bool DevDebug
        {
            get
            {
                try
                {
                    return System.Convert.ToBoolean(GetIniValue(DevSection, DebugEnabled));
                }
                catch
                {
                    return false;
                }               
            }
        }
    }
}
