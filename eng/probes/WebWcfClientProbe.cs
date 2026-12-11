using System;
using System.Net;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using System.ServiceModel;
#if !WEB_ENTER
using System.ServiceModel.Channels;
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
        if (args.Length != 4 || !int.TryParse(args[3], out port))
        {
            Console.Error.WriteLine("Expected a survey ID, response ID, certificate thumbprint, and port.");
            return 1;
        }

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
        var request = new OrganizationRequest();

        ExpectAccessDenied<TContract>(binding, endpoint, null, request, invoke);
        string wrongKey = (sharedKey[0] == '0' ? "1" : "0") + sharedKey.Substring(1);
        ExpectAccessDenied<TContract>(binding, endpoint, wrongKey, request, invoke);

        OrganizationResponse response = InvokeManager(binding, endpoint, sharedKey, request, invoke);
        if (response == null || response.Message != "Invalid Admin Key")
            throw new InvalidOperationException(servicePath + " did not return the expected safe synthetic response.");
        Console.WriteLine("PASS: hosted " + servicePath + " executes GetOrganizationNames with the shared key and rejects missing or incorrect keys");
    }

    private static void ExpectAccessDenied<TContract>(
        BasicHttpBinding binding,
        EndpointAddress endpoint,
        string sharedKey,
        OrganizationRequest request,
        Func<TContract, OrganizationResponse> invoke)
        where TContract : class
    {
        try
        {
            InvokeManager(binding, endpoint, sharedKey, request, invoke);
            throw new InvalidOperationException(endpoint.Uri.AbsolutePath + " accepted a missing or incorrect shared key.");
        }
        catch (FaultException ex)
        {
            if (!ex.Message.Contains("Access denied."))
                throw new InvalidOperationException(endpoint.Uri.AbsolutePath + " returned an unexpected authorization fault.", ex);
        }
    }

    private static OrganizationResponse InvokeManager<TContract>(
        BasicHttpBinding binding,
        EndpointAddress endpoint,
        string sharedKey,
        OrganizationRequest request,
        Func<TContract, OrganizationResponse> invoke)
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
#endif
}
