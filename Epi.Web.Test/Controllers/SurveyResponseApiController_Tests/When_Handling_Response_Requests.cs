using System;
using System.Net;
using System.Net.Http;
using System.Text;
using Epi.Web.Common.BusinessObject;
using Epi.Web.Common.Message;
using Epi.Web.Controllers;
using Epi.Web.MVC.Models;
using Epi.Web.MVC.Repositories.Core;
using NUnit.Framework;
using System.Web.Http;
using System.Web.Http.Routing;

namespace Epi.Web.MVC.Test.Controllers.SurveyResponseApiController_Tests
{
    [TestFixture]
    public class When_Handling_Response_Requests
    {
        private static readonly Guid SurveyId = new Guid("12345678-9abc-4def-8012-3456789abcde");
        private static readonly Guid OrgKey = new Guid("22345678-9abc-4def-8012-3456789abcde");
        private static readonly Guid PublisherKey = new Guid("32345678-9abc-4def-8012-3456789abcde");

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
                throw new NotImplementedException();
            }
        }
    }
}
