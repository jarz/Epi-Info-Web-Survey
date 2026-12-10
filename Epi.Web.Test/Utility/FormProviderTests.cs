using System;
using System.Globalization;
using System.Linq;
using Epi.Web.MVC.Test.Fakes;
using Epi.Web.MVC.Utility;
using MvcDynamicForms;
using MvcDynamicForms.Fields;
using NUnit.Framework;

namespace Epi.Web.MVC.Test.Utility
{
    /// <summary>
    /// Server-rendered survey markup used by the mobile controls and browser validation assets.
    /// </summary>
    [TestFixture]
    public class FormProviderTests
    {
        private static Form BuildForm(bool isMobile, string requiredFieldsList = "", params Tuple<string, string>[] answers)
        {
            return FormProvider.GetForm(SurveyFixtures.SurveyInfoDto(), 1, SurveyFixtures.SurveyAnswer(1, requiredFieldsList, answers), isMobile);
        }

        [Test]
        public void Desktop_Form_Uses_Desktop_Field_Types()
        {
            Form form = BuildForm(isMobile: false);

            Assert.That(form.IsMobile, Is.False);
            Assert.That(form.Fields["textbox1"], Is.TypeOf<TextBox>());
            Assert.That(form.Fields["labelone"], Is.TypeOf<Literal>());
            Assert.That(form.Fields["multiline"], Is.TypeOf<TextArea>());
            Assert.That(form.Fields["numerictextbox"], Is.TypeOf<NumericTextBox>());
        }

        [Test]
        public void Mobile_Form_Uses_Mobile_Field_Types_And_Wrapper()
        {
            Form form = BuildForm(isMobile: true);

            Assert.That(form.IsMobile, Is.True);
            Assert.That(form.FormWrapperClass, Is.EqualTo("MvcDynamicMobileForm"));
            Assert.That(form.Fields, Has.Count.EqualTo(7));
            Assert.That(form.Fields["textbox1"], Is.TypeOf<MobileTextBox>());
            Assert.That(form.Fields["labelone"], Is.TypeOf<MobileLiteral>());
            Assert.That(form.Fields["multiline"], Is.TypeOf<MobileTextArea>());
            Assert.That(form.Fields["numerictextbox"], Is.TypeOf<MobileNumericTextBox>());
        }

        [Test]
        public void Saved_Responses_Populate_Field_Values()
        {
            Form form = BuildForm(false, "", Tuple.Create("TextBox2", "synthetic answer"));

            Assert.That(((InputField)form.Fields["textbox2"]).Response, Is.EqualTo("synthetic answer"));
        }

        [Test]
        public void Response_Form_State_Is_Copied_To_The_Form()
        {
            Form form = BuildForm(false, "textbox1");

            Assert.That(form.RequiredFieldsList, Is.EqualTo("textbox1"));
            Assert.That(form.HiddenFieldsList, Is.Empty);
        }

        [Test]
        public void Validate_Flags_Empty_Required_Fields_Only()
        {
            Form form = BuildForm(false, "", Tuple.Create("TextBox2", "synthetic answer"));

            bool isValid = form.Validate("textbox1,textbox2");

            var textBox1 = (InputField)form.Fields["textbox1"];
            var textBox2 = (InputField)form.Fields["textbox2"];
            var multiline = (InputField)form.Fields["multiline"];
            Assert.That(isValid, Is.False);
            Assert.That(textBox1.Required, Is.True);
            Assert.That(textBox1.Error, Is.EqualTo(textBox1.RequiredMessage));
            Assert.That(textBox2.Required, Is.True);
            Assert.That(textBox2.Error, Is.Null.Or.Empty);
            Assert.That(multiline.Required, Is.False);
        }

        [Test]
        public void Validate_Passes_When_Nothing_Is_Required()
        {
            Form form = BuildForm(false);

            Assert.That(form.Validate(""), Is.True);
            Assert.That(form.InputFields.All(f => !f.Required), Is.True);
        }

        [TestCase(false, "en-US")]
        [TestCase(true, "en-US")]
        [TestCase(false, "fr-FR")]
        [TestCase(true, "fr-FR")]
        public void Numeric_Validation_Preserves_Inclusive_Bounds_And_Zero(bool isMobile, string culture)
        {
            CultureInfo previousCulture = CultureInfo.CurrentCulture;
            CultureInfo previousUiCulture = CultureInfo.CurrentUICulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
                NumericTextBox field = isMobile ? new MobileNumericTextBox() : new NumericTextBox();
                field.Lower = "-1.5";
                field.Upper = "2.5";
                field.Required = true;

                foreach (string value in new[] { "-1.51", "2.51", "not a number" })
                {
                    field.Response = value;
                    Assert.That(field.Validate(), Is.False, value);
                    Assert.That(field.Error, Is.Not.Null.And.Not.Empty, value);
                }
                foreach (string value in new[] { "-1.5", "0", "2.5" })
                {
                    field.Response = value;
                    Assert.That(field.Validate(), Is.True, value);
                    Assert.That(field.Error, Is.Null.Or.Empty, "a corrected answer must clear the earlier error");
                    Assert.That(field.Response, Is.EqualTo(value), "validation must not change a valid answer");
                }
            }
            finally
            {
                CultureInfo.CurrentCulture = previousCulture;
                CultureInfo.CurrentUICulture = previousUiCulture;
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Numeric_Validation_Handles_Empty_Masked_And_ReadOnly_Answers(bool isMobile)
        {
            NumericTextBox field = isMobile ? new MobileNumericTextBox() : new NumericTextBox();
            foreach (string value in new[] { null, "", ".", "1_" })
            {
                field.Required = true;
                field.Response = value;
                Assert.That(field.Validate(), Is.False, "required answer: " + value);
                Assert.That(field.Error, Is.EqualTo(field.RequiredMessage));
                Assert.That(field.Response, Is.Empty);

                field.Required = false;
                Assert.That(field.Validate(), Is.True, "optional answer: " + value);
                Assert.That(field.Error, Is.Null.Or.Empty);
            }

            field.Required = true;
            Assert.That(field.Validate(), Is.False);
            field.ReadOnly = true;
            Assert.That(field.Validate(), Is.True, "a read-only field must not block submission");
            Assert.That(field.Required, Is.False);
            Assert.That(field.Error, Is.Null.Or.Empty);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Text_Validation_Clears_Errors_After_Correction_And_ReadOnly_Change(bool isMobile)
        {
            TextBox field = isMobile ? new MobileTextBox() : new TextBox();
            field.Required = true;
            field.RegularExpression = "^[A-Z]{2}[0-9]{2}$";
            field.RegexMessage = "Use two letters followed by two digits";

            Assert.That(field.Validate(), Is.False);
            Assert.That(field.Error, Is.EqualTo(field.RequiredMessage));
            field.Response = "AB1";
            Assert.That(field.Validate(), Is.False);
            Assert.That(field.Error, Is.EqualTo(field.RegexMessage));
            field.Response = "AB12";
            Assert.That(field.Validate(), Is.True);
            Assert.That(field.Error, Is.Null.Or.Empty);

            field.Response = "";
            Assert.That(field.Validate(), Is.False);
            field.ReadOnly = true;
            Assert.That(field.Validate(), Is.True);
            Assert.That(field.Required, Is.False);
            Assert.That(field.Error, Is.Null.Or.Empty);
        }

        [Test]
        public void Desktop_Html_Uses_Fixed_Size_Wrapper_And_ValidationEngine_Classes()
        {
            Form form = BuildForm(false);
            form.Validate("textbox1");

            string html = form.RenderHtml();

            Assert.That(form.FormWrapperClass, Is.Not.EqualTo("MvcDynamicMobileForm"));
            Assert.That(html, Does.Contain("class=\"" + form.FormWrapperClass + "\""));
            Assert.That(html, Does.Contain("width:" + form.Width + "px;"));
            Assert.That(html, Does.Not.Contain("data-role=\"fieldcontain\""));
            Assert.That(html, Does.Contain("validate[required]"));
        }

        [Test]
        public void Mobile_Html_Uses_Native_Markup_Without_jQuery_Mobile_Attributes()
        {
            Form form = BuildForm(true);

            string html = form.RenderHtml();

            Assert.That(html, Does.Contain("class=\"MvcDynamicMobileForm\""));
            Assert.That(html, Does.Not.Contain("data-role="));
            Assert.That(html, Does.Not.Contain("data-ajax="));
            Assert.That(html, Does.Contain("width:auto;height:auto;"));
        }

        [Test]
        public void Mobile_Date_And_Time_Fields_Render_Native_Required_Controls()
        {
            var date = new MobileDatePicker
            {
                Key = "date",
                Prompt = "Date",
                Required = true,
                Response = "2024-06-07"
            };
            var time = new MobileTimePicker
            {
                Key = "time",
                Prompt = "Time",
                Required = true,
                Value = "09:12:34"
            };

            string dateHtml = date.RenderHtml();
            string timeHtml = time.RenderHtml();

            Assert.That(dateHtml, Does.Contain("type=\"date\""));
            Assert.That(dateHtml, Does.Contain("value=\"2024-06-07\""));
            Assert.That(dateHtml, Does.Contain("required=\"required\""));
            Assert.That(timeHtml, Does.Contain("type=\"time\""));
            Assert.That(timeHtml, Does.Contain("step=\"1\""));
            Assert.That(timeHtml, Does.Contain("value=\"09:12:34\""));
            Assert.That(timeHtml, Does.Contain("required=\"required\""));

            var systemDate = new MobileDatePicker
            {
                Key = "systemDate",
                Prompt = "System date",
                Response = "SYSTEMDATE"
            };
            string systemDateHtml = systemDate.RenderHtml();

            Assert.That(systemDateHtml, Does.Contain("value=\"" + DateTime.Now.ToString("yyyy-MM-dd") + "\""));
        }
    }
}
