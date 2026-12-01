using System;
using System.Collections.Generic;
using Epi.Web.Common.Message;
using Epi.Web.MVC.DataServiceClient;
using Epi.Web.MVC.Repositories.Core;

namespace Epi.Web.MVC.Repositories
{
    public class OrganizationAccountRepository : IOrganizationAccountRepository
    {
        private readonly IDataService _dataService;

        public OrganizationAccountRepository(IDataService dataService)
        {
            _dataService = dataService;
        }

        public OrganizationAccountResponse CreateAccount(OrganizationAccountRequest request)
        {
            return _dataService.CreateAccount(request);
        }

        public OrganizationAccountResponse GetStateList(OrganizationAccountRequest request)
        {
            return _dataService.GetStateList(request);
        }

        public OrganizationAccountResponse GetUserOrgId(OrganizationAccountRequest request)
        {
            return _dataService.GetUserOrgId(request);
        }

        public OrganizationAccountResponse GetOrg(OrganizationAccountRequest request)
        {
            return _dataService.GetOrganization(request);
        }

        public List<Common.DTO.SurveyInfoDTO> GetList(Criterion criterion = null)
        {
            throw new NotImplementedException();
        }

        public Common.DTO.SurveyInfoDTO Get(int id)
        {
            throw new NotImplementedException();
        }

        public int GetCount(Criterion criterion = null)
        {
            throw new NotImplementedException();
        }

        public void Insert(Common.DTO.SurveyInfoDTO item)
        {
            throw new NotImplementedException();
        }

        public void Update(Common.DTO.SurveyInfoDTO item)
        {
            throw new NotImplementedException();
        }

        public void Delete(int id)
        {
            throw new NotImplementedException();
        }

        List<SurveyInfoResponse> IRepository<SurveyInfoResponse>.GetList(Criterion criterion)
        {
            throw new NotImplementedException();
        }

        SurveyInfoResponse IRepository<SurveyInfoResponse>.Get(int id)
        {
            throw new NotImplementedException();
        }

        public void Insert(SurveyInfoResponse item)
        {
            throw new NotImplementedException();
        }

        public void Update(SurveyInfoResponse item)
        {
            throw new NotImplementedException();
        }
    }
}
