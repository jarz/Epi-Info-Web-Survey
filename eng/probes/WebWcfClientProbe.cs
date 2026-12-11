using System;
using System.Net;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using System.ServiceModel;
#if !WEB_ENTER
using System.ServiceModel.Channels;
using System.Collections.Generic;
using System.Linq;
using Epi.Web.Common.Message;
using Epi.Web.Common.Security;
using Epi.Web.WCF.SurveyService;
#endif
#if WEB_ENTER
using AuthenticatedClient = Epi.Web.MVC.DataServiceClient.AuthenticatedEWEDataServiceClient;
#else
using AuthenticatedClient = Epi.Web.MVC.DataServiceClient.AuthenticatedDataServiceClient;
#endif

internal static class WebWcfClientProbe
{
    private static int Main(string[] args)
    {
        int port;
#if WEB_ENTER
        if (args.Length != 4 || !int.TryParse(args[3], out port))
        {
            Console.Error.WriteLine("Expected a survey ID, response ID, certificate thumbprint, and port.");
            return 1;
        }
#else
        if (args.Length != 7 || !int.TryParse(args[3], out port))
        {
            Console.Error.WriteLine("Expected survey/response IDs, certificate thumbprint, port, organization/publisher keys, and admin key.");
            return 1;
        }
#endif

        string key = Environment.GetEnvironmentVariable("EPI_SYNTHETIC_WCF_KEY");
        if (string.IsNullOrEmpty(key))
        {
            Console.Error.WriteLine("The synthetic WCF key is missing.");
            return 1;
        }

        string thumbprint = args[2];
        ServicePointManager.ServerCertificateValidationCallback =
            delegate(object sender, X509Certificate certificate, X509Chain chain, SslPolicyErrors errors)
            {
                var request = sender as HttpWebRequest;
                return request != null && request.RequestUri.Host == "localhost" &&
                    request.RequestUri.Port == port && certificate != null &&
                    string.Equals(certificate.GetCertHashString(), thumbprint, StringComparison.OrdinalIgnoreCase);
            };

        try
        {
            var client = new AuthenticatedClient("SyntheticDataService", key);
            try
            {
                if (!client.HasResponse(args[0], args[1]))
                    throw new InvalidOperationException("The seeded response was not found.");
                if (client.HasResponse(args[0], Guid.NewGuid().ToString()))
                    throw new InvalidOperationException("An unknown response was reported as present.");
#if !WEB_ENTER
                VerifyDataServiceSurveyAnswer(client, args[1], args[5]);
#endif
                client.Close();
            }
            finally
            {
                if (client.State != CommunicationState.Closed) client.Abort();
            }
            Console.WriteLine("PASS: authenticated client reads seeded and missing responses through HTTPS WCF");

            var wrongKey = (key[0] == '0' ? "1" : "0") + key.Substring(1);
            var invalid = new AuthenticatedClient("SyntheticDataService", wrongKey);
            try
            {
                try
                {
                    invalid.HasResponse(args[0], args[1]);
                    throw new InvalidOperationException("An incorrect key was accepted.");
                }
                catch (FaultException ex)
                {
                    if (!ex.Message.Contains("Access denied.")) throw;
                }
            }
            finally
            {
                invalid.Abort();
            }
            Console.WriteLine("PASS: hosted WCF rejects the configured client with an incorrect key");

#if !WEB_ENTER
            VerifyManagerService<IManagerService>("SurveyManagerService.svc", port, key,
                service => service.GetOrganizationNames(new OrganizationRequest()));
            VerifyManagerService<IManagerServiceV2>("SurveyManagerServicev2.svc", port, key,
                service => service.GetOrganizationNames(new OrganizationRequest()));
            VerifyManagerService<IManagerServiceV3>("SurveyManagerServiceV3.svc", port, key,
                service => service.GetOrganizationNames(new OrganizationRequest()));
            VerifyManagerService<IManagerServiceV4>("SurveyManagerServiceV4.svc", port, key,
                service => service.GetOrganizationNames(new OrganizationRequest()));
            VerifySurveyInfo<IManagerService>("SurveyManagerService.svc", port, key, args[0], args[4], args[5]);
            VerifySurveyInfo<IManagerServiceV2>("SurveyManagerServicev2.svc", port, key, args[0], args[4], args[5]);
            VerifySurveyInfo<IManagerServiceV3>("SurveyManagerServiceV3.svc", port, key, args[0], args[4], args[5]);
            VerifySurveyInfo<IManagerServiceV4>("SurveyManagerServiceV4.svc", port, key, args[0], args[4], args[5]);
            VerifySurveyAnswer<IManagerService>("SurveyManagerService.svc", port, key, args[0], args[1], args[4], args[5]);
            VerifySurveyAnswer<IManagerServiceV2>("SurveyManagerServicev2.svc", port, key, args[0], args[1], args[4], args[5]);
            VerifySurveyAnswer<IManagerServiceV3>("SurveyManagerServiceV3.svc", port, key, args[0], args[1], args[4], args[5]);
            VerifySurveyAnswer<IManagerServiceV4>("SurveyManagerServiceV4.svc", port, key, args[0], args[1], args[4], args[5]);
            VerifyOrganizationInfo(port, key, args[6]);
            VerifySurveyControls<IManagerServiceV2>("SurveyManagerServicev2.svc", port, key, args[0]);
            VerifySurveyControls<IManagerServiceV3>("SurveyManagerServiceV3.svc", port, key, args[0]);
            VerifyV4OrganizationOperations(port, key, args[0], args[4]);
#endif
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            return 1;
        }
    }

#if !WEB_ENTER
    private static void VerifyDataServiceSurveyAnswer(
        AuthenticatedClient client,
        string responseId,
        string publisherKey)
    {
        var request = new SurveyAnswerRequest();
        request.ClientTag = "ABC123";
        request.Criteria.SurveyAnswerIdList.Add(responseId);
        request.Criteria.UserPublishKey = Guid.Parse(publisherKey);
        SurveyAnswerResponse response = client.GetSurveyAnswer(request);
        if (response.SurveyResponseList == null ||
            !response.SurveyResponseList.Any(answer =>
                answer.ResponseId == responseId && answer.Status == 0 && answer.XML.Contains("updated")))
            throw new InvalidOperationException("DataService did not return the seeded soft-deleted response through GetSurveyAnswer.");
        if (response.Message != "Please login and provide user credentials before accessing these methods.")
            throw new InvalidOperationException("DataService returned an unexpected login notice: " + response.Message);
        Console.WriteLine("PASS: shared-key client reads the seeded response through DataService GetSurveyAnswer (legacy login notice)");
    }

    private static void VerifyManagerService<TContract>(
        string servicePath,
        int port,
        string sharedKey,
        Func<TContract, OrganizationResponse> invoke)
        where TContract : class
    {
        string address = "https://localhost:" + port + "/mvc/" + servicePath;
        var binding = new BasicHttpBinding(BasicHttpSecurityMode.Transport);
        var endpoint = new EndpointAddress(address);

        ExpectAccessDenied<TContract>(binding, endpoint, null, invoke);
        string wrongKey = (sharedKey[0] == '0' ? "1" : "0") + sharedKey.Substring(1);
        ExpectAccessDenied<TContract>(binding, endpoint, wrongKey, invoke);

        OrganizationResponse response = InvokeManager(binding, endpoint, sharedKey, invoke);
        if (response == null || response.Message != "Invalid Admin Key")
            throw new InvalidOperationException(servicePath + " did not return the expected safe synthetic response.");
        Console.WriteLine("PASS: hosted " + servicePath + " executes GetOrganizationNames with the shared key and rejects missing or incorrect keys");
    }

    private static void ExpectAccessDenied<TContract>(
        BasicHttpBinding binding,
        EndpointAddress endpoint,
        string sharedKey,
        Func<TContract, OrganizationResponse> invoke)
        where TContract : class
    {
        try
        {
            InvokeManager(binding, endpoint, sharedKey, invoke);
            throw new InvalidOperationException(endpoint.Uri.AbsolutePath + " accepted a missing or incorrect shared key.");
        }
        catch (FaultException ex)
        {
            if (!ex.Message.Contains("Access denied."))
                throw new InvalidOperationException(endpoint.Uri.AbsolutePath + " returned an unexpected authorization fault.", ex);
        }
    }

    private static TResponse InvokeManager<TContract, TResponse>(
        BasicHttpBinding binding,
        EndpointAddress endpoint,
        string sharedKey,
        Func<TContract, TResponse> invoke)
        where TContract : class
    {
        var factory = new ChannelFactory<TContract>(binding, endpoint);
        if (sharedKey != null)
            factory.Endpoint.EndpointBehaviors.Add(new DataServiceClientAuthorizationBehavior(sharedKey));

        TContract channel = null;
        try
        {
            channel = factory.CreateChannel();
            return invoke(channel);
        }
        finally
        {
            var communicationObject = channel as ICommunicationObject;
            if (communicationObject != null && communicationObject.State != CommunicationState.Closed)
                communicationObject.Abort();
            if (factory.State != CommunicationState.Closed)
                factory.Abort();
        }
    }

    private static void VerifyOrganizationInfo(int port, string sharedKey, string adminKey)
    {
        var binding = new BasicHttpBinding(BasicHttpSecurityMode.Transport);
        var endpoint = new EndpointAddress("https://localhost:" + port + "/mvc/SurveyManagerService.svc");
        var request = new OrganizationRequest { AdminSecurityKey = Guid.Parse(adminKey) };
        OrganizationResponse response = InvokeManager<IManagerService, OrganizationResponse>(
            binding, endpoint, sharedKey, service => service.GetOrganizationInfo(request));
        if (response.OrganizationList == null || !response.OrganizationList.Any(org => org.Organization == "Synthetic organization"))
            throw new InvalidOperationException("ManagerService V1 did not return the seeded organization through GetOrganizationInfo.");
        Console.WriteLine("PASS: hosted ManagerService V1 GetOrganizationInfo returns the synthetic organization");
    }

    private static void VerifySurveyInfo<TContract>(
        string servicePath,
        int port,
        string sharedKey,
        string surveyId,
        string organizationKey,
        string publisherKey)
        where TContract : class, IManagerService
    {
        var binding = new BasicHttpBinding(BasicHttpSecurityMode.Transport);
        var endpoint = new EndpointAddress("https://localhost:" + port + "/mvc/" + servicePath);
        var request = new SurveyInfoRequest();
        request.Criteria.OrganizationKey = Guid.Parse(organizationKey);
        request.Criteria.UserPublishKey = Guid.Parse(publisherKey);
        request.Criteria.SurveyIdList.Add(surveyId);
        SurveyInfoResponse response = InvokeManager<TContract, SurveyInfoResponse>(
            binding, endpoint, sharedKey, service => service.GetSurveyInfo(request));
        if (response.SurveyInfoList == null ||
            !response.SurveyInfoList.Any(survey => survey.SurveyId == surveyId && survey.SurveyName == "Synthetic survey"))
            throw new InvalidOperationException(servicePath + " did not return the seeded survey through GetSurveyInfo.");
        Console.WriteLine("PASS: hosted " + servicePath + " GetSurveyInfo returns the synthetic survey");
    }

    private static void VerifySurveyAnswer<TContract>(
        string servicePath,
        int port,
        string sharedKey,
        string surveyId,
        string responseId,
        string organizationKey,
        string publisherKey)
        where TContract : class, IManagerService
    {
        var binding = new BasicHttpBinding(BasicHttpSecurityMode.Transport);
        var endpoint = new EndpointAddress("https://localhost:" + port + "/mvc/" + servicePath);
        var request = new SurveyAnswerRequest();
        request.Criteria.SurveyId = surveyId;
        request.Criteria.StatusId = -1;
        request.Criteria.PageNumber = -1;
        request.Criteria.PageSize = -1;
        request.Criteria.OrganizationKey = Guid.Parse(organizationKey);
        request.Criteria.UserPublishKey = Guid.Parse(publisherKey);
        SurveyAnswerResponse response = InvokeManager<TContract, SurveyAnswerResponse>(
            binding, endpoint, sharedKey, service => service.GetSurveyAnswer(request));
        if (response.SurveyResponseList == null ||
            !response.SurveyResponseList.Any(answer =>
                answer.ResponseId == responseId && answer.SurveyId == surveyId &&
                answer.Status == 0 && answer.XML.Contains("updated")))
        {
            string rows = response.SurveyResponseList == null
                ? "null"
                : string.Join("; ", response.SurveyResponseList.Select(answer =>
                    answer.ResponseId + "|" + answer.SurveyId + "|status=" + answer.Status +
                    "|xml=" + (answer.XML ?? "<null>")));
            throw new InvalidOperationException(servicePath + " returned message '" + response.Message +
                "' and response rows [" + rows + "] instead of the seeded response through GetSurveyAnswer.");
        }
        Console.WriteLine("PASS: hosted " + servicePath + " GetSurveyAnswer returns the soft-deleted synthetic response");
    }

    private static void VerifySurveyControls<TContract>(string servicePath, int port, string sharedKey, string surveyId)
        where TContract : class, IManagerServiceV2
    {
        var binding = new BasicHttpBinding(BasicHttpSecurityMode.Transport);
        var endpoint = new EndpointAddress("https://localhost:" + port + "/mvc/" + servicePath);
        var response = InvokeManager<TContract, SurveyControlsResponse>(
            binding,
            endpoint,
            sharedKey,
            service => service.GetSurveyControlList(new SurveyControlsRequest { SurveyId = surveyId }));
        if (response.SurveyControlList == null ||
            !response.SurveyControlList.Any(control => control.ControlId == "Question1" && control.ControlPrompt == "Synthetic question"))
            throw new InvalidOperationException(servicePath + " did not return the seeded Question1 control.");
        Console.WriteLine("PASS: hosted " + servicePath + " GetSurveyControlList returns the seeded question");
    }

    private static void VerifyV4OrganizationOperations(int port, string sharedKey, string surveyId, string organizationKey)
    {
        var binding = new BasicHttpBinding(BasicHttpSecurityMode.Transport);
        var endpoint = new EndpointAddress("https://localhost:" + port + "/mvc/SurveyManagerServiceV4.svc");
        var validRequest = new OrganizationRequest();
        validRequest.Organization.OrganizationKey = organizationKey;
        bool isValid = InvokeManager<IManagerServiceV4, bool>(
            binding, endpoint, sharedKey, service => service.ValidateOrganization(validRequest));
        if (!isValid)
            throw new InvalidOperationException("ManagerService V4 rejected the seeded organization key.");

        var invalidRequest = new OrganizationRequest();
        invalidRequest.Organization.OrganizationKey = Guid.NewGuid().ToString();
        bool isInvalid = InvokeManager<IManagerServiceV4, bool>(
            binding, endpoint, sharedKey, service => service.ValidateOrganization(invalidRequest));
        if (isInvalid)
            throw new InvalidOperationException("ManagerService V4 accepted an unknown organization key.");
        Console.WriteLine("PASS: hosted ManagerService V4 validates the seeded organization and rejects an unknown key");

        SurveyInfoResponse surveys = InvokeManager<IManagerServiceV4, SurveyInfoResponse>(
            binding, endpoint, sharedKey, service => service.GetAllSurveysByOrgKey(organizationKey));
        if (surveys.SurveyInfoList == null || !surveys.SurveyInfoList.Any(survey => survey.SurveyId == surveyId))
            throw new InvalidOperationException("ManagerService V4 did not list the seeded survey for its organization.");
        Console.WriteLine("PASS: hosted ManagerService V4 GetAllSurveysByOrgKey returns the seeded survey");
    }
#endif
}
