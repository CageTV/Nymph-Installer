using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Vcc.Nolvus.Api.Installer.Services;
using Vcc.Nolvus.Core.Interfaces;
using Vcc.Nolvus.Core.Misc;
using Vcc.Nolvus.Core.Services;

namespace Vcc.Nolvus.Dashboard.Frames.Installer
{
    /// <summary>
    /// Order of the install setup pages after the first (Performance) page, for the v6 lists.
    /// A page is skipped when the list (set on nymphnerds.com, Admin > Installer) defines none of
    /// the options it shows, so each list only gets the pages that apply to it.
    /// Each page is opened with the loader that matches its load hook (OnLoadAsync -> LoadFrameAsync).
    /// </summary>
    public static class InstallerFlow
    {
        public enum Step { Performance, Options, Difficulty, Preset, PageFile, CDN, Summary }

        /// <summary>List option that turns the page file page on; its value is the guide URL.</summary>
        public const string PageFileOption = "PageFile";
        public const string DefaultPageFileGuide = "https://nymphnerds.com/guides/page-file";

        private static readonly string[] OptionsPageOptions = { "UI", "Controller", "Nudity", "AlternateLeveling", "Gore", "CombatAnimation", "WeaponTrail" };
        private static readonly string[] DifficultyPageOptions = { "CombatScaling", "NerfPA", "Boss", "Exhaustion", "ZoneLevelIndicator" };
        private static readonly string[] PresetPageOptions = { "Effects", "Shader" };

        /// <summary>
        /// Simple install: the list is installed as it is set up on nymphnerds.com, so the
        /// Options, Difficulty and Preset pages are not shown (their options keep the list's defaults).
        /// The Performance page is only shown when the list has more than one variant to pick from.
        /// </summary>
        public static bool SimpleInstall = true;

        private static bool HasVariantChoice;

        private static readonly Step[] Order = { Step.Performance, Step.Options, Step.Difficulty, Step.Preset, Step.PageFile, Step.CDN, Step.Summary };

        private static INolvusInstance Instance
        {
            get { return ServiceSingleton.Instances.WorkingInstance; }
        }

        private static bool AnyOption(IEnumerable<string> Names)
        {
            return Names.Any(x => Instance.OptionsManager.OptionExists(x));
        }

        private static bool IsPremium
        {
            get { return NexusApi.ApiManager.AccountInfo != null && NexusApi.ApiManager.AccountInfo.IsPremium; }
        }

        public static string PageFileGuide
        {
            get
            {
                string Url = Instance.OptionsManager.GetOptionValue(PageFileOption, string.Empty);
                return Url.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? Url : DefaultPageFileGuide;
            }
        }

        /// <summary>The page order only applies to the v6-style lists (not the old v5 Nolvus list).</summary>
        public static bool Applies
        {
            get { return Instance != null && Instance.Name != Strings.NolvusAscension; }
        }

        public static bool IsShown(Step S)
        {
            if (SimpleInstall)
            {
                switch (S)
                {
                    case Step.Performance:
                        return HasVariantChoice;
                    case Step.Options:
                    case Step.Difficulty:
                    case Step.Preset:
                        return false;
                }
            }

            switch (S)
            {
                case Step.Options:
                    return AnyOption(OptionsPageOptions);
                case Step.Difficulty:
                    return Instance.SettingsManager.Variant != Strings.GO && AnyOption(DifficultyPageOptions);
                case Step.Preset:
                    return AnyOption(PresetPageOptions);
                case Step.PageFile:
                    return Instance.OptionsManager.OptionExists(PageFileOption);
                case Step.CDN:
                    return IsPremium;
                default:
                    return true;
            }
        }

        /// <summary>First page after the install folders (PathFrame).</summary>
        public static async Task Start()
        {
            var SettingsManager = Instance.SettingsManager;

            if (string.IsNullOrWhiteSpace(SettingsManager.Width) || string.IsNullOrWhiteSpace(SettingsManager.Height))
            {
                SettingsManager.Width = Screen.PrimaryScreen.Bounds.Width.ToString();
                SettingsManager.Height = Screen.PrimaryScreen.Bounds.Height.ToString();
            }

            HasVariantChoice = true;

            try
            {
                var Variants = (await ApiManager.Service.Installer.GetNolvusVariants(Instance.Id))?.ToList();
                HasVariantChoice = Variants != null && Variants.Count(x => x.Display) > 1;
            }
            catch (Exception Ex)
            {
                ServiceSingleton.Logger.Log("Could not read the list variants, showing the Performance page: " + Ex.Message);
            }

            if (IsShown(Step.Performance))
            {
                await Open(Step.Performance);
            }
            else
            {
                await Next(Step.Performance);
            }
        }

        public static Task Next(Step From)
        {
            int i = Array.IndexOf(Order, From) + 1;

            while (i < Order.Length - 1 && !IsShown(Order[i]))
            {
                i++;
            }

            return Open(Order[i]);
        }

        public static Task Previous(Step From)
        {
            int i = Array.IndexOf(Order, From) - 1;

            while (i >= 0 && !IsShown(Order[i]))
            {
                i--;
            }

            if (i < 0)
            {
                ServiceSingleton.Dashboard.LoadFrame<PathFrame>();
                return Task.CompletedTask;
            }

            return Open(Order[i]);
        }

        private static async Task Open(Step S)
        {
            var Dashboard = ServiceSingleton.Dashboard;

            switch (S)
            {
                case Step.Performance:
                    await Dashboard.LoadFrameAsync<v6.PerformanceFrame>();
                    break;
                case Step.Options:
                    await Dashboard.LoadFrameAsync<v6.OptionsFrame>();
                    break;
                case Step.Difficulty:
                    await Dashboard.LoadFrameAsync<v6.DifficultyFrame>();
                    break;
                case Step.Preset:
                    await Dashboard.LoadFrameAsync<v6.ENBFrame>();
                    break;
                /* these three pages load in OnLoad (not OnLoadAsync), so they use LoadFrame */
                case Step.PageFile:
                    Dashboard.LoadFrame<PageFileFrame>();
                    break;
                case Step.CDN:
                    Dashboard.LoadFrame<CDNFrame>();
                    break;
                default:
                    Dashboard.LoadFrame<SummaryFrame>();
                    break;
            }
        }
    }
}
