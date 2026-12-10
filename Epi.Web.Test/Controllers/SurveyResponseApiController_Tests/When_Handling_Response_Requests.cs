using System;
using System.Net;
using System.Net.Http;
using System.Text;
using Epi.Web.Common.BusinessObject;
using Epi.Web.Common.Message;
using Epi.Web.Controllers;
using Epi.Web.MVC.MessageHandlers;
using Epi.Web.MVC.Models;
using Epi.Web.MVC.Repositories.Core;
using Epi.Web.MVC.Resolver;
using Epi.Web.MVC.Test.Fakes;
using Microsoft.Practices.Unity;
using NUnit.Framework;
using System.Web.Http;
using System.Web.Http.Routing;
using System.Web.Routing;

namespace Epi.Web.MVC.Test.Controllers.SurveyResponseApiController_Tests
{
    [TestFixture]
    public class When_Handling_Response_Requests
    {
        private static readonly Guid SurveyId = new Guid("12345678-9abc-4def-8012-3456789abcde");
        private static readonly Guid OrgKey = new Guid("22345678-9abc-4def-8012-3456789abcde");
        private static readonly Guid PublisherKey = new Guid("32345678-9abc-4def-8012-3456789abcde");
        private const string UnknownSurveyId = "42345678-9abc-4def-8012-3456789abcde";

        [Test]
        public void Post_Returns_Created_With_Location_And_Repository_Context()
        {
            var repository = new FakeSurveyResponseApiRepository
            {
                CreateResult = new PreFilledAnswerResponse { SurveyResponseID = "created-response" }
            };
            using (var request = CreateRequest(repository, HttpMethod.Post,
                       "{\"ResponseId\":\"request-response\",\"Name\":\"Synthetic response\"}", out var controller))
            using (var response = controller.PostSurveyAnswer(request))
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
                Assert.That(response.Headers.Location, Is.Not.Null);
                Assert.That(response.Headers.Location.AbsolutePath, Does.EndWith("/api/SurveyResponseApi/created-response"));
                Assert.That(repository.CreatedResponse.SurveyId, Is.EqualTo(SurveyId));
                Assert.That(repository.CreatedResponse.OrgKey, Is.EqualTo(OrgKey));
                Assert.That(repository.CreatedResponse.PublisherKey, Is.EqualTo(PublisherKey));
                Assert.That(repository.CreatedResponse.SurveyQuestionAnswerListField["Name"], Is.EqualTo("Synthetic response"));
            }
        }

        [TestCase("Created", HttpStatusCode.Created)]
        [TestCase("Updated", HttpStatusCode.OK)]
        public void Put_Returns_Status_And_Location_From_Repository_Result(string resultStatus, HttpStatusCode expectedStatus)
        {
            var repository = new FakeSurveyResponseApiRepository
            {
                UpdateResult = new PreFilledAnswerResponse
                {
                    SurveyResponseID = "updated-response",
                    Status = resultStatus
                }
            };
            using (var request = CreateRequest(repository, HttpMethod.Put,
                       "{\"id\":\"request-response\",\"Name\":\"Updated response\"}", out var controller))
            using (var response = controller.Put(request))
            {
                Assert.That(response.StatusCode, Is.EqualTo(expectedStatus));
                Assert.That(response.Headers.Location, Is.Not.Null);
                Assert.That(response.Headers.Location.AbsolutePath, Does.EndWith("/api/SurveyResponseApi/updated-response"));
                Assert.That(repository.UpdatedResponse.SurveyId, Is.EqualTo(SurveyId));
                Assert.That(repository.UpdatedResponse.OrgKey, Is.EqualTo(OrgKey));
                Assert.That(repository.UpdatedResponse.PublisherKey, Is.EqualTo(PublisherKey));
                Assert.That(repository.UpdatedResponseId, Is.EqualTo("request-response"));
            }
        }

        [Test]
        public void Delete_Returns_Ok_And_Removes_The_Requested_Response()
        {
            var repository = new FakeSurveyResponseApiRepository();
            using (var request = CreateRequest(repository, HttpMethod.Delete,
                       "{\"responseid\":\"response-to-delete\"}", out var controller))
            using (var response = controller.Delete(request))
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(repository.RemovedResponseId, Is.EqualTo("response-to-delete"));
            }
        }

        [TestCase("Post")]
        [TestCase("Put")]
        [TestCase("Delete")]
        public void Endpoints_Reject_Malformed_Json(string action)
        {
            var repository = new FakeSurveyResponseApiRepository();
            using (var request = CreateRequest(repository, GetMethod(action), "{", out var controller))
            using (var response = Invoke(action, controller, request))
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.UnsupportedMediaType));
                Assert.That(repository.CreatedResponse, Is.Null);
                Assert.That(repository.UpdatedResponse, Is.Null);
                Assert.That(repository.RemovedResponseId, Is.Null);
            }
        }

        [TestCase("Post")]
        [TestCase("Put")]
        [TestCase("Delete")]
        public void Endpoints_Reject_Null_Json(string action)
        {
            var repository = new FakeSurveyResponseApiRepository();
            using (var request = CreateRequest(repository, GetMethod(action), "null", out var controller))
            using (var response = Invoke(action, controller, request))
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.UnsupportedMediaType));
                Assert.That(repository.CreatedResponse, Is.Null);
                Assert.That(repository.UpdatedResponse, Is.Null);
                Assert.That(repository.RemovedResponseId, Is.Null);
            }
        }

        [TestCase("Post")]
        [TestCase("Put")]
        [TestCase("Delete")]
        public void Endpoints_Reject_Json_Without_Response_Identity(string action)
        {
            var repository = new FakeSurveyResponseApiRepository();
            using (var request = CreateRequest(repository, GetMethod(action), "{\"Name\":\"Synthetic response\"}", out var controller))
            using (var response = Invoke(action, controller, request))
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.UnsupportedMediaType));
                Assert.That(repository.CreatedResponse, Is.Null);
                Assert.That(repository.UpdatedResponse, Is.Null);
                Assert.That(repository.RemovedResponseId, Is.Null);
            }
        }

        [Test]
        public void Post_Returns_Forbidden_When_Repository_Does_Not_Create_A_Response()
        {
            var repository = new FakeSurveyResponseApiRepository
            {
                CreateResult = new PreFilledAnswerResponse()
            };
            using (var request = CreateRequest(repository, HttpMethod.Post,
                       "{\"ResponseId\":\"request-response\"}", out var controller))
            using (var response = controller.PostSurveyAnswer(request))
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            }
        }

        [Test]
        public void Put_Returns_Forbidden_When_Repository_Does_Not_Return_A_Response_Id()
        {
            var repository = new FakeSurveyResponseApiRepository
            {
                UpdateResult = new PreFilledAnswerResponse()
            };
            using (var request = CreateRequest(repository, HttpMethod.Put,
                       "{\"ResponseId\":\"request-response\"}", out var controller))
            using (var response = controller.Put(request))
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            }
        }

        [Test]
        public void Delete_Returns_Forbidden_When_Repository_Rejects_The_Response()
        {
            var repository = new FakeSurveyResponseApiRepository
            {
                RemoveException = new InvalidOperationException("Synthetic missing response")
            };
            using (var request = CreateRequest(repository, HttpMethod.Delete,
                       "{\"ResponseId\":\"missing-response\"}", out var controller))
            using (var response = controller.Delete(request))
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
                Assert.That(repository.RemovedResponseId, Is.EqualTo("missing-response"));
            }
        }

        [Test]
        public void Http_Post_Uses_The_Route_And_Survey_Authentication_Handler()
        {
            var repository = new FakeSurveyResponseApiRepository
            {
                SurveyId = Guid.Empty,
                OrgKey = Guid.Empty,
                PublisherKey = Guid.Empty,
                SurveyInfo = new SurveyInfoBO
                {
                    SurveyId = SurveyId.ToString(),
                    UserPublishKey = PublisherKey,
                    OrganizationKey = OrgKey
                },
                CreateResult = new PreFilledAnswerResponse { SurveyResponseID = "http-created-response" }
            };
            using (var response = SendThroughHttp(
                       repository,
                       SurveyId.ToString(),
                       "{\"ResponseId\":\"request-response\",\"Name\":\"HTTP response\"}"))
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
                Assert.That(response.Headers.Location, Is.Not.Null);
                Assert.That(response.Headers.Location.AbsolutePath, Does.EndWith("/api/SurveyResponseApi/http-created-response"));
                Assert.That(repository.CreatedResponse.SurveyQuestionAnswerListField["Name"], Is.EqualTo("HTTP response"));
                Assert.That(repository.SurveyId, Is.EqualTo(SurveyId));
                Assert.That(repository.OrgKey, Is.EqualTo(OrgKey));
                Assert.That(repository.PublisherKey, Is.EqualTo(PublisherKey));
            }
        }

        [TestCase(null, HttpStatusCode.BadRequest)]
        [TestCase("not-a-guid", HttpStatusCode.Unauthorized)]
        [TestCase(UnknownSurveyId, HttpStatusCode.Unauthorized)]
        public void Http_Post_Rejects_Missing_Or_Invalid_Survey_Authentication(
            string surveyId,
            HttpStatusCode expectedStatus)
        {
            var repository = new FakeSurveyResponseApiRepository();
            using (var response = SendThroughHttp(
                       repository,
                       surveyId,
                       "{\"ResponseId\":\"request-response\"}"))
            {
                Assert.That(response.StatusCode, Is.EqualTo(expectedStatus));
                Assert.That(repository.CreatedResponse, Is.Null);
            }
        }

        [Test]
        public void Mvc_Routes_Omit_The_Api_Route_When_Survey_Api_Integration_Is_Disabled()
        {
            var routes = new RouteCollection();
            RouteConfig.RegisterRoutes(routes, false);

            Assert.That(routes["DefaultApi"], Is.Null);
            Assert.That(routes.GetRouteData(ApiRouteContext()), Is.Null);
        }

        [Test]
        public void Mvc_Routes_Map_The_Api_Route_When_Survey_Api_Integration_Is_Enabled()
        {
            var routes = new RouteCollection();
            RouteConfig.RegisterRoutes(routes, true);

            var data = routes.GetRouteData(ApiRouteContext());

            Assert.That(data, Is.Not.Null);
            Assert.That(data.Route, Is.SameAs(routes["DefaultApi"]));
            Assert.That(data.Values["controller"], Is.EqualTo("SurveyResponseApi"));
        }

        private static FakeHttpContext ApiRouteContext()
        {
            const string app = "/synthetic-app";
            return new FakeHttpContext("http://localhost" + app + "/api/SurveyResponseApi", ControllerTestContext.DesktopUserAgent, false, app);
        }

        private static HttpMethod GetMethod(string action)
        {
            return action == "Post" ? HttpMethod.Post : action == "Put" ? HttpMethod.Put : HttpMethod.Delete;
        }

        private static HttpResponseMessage Invoke(
            string action,
            SurveyResponseApiController controller,
            HttpRequestMessage request)
        {
            return action == "Post"
                ? controller.PostSurveyAnswer(request)
                : action == "Put"
                    ? controller.Put(request)
                    : controller.Delete(request);
        }

        private static HttpResponseMessage SendThroughHttp(
            FakeSurveyResponseApiRepository repository,
            string surveyId,
            string json)
        {
            using (var configuration = new HttpConfiguration())
            {
                var container = new UnityContainer();
                container.RegisterInstance<ISurveyResponseApiRepository>(repository);
                configuration.DependencyResolver = new UnityResolver(container);
                configuration.Routes.MapHttpRoute(
                    name: "DefaultApi",
                    routeTemplate: "api/{controller}/{id}",
                    defaults: new { id = RouteParameter.Optional });
                configuration.MessageHandlers.Add(new APIKeyHandler());

                using (var server = new HttpServer(configuration))
                using (var client = new HttpClient(server))
                using (var request = new HttpRequestMessage(HttpMethod.Post, "http://localhost/api/SurveyResponseApi"))
                {
                    request.SetConfiguration(configuration);
                    if (surveyId != null)
                    {
                        request.Headers.Add("SurveyId", surveyId);
                    }
                    request.Content = new StringContent(json, Encoding.UTF8, "application/json");
                    return client.SendAsync(request).GetAwaiter().GetResult();
                }
            }
        }

        private static HttpRequestMessage CreateRequest(
            FakeSurveyResponseApiRepository repository,
            HttpMethod method,
            string json,
            out SurveyResponseApiController controller)
        {
            var configuration = new HttpConfiguration();
            var route = configuration.Routes.MapHttpRoute(
                name: "DefaultApi",
                routeTemplate: "api/{controller}/{id}",
                defaults: new { id = RouteParameter.Optional });
            var request = new HttpRequestMessage(method, "http://localhost/api/SurveyResponseApi");
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
            request.SetConfiguration(configuration);
            request.SetRouteData(new HttpRouteData(
                route,
                new HttpRouteValueDictionary { { "controller", "SurveyResponseApi" } }));

            controller = new SurveyResponseApiController(repository)
            {
                Request = request,
                Configuration = configuration
            };
            return request;
        }

        private sealed class FakeSurveyResponseApiRepository : ISurveyResponseApiRepository
        {
            public Guid SurveyId { get; set; } = When_Handling_Response_Requests.SurveyId;
            public Guid OrgKey { get; set; } = When_Handling_Response_Requests.OrgKey;
            public Guid PublisherKey { get; set; } = When_Handling_Response_Requests.PublisherKey;
            public PreFilledAnswerResponse CreateResult { get; set; }
            public PreFilledAnswerResponse UpdateResult { get; set; }
            public Exception RemoveException { get; set; }
            public SurveyInfoBO SurveyInfo { get; set; }
            public SurveyResponseApiModel CreatedResponse { get; private set; }
            public SurveyResponseApiModel UpdatedResponse { get; private set; }
            public string UpdatedResponseId { get; private set; }
            public string RemovedResponseId { get; private set; }

            public PreFilledAnswerResponse SetSurveyAnswer(SurveyResponseApiModel item)
            {
                CreatedResponse = item;
                return CreateResult;
            }

            public void Remove(string id)
            {
                RemovedResponseId = id;
                if (RemoveException != null)
                {
                    throw RemoveException;
                }
            }

            public PreFilledAnswerResponse Update(SurveyResponseApiModel item, string responseId)
            {
                UpdatedResponse = item;
                UpdatedResponseId = responseId;
                return UpdateResult;
            }

            public SurveyInfoBO GetSurveyInfoById(string surveyId)
            {
                return SurveyInfo;
            }
        }
    }
}
