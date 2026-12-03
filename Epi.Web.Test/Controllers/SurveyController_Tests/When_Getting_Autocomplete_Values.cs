using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using System.Web.Routing;
using System.Xml.Linq;
using Epi.Web.Common.DTO;
using Epi.Web.Common.Message;
using Epi.Web.MVC.Controllers;
using Epi.Web.MVC.Test.Fakes;
using NUnit.Framework;

namespace Epi.Web.MVC.Test.Controllers.SurveyController_Tests
{
    [TestFixture]
    public class When_Getting_Autocomplete_Values
    {
        private FakeSurveyFacade _facade;
        private SurveyController _controller;
        private FakeHttpContext _httpContext;
        private string _rootSurveyId;

        [SetUp]
        public void SetUp()
        {
            _facade = new FakeSurveyFacade();
            _controller = new SurveyController(_facade);
            _rootSurveyId = "autocomplete-" + Guid.NewGuid().ToString("N");
            _httpContext = ControllerTestContext.Attach(_controller, "http://localhost/Survey/GetAutoCompleteList");
            _httpContext.Session["RootFormId"] = _rootSurveyId;
        }

        [TearDown]
        public void TearDown()
        {
            _controller.Dispose();
        }

        [Test]
        public void Then_Returns_CaseInsensitive_Distinct_Matches_From_The_Session_Survey()
        {
            _facade.SourceTables = SourceTables("Animals", "Apple", "maple", "APRICOT", "Grape", "apple", "Banana");

            var result = _controller.GetAutoCompleteList("animals", "AP", "untrusted-survey-id") as JsonResult;

            Assert.That(result, Is.Not.Null);
            Assert.That(result.JsonRequestBehavior, Is.EqualTo(JsonRequestBehavior.AllowGet));
            Assert.That((string[])result.Data, Is.EqualTo(new[] { "Apple", "maple", "APRICOT", "Grape" }));
            Assert.That(_facade.RequestedSourceTableSurveyIds, Is.EqualTo(new[] { _rootSurveyId }));
        }

        [Test]
        public void Then_Limits_Empty_Search_Results_To_Ten()
        {
            var values = Enumerable.Range(0, 12).Select(index => "Animal" + index.ToString("00")).ToArray();
            _facade.SourceTables = SourceTables("Animals", values);

            var result = _controller.GetAutoCompleteList("Animals", "") as JsonResult;

            Assert.That(result, Is.Not.Null);
            Assert.That((string[])result.Data, Is.EqualTo(values.Take(10)));
        }

        [Test]
        public void Then_Rejects_A_Missing_Survey_Session()
        {
            _httpContext.Session.Remove("RootFormId");

            var result = _controller.GetAutoCompleteList("Animals", "") as HttpStatusCodeResult;

            Assert.That(result, Is.Not.Null);
            Assert.That(result.StatusCode, Is.EqualTo(400));
            Assert.That(_facade.RequestedSourceTableSurveyIds, Is.Empty);
        }

        [Test]
        public void Then_Returns_NotFound_For_An_Unknown_Source_Table()
        {
            _facade.SourceTables = SourceTables("Animals", "Apple");

            var result = _controller.GetAutoCompleteList("MissingTable", "") as HttpStatusCodeResult;

            Assert.That(result, Is.Not.Null);
            Assert.That(result.StatusCode, Is.EqualTo(404));
        }

        [Test]
        public void Then_The_Views_Action_Url_Routes_To_The_Endpoint_From_A_Survey_Page()
        {
            const string app = "/synthetic-app";
            var routes = new RouteCollection();
            RouteConfig.RegisterRoutes(routes);
            var pageContext = new FakeHttpContext("http://localhost" + app + "/Survey/response-id/1", ControllerTestContext.DesktopUserAgent, false, app);
            var url = new UrlHelper(new RequestContext(pageContext, routes.GetRouteData(pageContext)), routes);

            string actionUrl = url.Action("GetAutoCompleteList", "Survey");

            Assert.That(actionUrl, Is.EqualTo(app + "/Survey/GetAutoCompleteList"));
            var endpointContext = new FakeHttpContext("http://localhost" + actionUrl, ControllerTestContext.DesktopUserAgent, false, app);
            var endpointRoute = routes.GetRouteData(endpointContext);
            Assert.That(endpointRoute.Values["controller"], Is.EqualTo("Survey"));
            Assert.That(endpointRoute.Values["action"], Is.EqualTo("GetAutoCompleteList"));
        }

        private static SourceTablesResponse SourceTables(string tableName, params string[] values)
        {
            var tableXml = new XDocument(
                new XElement("Source",
                    values.Select(value =>
                        new XElement("Item", new XAttribute(tableName, value)))))
                .ToString(SaveOptions.DisableFormatting);

            return new SourceTablesResponse
            {
                List = new List<SourceTableDTO>
                {
                    new SourceTableDTO { TableName = tableName, TableXml = tableXml }
                }
            };
        }
    }
}
