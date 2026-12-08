using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Mvc;
using System.Web.Routing;
using Epi.Web.MVC.Test.Fakes;
using NUnit.Framework;

namespace Epi.Web.MVC.Test.Views
{
    /// <summary>
    /// Static characterization of the browser assets each layout requests, in source order. These tests read
    /// the .cshtml/.js/.css files; they do not render Razor or run a browser, so they cannot show whether a
    /// script throws at load. Update the snapshots deliberately when a layout's asset stack changes.
    /// </summary>
    [TestFixture]
    public class When_Layouts_Load_Browser_Assets
    {
        private const string DesktopLayout = "~/Views/Shared/_Layout.cshtml";
        private const string MobileLayout = "~/Views/Shared/_Layout.Mobile.cshtml";
        private const string SurveyManagerLayout = "~/Views/Shared/_LayoutPage2.cshtml";
        private const string ReportLayout = "~/Views/Shared/_LayoutPage3.cshtml";
        private static readonly string[] Layouts = { DesktopLayout, MobileLayout, SurveyManagerLayout, ReportLayout };
        // EIWST returns Index (not View.Mobile); Response.Index redirects rather than rendering Index.
        private static readonly string[] RelativeMediaInUnselectedViews =
        {
            "~/Views/EIWST/View.Mobile.cshtml:32 img.src=\"../../Content/images/button_check.png\"",
            "~/Views/EIWST/View.Mobile.cshtml:36 img.src=\"../../Content/images/error1.png\"",
            "~/Views/EIWST/View.Mobile.cshtml:41 img.src=\"../../Content/images/sign_warning.png\"",
            "~/Views/EIWST/View.Mobile.cshtml:50 img.src=\"../../Content/images/button_check.png\"",
            "~/Views/EIWST/View.Mobile.cshtml:54 img.src=\"../../Content/images/error1.png\"",
            "~/Views/EIWST/View.Mobile.cshtml:59 img.src=\"../../Content/images/sign_warning.png\"",
            "~/Views/EIWST/View.Mobile.cshtml:68 img.src=\"../../Content/images/button_check.png\"",
            "~/Views/EIWST/View.Mobile.cshtml:72 img.src=\"../../Content/images/error1.png\"",
            "~/Views/EIWST/View.Mobile.cshtml:77 img.src=\"../../Content/images/sign_warning.png\"",
            "~/Views/Response/Index.cshtml:116 img.src=\"../../Content/images/error.png\"",
            "~/Views/Response/Index.cshtml:158 img.src=\"../../Content/images/arrow_left.png\"",
            "~/Views/Response/Index.cshtml:162 img.src=\"../../Content/images/save.png\"",
            "~/Views/Response/Index.cshtml:176 img.src=\"../../Content/images/arrow_right.png\"",
        };
        private static readonly string[] KnownOrphanedBrowserAssets =
        {
            "~/Content/css/demos.css",
            "~/Content/css/jloading-overlay.css",
            "~/Content/Site.css",
            "~/Content/themes/D.css",
            "~/Content/themes/D.min.css",
            "~/Content/themes/EpiTheme.css",
            "~/Content/themes/EpiTheme.min.css",
            "~/Scripts/_references.js",
            "~/Scripts/autoNumeric-1.7.4.js",
            "~/Scripts/jloading-overlay.js",
            "~/Scripts/jquery-ui-timepicker-addon.js",
            "~/Scripts/jquery.maskedinput-1.3.js",
            "~/Scripts/jquery.number_format.js",
            "~/Scripts/jquery.validationEngine.js",
            "~/Scripts/knockout-2.0.0.debug.js",
            "~/Scripts/knockout-2.0.0.js",
            "~/Scripts/MobileCheckCodeEngine.js",
            "~/Scripts/modernizr-2.0.6-development-only.js",
        };

        // Both CUSTOM_THEME branches appear because the server renders exactly one of them per request.
        private static readonly Dictionary<string, string[]> ExpectedLoadOrder = new Dictionary<string, string[]>
        {
            {
                DesktopLayout, new[]
                {
                    "script ~/Scripts/jquery-report-3.8.0.js",
                    "script ~/Scripts/jquery-migrate-3.6.0.js",
                    "script ~/Scripts/jquery.validationEngine-manager-3.0.0.js",
                    "script ~/Scripts/jquery.validationEngine-manager-compat.js",
                    "script ~/Scripts/jquery.validationEngine-en.js",
                    "script ~/Scripts/jquery.numeric.js",
                    "script ~/Scripts/jquery.maskedinput-manager-1.3.js",
                    "script ~/Scripts/jquery-ui-report-1.13.3.js",
                    "script ~/Scripts/jquery.Epi.Survey.Components.js",
                    "script ~/Scripts/CheckCodeEngineV1.js",
                    "script ~/Scripts/jquery.PreventEnter.js",
                    "script ~/Scripts/idle-timer.js",
                    "script ~/Scripts/jquery-ui-sliderAccess.js",
                    "script ~/Scripts/jquery-ui-timepicker-addon-manager.js",
                    "script ~/Scripts/jquery.idletimeout.js",
                    "script ~/Scripts/jquery.idletimer.js",
                    "script ~/Scripts/Print.js",
                    "style  ~/Content/css/awesomplete.css",
                    "script ~/Scripts/awesomplete.js",
                    "style  ~/Content/css/page.css",
                    "style  ~/Content/css/validationEngine.jquery.css",
                    "style  ~/Content/css/jquery-ui-manager/jquery-ui.min.css",
                    "script https://www.google.com/recaptcha/api.js",
                    "style  ~/Content/css/epistyle.css",
                    "style  ~/Content/css/epistyle_controls.css",
                    "style  ~/Content/css/epistyle-blue.css",
                    "style  ~/Content/css/epistyle-blue_controls.css",
                }
            },
            {
                MobileLayout, new[]
                {
                    "style  ~/Content/Site.Mobile.css",
                    "style  ~/Content/css/MobilePage.css",
                    "style  ~/Content/css/validationEngine.jquery.Mobile.css",
                    "style  ~/Content/css/TabletEpiStyle.css",
                    "style  ~/Content/css/awesomplete.css",
                    "style  ~/Content/css/jquery-ui-manager/jquery-ui.min.css",
                    "script ~/Scripts/mobileautocomplete.js",
                    "script ~/Scripts/jquery-report-3.8.0.js",
                    "script ~/Scripts/jquery-migrate-3.6.0.js",
                    "script ~/Scripts/jquery-ui-report-1.13.3.js",
                    "script ~/Scripts/mobile-dialogs.js",
                    "script ~/Scripts/jquery.validationEngine-manager-3.0.0.js",
                    "script ~/Scripts/jquery.validationEngine-manager-compat.js",
                    "script ~/Scripts/jquery.validationEngine-en.js",
                    "script ~/Scripts/jquery.numeric.js",
                    "script ~/Scripts/jquery.maskedinput-manager-1.3.js",
                    "script ~/Scripts/jquery.Epi.Survey.Components.js",
                    "script ~/Scripts/CheckCodeEngineV1.js",
                    "script ~/Scripts/jquery.PreventEnter.js",
                    "script ~/Scripts/jquery-ui-sliderAccess.js",
                    "script ~/Scripts/jquery.tools.min.js",
                    "style  ~/Content/css/MobileEpiStyle.css",
                    "style  ~/Content/css/mobile-epistyle-blue.css",
                    "style  ~/Content/css/mobile-native.css",
                }
            },
            {
                SurveyManagerLayout, new[]
                {
                    "script ~/Scripts/jquery-report-3.8.0.js",
                    "script ~/Scripts/jquery-migrate-3.6.0.js",
                    "script ~/Scripts/jquery.validationEngine-manager-3.0.0.js",
                    "script ~/Scripts/jquery.validationEngine-manager-compat.js",
                    "script ~/Scripts/jquery.validationEngine-en.js",
                    "script ~/Scripts/jquery.numeric.js",
                    "script ~/Scripts/jquery.maskedinput-manager-1.3.js",
                    "script ~/Scripts/jquery-ui-report-1.13.3.js",
                    "script ~/Scripts/jquery.Epi.Survey.Components.js",
                    "script ~/Scripts/CheckCodeEngine.js",
                    "script ~/Scripts/jquery.PreventEnter.js",
                    "script ~/Scripts/idle-timer.js",
                    "script ~/Scripts/jquery-ui-sliderAccess.js",
                    "script ~/Scripts/jquery-ui-timepicker-addon-manager.js",
                    "script ~/Scripts/jquery.idletimeout.js",
                    "script ~/Scripts/jquery.idletimer.js",
                    "script ~/Scripts/Print.js",
                    "script ~/Scripts/awesomplete.js",
                    "style  ~/Content/css/validationEngine.jquery.css",
                    "style  ~/Content/css/jquery-ui-manager/jquery-ui.min.css",
                    "style  https://fonts.googleapis.com/css?family=Material+Icons|Material+Icons+Outlined|Material+Icons+Two+Tone|Material+Icons+Round|Material+Icons+Sharp",
                    "style  ~/Content/css/epiwebsurvey_admin.css",
                    "style  ~/Content/css/bootstrap.min.css",
                    "script ~/Scripts/jquery.tools.min.js",
                }
            },
            {
                // The older local jQuery/jQuery UI stack remains inside a Razor comment.
                ReportLayout, new[]
                {
                    "script ~/Scripts/jquery-report-3.8.0.js",
                    "script ~/Scripts/jquery-migrate-3.6.0.js",
                    "script ~/Scripts/jquery-ui-report-1.13.3.js",
                    "style  ~/Content/css/bootstrap.min.css",
                    "script ~/Scripts/jquery.tools.min.js",
                    "script ~/Scripts/bootstrapV4.min.js",
                }
            },
        };

        // Header comment of a jQuery core build, e.g. "/*! jQuery v1.6.3" or "/*!\n * jQuery JavaScript Library v1.7.1".
        private static readonly Regex JQueryCoreHeader = new Regex(@"^\s*/\*!?[\s*]*jQuery (?:JavaScript Library )?v(?<version>\d+\.\d+\.\d+)");

        private static IList<AssetReference> AssetsOf(string layout)
        {
            return ViewAssetReferences.ScriptsAndStylesheets(WebProject.Read(layout));
        }

        private static IList<AssetReference> AssetsInAllViews()
        {
            return WebProject.AllViews()
                .SelectMany(view => ViewAssetReferences.ScriptsAndStylesheets(WebProject.Read(view)))
                .ToList();
        }

        private static IList<MediaAssetReference> MediaAssetsInAllViews()
        {
            return WebProject.AllViews()
                .SelectMany(view => ViewAssetReferences.MediaReferences(WebProject.Read(view), view))
                .ToList();
        }

        private static IList<string> CssImports(IEnumerable<AssetReference> stylesheets)
        {
            return stylesheets
                .Where(asset => asset.IsAppRelative && asset.Kind == AssetKind.Stylesheet)
                .SelectMany(asset => ViewAssetReferences.CssImports(asset.Url))
                .Where(path => path.StartsWith("~/", StringComparison.Ordinal))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static string AppRelativePath(MediaAssetReference reference)
        {
            return reference.Kind == MediaAssetKind.RootRelative ? "~" + reference.Value : reference.Value;
        }

        private static IList<string> AllMissingLocalReferences()
        {
            var references = new List<string>();
            foreach (string view in WebProject.AllViews())
            {
                string source = WebProject.Read(view);
                references.AddRange(ViewAssetReferences.ScriptsAndStylesheets(source)
                    .Where(asset => asset.IsAppRelative)
                    .Select(asset => view + ":" + asset.Line + " " + asset.Url));
                references.AddRange(ViewAssetReferences.AppRelativeFiles(source)
                    .Select(reference => view + ":" + reference.Value + " " + reference.Key));

                foreach (AssetReference stylesheet in ViewAssetReferences.ScriptsAndStylesheets(source)
                    .Where(asset => asset.IsAppRelative && asset.Kind == AssetKind.Stylesheet))
                {
                    references.AddRange(ViewAssetReferences.CssImports(stylesheet.Url)
                        .Where(path => path.StartsWith("~/", StringComparison.Ordinal))
                        .Select(path => view + ":" + stylesheet.Line + " " + path));
                }
            }

            return references.Where(reference => !WebProject.FileExists(PathFromReference(reference))).ToList();
        }

        private static string PathFromReference(string reference)
        {
            return reference.Substring(reference.LastIndexOf(' ') + 1);
        }

        private static IList<string> OrphanedBrowserAssets()
        {
            ISet<string> referenced = new HashSet<string>(
                AssetsInAllViews().Where(asset => asset.IsAppRelative).Select(asset => asset.Url),
                StringComparer.OrdinalIgnoreCase);
            foreach (string view in WebProject.AllViews())
            {
                foreach (KeyValuePair<string, int> reference in ViewAssetReferences.AppRelativeFiles(WebProject.Read(view)))
                {
                    referenced.Add(reference.Key);
                }
            }

            foreach (string import in CssImports(AssetsInAllViews()))
            {
                referenced.Add(import);
            }

            return WebProject.BrowserAssetFiles().Where(path => !referenced.Contains(path)).ToList();
        }

        [TestCaseSource(nameof(Layouts))]
        public void Then_Scripts_And_Stylesheets_Load_In_The_Characterized_Order(string layout)
        {
            Assert.That(AssetsOf(layout).Select(asset => asset.ToString()), Is.EqualTo(ExpectedLoadOrder[layout]));
        }

        [Test]
        public void Then_Mobile_Layout_Uses_Native_Controls_And_Does_Not_Load_jQuery_Mobile()
        {
            string layout = WebProject.Read(MobileLayout);
            string project = System.IO.File.ReadAllText(System.IO.Path.Combine(WebProject.Root, "Epi.Web.csproj"));
            ISet<string> content = WebProject.CsprojContentItems();
            string[] retiredAssets =
            {
                "~/Content/css/jqm-datebox.css",
                "~/Content/css/jquery.mobile.datebox-1.0.1.css",
                "~/Content/css/jquery.mobile.simpledialog.min.css",
                "~/Content/css/jquery.simpledialog.0.1.css",
                "~/Content/jquery.mobile-1.0b3.css",
                "~/Content/jquery.mobile-1.0b3.min.css",
                "~/Content/jquery.mobile-1.1.1.css",
                "~/Content/jquery.mobile-1.1.1.min.css",
                "~/Content/jquery.mobile.structure-1.1.1.css",
                "~/Content/jquery.mobile.structure-1.1.1.min.css",
                "~/Content/jquery.mobile.theme-1.1.1.css",
                "~/Content/jquery.mobile.theme-1.1.1.min.css",
                "~/Scripts/jqm-datebox.core.js",
                "~/Scripts/jqm-datebox.mode.flipbox.js",
                "~/Scripts/jqm-docs.js",
                "~/Scripts/jquery.mobile-1.0b3.js",
                "~/Scripts/jquery.mobile-1.0b3.min.js",
                "~/Scripts/jquery.mobile-1.1.1.js",
                "~/Scripts/jquery.mobile-1.1.1.min.js",
                "~/Scripts/jquery.mobile.datebox-1.0.1.js",
                "~/Scripts/jquery.mobile.simpledialog.min.js",
                "~/Scripts/jquery.mobile.simpledialog2.min.js",
                "~/Scripts/jquery.simpledialog.0.1.min.js"
            };

            Assert.That(layout, Does.Contain("Scripts/mobile-dialogs.js"));
            Assert.That(layout, Does.Contain("Content/css/mobile-native.css"));
            Assert.That(layout, Does.Not.Contain("jquery.mobile"));
            Assert.That(layout, Does.Not.Contain("datebox"));
            Assert.That(layout, Does.Not.Contain("simpledialog"));
            Assert.That(project, Does.Not.Contain("<PackageReference Include=\"jquery.mobile\""));
            foreach (string asset in retiredAssets)
            {
                Assert.That(WebProject.FileExists(asset), Is.False, asset);
                Assert.That(content.Contains(asset), Is.False, asset);
            }
        }

        [Test]
        public void Then_Retired_Browser_Packages_Bundles_And_Assets_Are_Not_Published()
        {
            string project = System.IO.File.ReadAllText(System.IO.Path.Combine(WebProject.Root, "Epi.Web.csproj"));
            string packageVersions = System.IO.File.ReadAllText(System.IO.Path.Combine(WebProject.Root, "..", "Directory.Packages.props"));
            string bundles = WebProject.Read("~/App_Start/BundleConfig.cs");
            string[] packages =
            {
                "bootstrap",
                "jQuery",
                "jQuery.UI.Combined",
                "jQuery.Validation",
                "jQuery.vsdoc",
                "Microsoft.jQuery.Unobtrusive.Ajax",
                "Microsoft.jQuery.Unobtrusive.Validation",
            };
            string[] retiredAssets =
            {
                "~/Content/bootstrap-theme.css",
                "~/Content/bootstrap-theme.css.map",
                "~/Content/bootstrap-theme.min.css",
                "~/Content/bootstrap-theme.min.css.map",
                "~/Content/bootstrap.css",
                "~/Content/bootstrap.css.map",
                "~/Content/bootstrap.min.css",
                "~/Content/bootstrap.min.css.map",
                "~/Content/css/jquery-ui-1.8.16.custom.css",
                "~/Content/themes/base/jquery.ui.accordion.css",
                "~/Content/themes/base/jquery.ui.all.css",
                "~/Content/themes/base/jquery.ui.autocomplete.css",
                "~/Content/themes/base/jquery.ui.base.css",
                "~/Content/themes/base/jquery.ui.button.css",
                "~/Content/themes/base/jquery.ui.core.css",
                "~/Content/themes/base/jquery.ui.datepicker.css",
                "~/Content/themes/base/jquery.ui.dialog.css",
                "~/Content/themes/base/jquery.ui.progressbar.css",
                "~/Content/themes/base/jquery.ui.resizable.css",
                "~/Content/themes/base/jquery.ui.selectable.css",
                "~/Content/themes/base/jquery.ui.slider.css",
                "~/Content/themes/base/jquery.ui.tabs.css",
                "~/Content/themes/base/jquery.ui.theme.css",
                "~/README.jQuery.vsdoc.txt",
                "~/Scripts/jquery-1.5.1.js",
                "~/Scripts/jquery-1.5.1.min.js",
                "~/Scripts/jquery-1.6.2.min.js",
                "~/Scripts/jquery-1.6.3-vsdoc.js",
                "~/Scripts/jquery-1.6.3.js",
                "~/Scripts/jquery-1.6.3.min.js",
                "~/Scripts/jquery-1.6.min.js",
                "~/Scripts/jquery-1.7.1.js",
                "~/Scripts/jquery-1.9.1.intellisense.js",
                "~/Scripts/jquery-1.9.1.js",
                "~/Scripts/jquery-1.9.1.min.js",
                "~/Scripts/jquery-1.9.1.min.map",
                "~/Scripts/jquery-ui-1.8.12.js",
                "~/Scripts/jquery-ui-1.8.12.min.js",
                "~/Scripts/jquery-ui-1.8.16.custom.min.js",
                "~/Scripts/jquery.js",
                "~/Scripts/jquery.ui.all.css",
                "~/Scripts/jquery.unobtrusive-ajax.js",
                "~/Scripts/jquery.unobtrusive-ajax.min.js",
                "~/Scripts/jquery.validate-vsdoc.js",
                "~/Scripts/jquery.validate.js",
                "~/Scripts/jquery.validate.min.js",
                "~/Scripts/jquery.validate.unobtrusive.js",
                "~/Scripts/jquery.validate.unobtrusive.min.js",
                "~/Scripts/bootstrap.js",
                "~/Scripts/bootstrap.min.js",
                "~/fonts/glyphicons-halflings-regular.eot",
                "~/fonts/glyphicons-halflings-regular.svg",
                "~/fonts/glyphicons-halflings-regular.ttf",
                "~/fonts/glyphicons-halflings-regular.woff",
                "~/fonts/glyphicons-halflings-regular.woff2",
            };
            ISet<string> content = WebProject.CsprojContentItems();

            foreach (string package in packages)
            {
                Assert.That(project, Does.Not.Contain("<PackageReference Include=\"" + package + "\""));
                Assert.That(packageVersions, Does.Not.Contain("<PackageVersion Include=\"" + package + "\""));
            }

            Assert.That(bundles, Does.Not.Contain("~/bundles/jquery"));
            Assert.That(bundles, Does.Not.Contain("~/bundles/jqueryui"));
            Assert.That(bundles, Does.Not.Contain("~/bundles/jqueryval"));
            Assert.That(bundles, Does.Not.Contain("~/Content/themes/base/css"));
            foreach (string asset in retiredAssets)
            {
                Assert.That(WebProject.FileExists(asset), Is.False, asset);
                Assert.That(content.Contains(asset), Is.False, asset);
            }
        }

        [Test]
        public void Then_Every_Local_Script_And_Stylesheet_Reference_Across_Views_Exists_On_Disk()
        {
            var local = AssetsInAllViews().Where(asset => asset.IsAppRelative).ToList();
            var paths = local.Select(asset => asset.Url)
                .Concat(CssImports(local))
                .ToList();
            var localMedia = MediaAssetsInAllViews()
                .Where(asset => asset.Kind == MediaAssetKind.AppRelative || asset.Kind == MediaAssetKind.RootRelative)
                .ToList();

            Assert.That(paths, Is.Not.Empty);
            Assert.That(paths.Where(path => !WebProject.FileExists(path)), Is.Empty);
            Assert.That(localMedia.Where(asset => !WebProject.FileExists(AppRelativePath(asset))).Select(asset => asset.ToString()), Is.Empty);
        }

        [Test]
        public void Then_Every_Literal_UrlContent_Reference_Resolves()
        {
            var missing = WebProject.AllViews()
                .SelectMany(view => ViewAssetReferences.AppRelativeFiles(WebProject.Read(view))
                    .Where(reference => !WebProject.FileExists(reference.Key))
                    .Select(reference => view + ":" + reference.Value + " " + reference.Key))
                .ToList();

            Assert.That(missing, Is.Empty);
        }

        [Test]
        public void Then_Every_Local_Script_And_Stylesheet_Reference_Is_Published_As_Project_Content()
        {
            ISet<string> content = WebProject.CsprojContentItems();

            var local = AssetsInAllViews().Where(asset => asset.IsAppRelative).ToList();
            var unpublished = local.Select(asset => asset.Url)
                .Concat(CssImports(local))
                .Where(path => !content.Contains(path));
            var unpublishedMedia = MediaAssetsInAllViews()
                .Where(asset => asset.Kind == MediaAssetKind.AppRelative || asset.Kind == MediaAssetKind.RootRelative)
                .Where(asset => !content.Contains(AppRelativePath(asset)))
                .Select(asset => asset.ToString())
                .ToList();

            Assert.That(unpublished, Is.Empty);
            Assert.That(unpublishedMedia, Is.Empty);
        }

        [Test]
        public void Then_Every_Existing_Literal_UrlContent_Asset_Is_Published_As_Project_Content()
        {
            ISet<string> content = WebProject.CsprojContentItems();
            var unpublished = WebProject.AllViews()
                .SelectMany(view => ViewAssetReferences.AppRelativeFiles(WebProject.Read(view)))
                .Select(reference => reference.Key)
                .Where(WebProject.FileExists)
                .Where(path => !content.Contains(path));

            Assert.That(unpublished, Is.Empty);
        }

        [Test]
        public void Then_External_Asset_Urls_Are_Identified_Separately_From_Local_Assets()
        {
            var external = AssetsInAllViews().Where(asset => !asset.IsAppRelative).ToList();

            Assert.That(external.Select(asset => asset.Url), Is.EquivalentTo(new[]
            {
                "https://www.google.com/recaptcha/api.js",
                "https://fonts.googleapis.com/css?family=Material+Icons|Material+Icons+Outlined|Material+Icons+Two+Tone|Material+Icons+Round|Material+Icons+Sharp",
            }));

            var externalMedia = MediaAssetsInAllViews().Where(asset => asset.Kind == MediaAssetKind.External).Select(asset => asset.ToString());
            Assert.That(externalMedia, Is.Empty, "No active external image or media attributes are currently present in views.");
        }

        [Test]
        public void Then_Integrity_Metadata_Is_Tracked_Separately_For_All_View_Assets()
        {
            var integrity = AssetsInAllViews().Where(asset => asset.HasIntegrity).Select(asset => asset.Url);

            Assert.That(integrity, Is.EqualTo(new[]
            {
                "~/Scripts/xlsx-0.20.3.full.min.js",
            }));
            Assert.That(
                WebProject.Read("~/Views/SurveyManager/Index.cshtml"),
                Does.Contain("integrity=\"sha384-EnyY0/GSHQGSxSgMwaIPzSESbqoOLSexfnSMN2AP+39Ckmn92stwABZynq1JyzdT\" crossorigin=\"anonymous\""));
        }

        [TestCase(DesktopLayout, new[] { "3.8.0" })]
        [TestCase(MobileLayout, new[] { "3.8.0" })]
        [TestCase(SurveyManagerLayout, new[] { "3.8.0" })]
        [TestCase(ReportLayout, new[] { "3.8.0" })]
        public void Then_Local_jQuery_Core_Versions_Match_The_Loaded_File_Headers(string layout, string[] expectedVersions)
        {
            var versions = AssetsOf(layout)
                .Where(asset => asset.IsAppRelative && asset.Kind == AssetKind.Script)
                .Select(asset => JQueryCoreHeader.Match(WebProject.Read(asset.Url)))
                .Where(match => match.Success)
                .Select(match => match.Groups["version"].Value);

            Assert.That(versions, Is.EqualTo(expectedVersions));
        }

        [Test]
        public void Then_No_Layout_References_Legacy_jQuery_Core()
        {
            var legacy = AssetsInAllViews()
                .Where(asset => asset.Kind == AssetKind.Script &&
                    asset.Url.StartsWith("~/Scripts/jquery-1.", StringComparison.OrdinalIgnoreCase))
                .Select(asset => asset.Url)
                .ToList();

            Assert.That(legacy, Is.Empty);
        }

        [Test]
        public void Then_No_Local_Asset_Is_Missing_Across_Views_And_Stylesheet_Imports()
        {
            Assert.That(AllMissingLocalReferences(), Is.Empty);
        }

        [Test]
        public void Then_Both_Mobile_Themes_Can_Load_Their_Local_Background_Images()
        {
            var content = WebProject.CsprojContentItems();
            foreach (string theme in new[] { "MobileEpiStyle.css", "mobile-epistyle-blue.css" })
            {
                string path = "~/Content/css/" + theme;
                string css = Regex.Replace(WebProject.Read(path), @"/\*.*?\*/", "", RegexOptions.Singleline);
                var stylesheet = new Uri("https://example.test" + path.Substring(1));
                var images = Regex.Matches(css, @"url\(\s*['""]?(?<path>[^)'""]+)['""]?\s*\)", RegexOptions.IgnoreCase)
                    .Cast<Match>().Select(match => new Uri(stylesheet, match.Groups["path"].Value.Trim()))
                    .Where(uri => uri.Host == stylesheet.Host)
                    .Select(uri => "~" + uri.AbsolutePath).Distinct().ToList();
                Assert.That(images, Is.Not.Empty, theme);
                Assert.That(images.Where(image => !WebProject.FileExists(image) || !content.Contains(image)), Is.Empty, theme);
            }
        }

        // Relative media URLs are retained by location and value; their route-relative base cannot be resolved from a view file.
        [Test]
        public void Then_Dynamic_And_Relative_Media_References_Are_Classified_Separately()
        {
            var dynamicUrlContent = WebProject.AllViews()
                .SelectMany(view => ViewAssetReferences.DynamicUrlContentLines(WebProject.Read(view))
                    .Select(line => view + ":" + line))
                .ToList();
            var dynamicAttributes = WebProject.AllViews()
                .SelectMany(view => ViewAssetReferences.DynamicAssetAttributes(WebProject.Read(view), view))
                .ToList();
            var applicationRoot = WebProject.AllViews()
                .SelectMany(view => ViewAssetReferences.UrlContentLiterals(WebProject.Read(view))
                    .Where(reference => reference.Key == "~")
                    .Select(reference => view + ":" + reference.Value + " " + reference.Key))
                .ToList();
            var dynamicMedia = MediaAssetsInAllViews()
                .Where(reference => reference.Kind == MediaAssetKind.Dynamic)
                .Select(reference => reference.ToString());
            var relativeMedia = MediaAssetsInAllViews()
                .Where(reference => reference.Kind == MediaAssetKind.Relative)
                .Select(reference => reference.ToString());
            var quotedExamples = ViewAssetReferences.MediaReferences(
                "<script>var html = \"<img src=\\\"~/Content/images/double.png\\\">\";</script><img src='~/Content/images/single.png'>",
                "~/Views/AssetParserFixture.cshtml").ToList();

            Assert.That(dynamicUrlContent, Is.EquivalentTo(new[]
            {
                "~/Views/Home/Index.cshtml:142",
                "~/Views/Home/Index.Mobile.cshtml:182",
                "~/Views/Shared/FooterPartial.cshtml:31",
            }));
            Assert.That(dynamicAttributes, Is.EquivalentTo(new[]
            {
                "~/Views/Shared/OmniturePartial.cshtml:4 script src",
                "~/Views/Shared/OmniturePartial.cshtml:5 script src",
                "~/Views/Shared/OmniturePartial.cshtml:30 img src",
            }));
            Assert.That(applicationRoot, Is.EquivalentTo(new[]
            {
                "~/Views/FormResponse/Index.Mobile.cshtml:207 ~",
            }));
            Assert.That(dynamicMedia, Is.EquivalentTo(new[]
            {
                "~/Views/Shared/OmniturePartial.cshtml:30 img.src=\"@ViewBag.Omniture.MetricUrl\"",
            }));
            Assert.That(relativeMedia, Is.EquivalentTo(RelativeMediaInUnselectedViews));
            Assert.That(quotedExamples.Select(reference => reference.Value), Is.EqualTo(new[]
            {
                "~/Content/images/double.png",
                "~/Content/images/single.png",
            }));
            Assert.That(quotedExamples.Select(reference => reference.Quote), Is.EqualTo(new[] { '"', '\'' }));
        }

        [Test]
        public void Then_Status_And_Navigation_Images_Stay_Under_The_Application_On_Short_And_Deep_Routes()
        {
            const string app = "/synthetic-app";
            var routes = new RouteCollection();
            RouteConfig.RegisterRoutes(routes);
            foreach (string route in new[] { "EIWST/DataService", "EIWST/DataService/test", "Survey/test", "Survey/test/1", "Survey/test/1/false" })
            {
                var context = new FakeHttpContext("http://localhost" + app + "/" + route, ControllerTestContext.DesktopUserAgent, false, app);
                var data = routes.GetRouteData(context);
                Assert.That(data, Is.Not.Null, route);
                Assert.That(data.Values["action"], Is.EqualTo("Index"), route);
                string controller = route.Split('/')[0];
                Assert.That(data.Values["controller"], Is.EqualTo(controller), route);
                var helpers = new UrlHelper(new RequestContext(context, data));
                foreach (string view in controller == "Survey" ? new[] { "Index", "Index.Mobile" } : new[] { "Index" })
                {
                    var images = ViewAssetReferences.AppRelativeFiles(WebProject.Read("~/Views/" + controller + "/" + view + ".cshtml"))
                        .Select(asset => asset.Key).Where(path => path.StartsWith("~/Content/images/", StringComparison.Ordinal));
                    var expected = controller == "EIWST" ? new[] { "button_check.png", "error1.png", "sign_warning.png" }
                        : view == "Index.Mobile" ? new[] { "root.png", "uplevel.png", "button_check.png" } : new[] { "root.png", "uplevel.png" };
                    var urls = images.Select(image => new Uri(context.Request.Url, helpers.Content(image)).AbsolutePath);
                    Assert.That(expected.Select(name => app + "/Content/images/" + name), Is.SubsetOf(urls.ToArray()), route + " " + view);
                }
            }
        }

        [Test]
        public void Then_Unreferenced_Local_JavaScript_And_Stylesheets_Match_The_Orphan_Snapshot()
        {
            Assert.That(OrphanedBrowserAssets(), Is.EquivalentTo(KnownOrphanedBrowserAssets));
        }
    }
}
