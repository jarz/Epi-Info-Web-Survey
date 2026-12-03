using System;
using System.Data;
using System.IO;
using System.Runtime.Serialization;
using Epi.Web.Common.DTO;
using Epi.Web.Common.Message;
using Epi.Web.EF;
using NUnit.Framework;

namespace Epi.Web.MVC.Test.Mapping
{
    [TestFixture]
    public class When_Mapping_Source_Tables
    {
        [Test]
        public void Then_Maps_Source_Tables_Without_An_AllowUpdate_Column()
        {
            var data = CreateSourceTableData(includeAllowUpdate: false);

            var result = Mapper.MapToSourceTableBO(data);

            Assert.That(result, Has.Count.EqualTo(1));
            Assert.That(result[0].TableName, Is.EqualTo("SyntheticAutocomplete"));
            Assert.That(result[0].TableXml, Is.EqualTo("<SourceTable />"));
            Assert.That(result[0].AllowUpdate, Is.False);
        }

        [Test]
        public void Then_Maps_AllowUpdate_When_The_Column_Is_Present()
        {
            var data = CreateSourceTableData(includeAllowUpdate: true);

            var result = Mapper.MapToSourceTableBO(data);

            Assert.That(result, Has.Count.EqualTo(1));
            Assert.That(result[0].AllowUpdate, Is.True);
        }

        [Test]
        public void Then_Source_Tables_Survive_The_Wcf_Data_Contract()
        {
            var request = RoundTrip(new SourceTablesRequest { SurveyId = "synthetic-survey" });
            var response = new SourceTablesResponse();
            response.List.Add(new SourceTableDTO { TableName = "SyntheticAutocomplete", TableXml = "<SourceTable />", AllowUpdate = true });

            var result = RoundTrip(response);

            Assert.That(request.SurveyId, Is.EqualTo("synthetic-survey"));
            Assert.That(result.List, Has.Count.EqualTo(1));
            Assert.That(result.List[0].TableName, Is.EqualTo("SyntheticAutocomplete"));
            Assert.That(result.List[0].TableXml, Is.EqualTo("<SourceTable />"));
            Assert.That(result.List[0].AllowUpdate, Is.True);
        }

        private static T RoundTrip<T>(T value)
        {
            var serializer = new DataContractSerializer(typeof(T));
            using (var stream = new MemoryStream())
            {
                serializer.WriteObject(stream, value);
                stream.Position = 0;
                return (T)serializer.ReadObject(stream);
            }
        }

        private static DataTable CreateSourceTableData(bool includeAllowUpdate)
        {
            var data = new DataTable();
            data.Columns.Add("SourceTableName", typeof(string));
            data.Columns.Add("FormId", typeof(Guid));
            data.Columns.Add("SourceTableXml", typeof(string));
            if (includeAllowUpdate)
            {
                data.Columns.Add("AllowUpdate", typeof(bool));
                data.Rows.Add("SyntheticAutocomplete", Guid.NewGuid(), "<SourceTable />", true);
            }
            else
            {
                data.Rows.Add("SyntheticAutocomplete", Guid.NewGuid(), "<SourceTable />");
            }
            return data;
        }
    }
}
