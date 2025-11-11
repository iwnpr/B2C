using System;
using System.Xml;

namespace Domain.Models
{
    public class Settings
    {
        private string _humanFirstName;
        private string _humanMiddleName;
        private string _humanLastName;
        private DateTime _humanBirthDate;

        private string _documentSeries;
        private string _documentNumber;
        private DateTime _documentDate;

        private readonly XmlDocument _settings;

        private bool _accountConfirmed;
        private bool _emailConfirmed;
        private bool _phoneConfirmed;
        private DeliveryMethodType _deliveryMethod = DeliveryMethodType.Email;
        private int _timezone;  // Москва GMT+3
        private bool _newsletters;
        private string _language;
        private string _trafficLight;
        private string _tempPassword;
        private bool _isPasswordTemporary;
        private DateTime _trafficLightTimestamp;
        private string _scoring;
        private string _role;

        public string InnerXml => _settings.InnerXml;

        #region Constructors

        public Settings()
        {
            _settings = new XmlDocument();
            ModelInit();
        }

        public Settings(XmlDocument settings)
        {
            _settings = settings;
            ModelInit();
        }

        public Settings(string settings)
        {
            _settings = new XmlDocument();
            _settings.LoadXml(settings);
            ModelInit();
        }
        #endregion

        public string HumanFirstName
        {
            get => _humanFirstName;
            set
            {
                _humanFirstName = value;

                var titleElement = _settings.DocumentElement.SelectSingleNode("/settings[1]/title");

                var nameAttribute = titleElement.Attributes["name"];
                nameAttribute.Value = _humanFirstName;
            }
        }

        public string HumanMiddleName
        {
            get => _humanMiddleName;
            set
            {
                _humanMiddleName = value;

                var titleElement = _settings.DocumentElement.SelectSingleNode("/settings[1]/title");

                var patronymicAttribute = titleElement.Attributes["patronymic"];
                patronymicAttribute.Value = _humanMiddleName;
            }
        }

        public string HumanLastName
        {
            get => _humanLastName;
            set
            {
                _humanLastName = value;

                var titleElement = _settings.DocumentElement.SelectSingleNode("/settings[1]/title");

                var surnameAttribute = titleElement.Attributes["surname"];
                surnameAttribute.Value = _humanLastName;
            }
        }

        public DateTime HumanBirthDate
        {
            get => _humanBirthDate;
            set
            {
                _humanBirthDate = value;

                var titleElement = _settings.DocumentElement.SelectSingleNode("/settings[1]/title");

                var birthdateAttribute = titleElement.Attributes["birth-date"];
                birthdateAttribute.Value = _humanBirthDate.ToString("dd.MM.yyyy");
            }
        }

        public string DocumentSeries
        {
            get => _documentSeries;
            set
            {
                _documentSeries = value;

                var documentElement = _settings.DocumentElement.SelectSingleNode("/settings[1]/document");

                var seriesAttribute = documentElement.Attributes["series"];
                seriesAttribute.Value = _documentSeries;
            }
        }

        public string DocumentNumber
        {
            get => _documentNumber;
            set
            {
                _documentNumber = value;

                var documentElement = _settings.DocumentElement.SelectSingleNode("/settings[1]/document");

                var numberAttribute = documentElement.Attributes["number"];
                numberAttribute.Value = _documentNumber;
            }
        }

        public DateTime DocumentDate
        {
            get => _documentDate;
            set
            {
                _documentDate = value;

                var documentElement = _settings.DocumentElement.SelectSingleNode("/settings[1]/document");

                var issueAttribute = documentElement.Attributes["issue-date"];
                issueAttribute.Value = _documentDate.ToString("dd.MM.yyyy");
            }
        }

        public bool AccountConfirmed
        {
            get => _accountConfirmed;
            set
            {
                _accountConfirmed = value;

                var accountConfirmedAttribute = _settings.DocumentElement.Attributes["account-confirmed"];
                accountConfirmedAttribute.Value = _accountConfirmed.ToString();
            }
        }



        public bool EmailConfirmed
        {
            get => _emailConfirmed;
            set
            {
                _emailConfirmed = value;

                var emailConfirmedAttribute = _settings.DocumentElement.Attributes["email-confirmed"];
                emailConfirmedAttribute.Value = _emailConfirmed.ToString();
            }
        }

        public bool PhoneConfirmed
        {
            get => _phoneConfirmed;
            set
            {
                _phoneConfirmed = value;

                var phoneConfirmedAttribute = _settings.DocumentElement.Attributes["phone-confirmed"];
                phoneConfirmedAttribute.Value = _phoneConfirmed.ToString();
            }
        }

        public DeliveryMethodType DeliveryMethod
        {
            get => _deliveryMethod;
            set
            {
                _deliveryMethod = value;

                var deliveryMethodAttribute = _settings.DocumentElement.Attributes["delivery-method"];
                deliveryMethodAttribute.Value = _deliveryMethod == DeliveryMethodType.Phone ? "Phone" : "Email";
            }
        }

        public int Timezone
        {
            get => _timezone;
            set
            {
                _timezone = value;

                var timezoneAttribute = _settings.DocumentElement.Attributes["timezone"];
                timezoneAttribute.Value = _timezone.ToString();
            }
        }

        public bool Newsletters
        {
            get => _newsletters;
            set
            {
                _newsletters = value;

                var newslettersAttribute = _settings.DocumentElement.Attributes["newsletters"];
                newslettersAttribute.Value = _newsletters.ToString();
            }
        }

        public string TrafficLight
        {
            get => _trafficLight;
            set
            {
                _trafficLight = value;

                var trafficLightAttribute = _settings.DocumentElement.Attributes["traffic-light"];
                trafficLightAttribute.Value = _trafficLight;
            }
        }

        public string TempPassword
        {
            get => _tempPassword;
            set
            {
                _tempPassword = value;

                var tempPasswordAttribute = _settings.DocumentElement.Attributes["temp-password"];
                tempPasswordAttribute.Value = _tempPassword;
            }
        }


        public bool IsPasswordTemporary
        {
            get => _isPasswordTemporary;
            set
            {
                _isPasswordTemporary = value;

                var isPasswordTemporaryAttribute = _settings.DocumentElement.Attributes["is-password-temporary"];
                isPasswordTemporaryAttribute.Value = _isPasswordTemporary.ToString();
            }
        }

        public DateTime TrafficLightTimestamp
        {
            get => _trafficLightTimestamp;
            set
            {
                _trafficLightTimestamp = value;

                var trafficLightTimestampAttribute = _settings.DocumentElement.Attributes["traffic-light-timestamp"];
                trafficLightTimestampAttribute.Value = _trafficLightTimestamp.ToString();
            }
        }

        public string Scorring
        {
            get => _scoring;
            set
            {
                _scoring = value;

                var scoringAttribute = _settings.DocumentElement.Attributes["scoring"];
                scoringAttribute.Value = _scoring;
            }
        }

        public string Language
        {
            get => _language;
            set
            {
                _language = value;

                var langAttribute = _settings.DocumentElement.Attributes["lang"];
                langAttribute.Value = _language;
            }
        }

        public string Role
        {
            get => _role;
            set
            {
                _role = value;

                var roleAttribute = _settings.DocumentElement.Attributes["role"];
                roleAttribute.Value = _role;
            }
        }

        /// <summary>
        /// Инициирует поля класса и добавляет недостающие елементы в XML
        /// </summary>
        private void ModelInit()
        {
            if (_settings.DocumentElement == null)
            {
                var settingsElement = _settings.CreateElement("settings");
                _settings.AppendChild(settingsElement);
            }

            var accountConfirmedAttribute = _settings.DocumentElement.Attributes["account-confirmed"];
            if (accountConfirmedAttribute == null)
            {
                accountConfirmedAttribute = _settings.CreateAttribute("account-confirmed");
                accountConfirmedAttribute.Value = AccountConfirmed.ToString();
                _settings.DocumentElement.Attributes.Append(accountConfirmedAttribute);
            }
            else
            {
                AccountConfirmed = bool.Parse(accountConfirmedAttribute.Value);
            }

            var emailConfirmedAttribute = _settings.DocumentElement.Attributes["email-confirmed"];
            if (emailConfirmedAttribute == null)
            {
                emailConfirmedAttribute = _settings.CreateAttribute("email-confirmed");
                emailConfirmedAttribute.Value = EmailConfirmed.ToString();
                _settings.DocumentElement.Attributes.Append(emailConfirmedAttribute);
            }
            else
            {
                EmailConfirmed = bool.Parse(emailConfirmedAttribute.Value);
            }

            var phoneConfirmedAttribute = _settings.DocumentElement.Attributes["phone-confirmed"];
            if (phoneConfirmedAttribute == null)
            {
                phoneConfirmedAttribute = _settings.CreateAttribute("phone-confirmed");
                phoneConfirmedAttribute.Value = PhoneConfirmed.ToString();
                _settings.DocumentElement.Attributes.Append(phoneConfirmedAttribute);
            }
            else
            {
                PhoneConfirmed = bool.Parse(phoneConfirmedAttribute.Value);
            }

            var deliveryMethodAttribute = _settings.DocumentElement.Attributes["delivery-method"];
            if (deliveryMethodAttribute == null)
            {
                deliveryMethodAttribute = _settings.CreateAttribute("delivery-method");
                deliveryMethodAttribute.Value = DeliveryMethod == DeliveryMethodType.Phone ? "Phone" : "Email";
                _settings.DocumentElement.Attributes.Append(deliveryMethodAttribute);
            }
            else
            {
                DeliveryMethod = deliveryMethodAttribute.Value == "Phone" ? DeliveryMethodType.Phone : DeliveryMethodType.Email;
            }

            var timezoneAttribute = _settings.DocumentElement.Attributes["timezone"];
            if (timezoneAttribute == null)
            {
                timezoneAttribute = _settings.CreateAttribute("timezone");
                timezoneAttribute.Value = 3.ToString(); // Default city (GMT+3)
                _settings.DocumentElement.Attributes.Append(timezoneAttribute);
            }
            else
            {
                Timezone = int.Parse(timezoneAttribute.Value);
            }

            var newslettersAttribute = _settings.DocumentElement.Attributes["newsletters"];
            if (newslettersAttribute == null)
            {
                newslettersAttribute = _settings.CreateAttribute("newsletters");
                newslettersAttribute.Value = Newsletters.ToString();
                _settings.DocumentElement.Attributes.Append(newslettersAttribute);
            }
            else
            {
                Newsletters = bool.Parse(newslettersAttribute.Value);
            }

            var langAttribute = _settings.DocumentElement.Attributes["lang"];
            if (langAttribute == null)
            {
                langAttribute = _settings.CreateAttribute("lang");
                langAttribute.Value = Language;
                _settings.DocumentElement.Attributes.Append(langAttribute);
            }
            else
            {
                Language = langAttribute.Value;
            }

            var trafficLightAttribute = _settings.DocumentElement.Attributes["traffic-light"];
            if (trafficLightAttribute == null)
            {
                trafficLightAttribute = _settings.CreateAttribute("traffic-light");
                trafficLightAttribute.Value = "none";
                _settings.DocumentElement.Attributes.Append(trafficLightAttribute);
            }
            else
            {
                TrafficLight = trafficLightAttribute.Value;
            }

            var tempPasswordAttribute = _settings.DocumentElement.Attributes["temp-password"];
            if (tempPasswordAttribute == null)
            {
                tempPasswordAttribute = _settings.CreateAttribute("temp-password");
                tempPasswordAttribute.Value = "";
                _settings.DocumentElement.Attributes.Append(tempPasswordAttribute);
            }
            else
            {
                TempPassword = tempPasswordAttribute.Value;
            }

            var isPasswordTemporaryAttribute = _settings.DocumentElement.Attributes["is-password-temporary"];
            if (isPasswordTemporaryAttribute == null)
            {
                isPasswordTemporaryAttribute = _settings.CreateAttribute("is-password-temporary");
                isPasswordTemporaryAttribute.Value = IsPasswordTemporary.ToString();
                _settings.DocumentElement.Attributes.Append(isPasswordTemporaryAttribute);
            }
            else
            {
                IsPasswordTemporary = bool.Parse(isPasswordTemporaryAttribute.Value);
            }

            var trafficLightTimestampAttribute = _settings.DocumentElement.Attributes["traffic-light-timestamp"];
            if (trafficLightTimestampAttribute == null)
            {
                trafficLightTimestampAttribute = _settings.CreateAttribute("traffic-light-timestamp");
                trafficLightTimestampAttribute.Value = TrafficLightTimestamp.ToString();
                _settings.DocumentElement.Attributes.Append(trafficLightTimestampAttribute);
            }
            else
            {
                TrafficLightTimestamp = trafficLightTimestampAttribute.Value == null ? DateTime.MinValue : DateTime.Parse(trafficLightTimestampAttribute.Value);
            }

            var scoringAttribute = _settings.DocumentElement.Attributes["scoring"];
            if (scoringAttribute == null)
            {
                scoringAttribute = _settings.CreateAttribute("scoring");
                scoringAttribute.Value = "none";
                _settings.DocumentElement.Attributes.Append(scoringAttribute);
            }
            else
            {
                Scorring = scoringAttribute.Value;
            }

            var roleAttribute = _settings.DocumentElement.Attributes["role"];
            if (roleAttribute == null)
            {
                roleAttribute = _settings.CreateAttribute("role");
                roleAttribute.Value = Role;
                _settings.DocumentElement.Attributes.Append(roleAttribute);
            }
            else
            {
                Role = roleAttribute.Value;
            }

            // Обработка елемента title
            var titleElement = _settings.DocumentElement.SelectSingleNode("/settings[1]/title");
            if (titleElement == null)
            {
                titleElement = _settings.CreateElement("title");
                _settings.DocumentElement.AppendChild(titleElement);
            }

            var nameAttribute = titleElement.Attributes["name"];
            if (nameAttribute == null)
            {
                nameAttribute = _settings.CreateAttribute("name");
                nameAttribute.Value = _humanFirstName;
                titleElement.Attributes.Append(nameAttribute);
            }
            else
            {
                _humanFirstName = nameAttribute.Value;
            }

            var patronymicAttribute = titleElement.Attributes["patronymic"];
            if (patronymicAttribute == null)
            {
                patronymicAttribute = _settings.CreateAttribute("patronymic");
                patronymicAttribute.Value = _humanMiddleName;
                titleElement.Attributes.Append(patronymicAttribute);
            }
            else
            {
                _humanMiddleName = patronymicAttribute.Value;
            }

            var surnameAttribute = titleElement.Attributes["surname"];
            if (surnameAttribute == null)
            {
                surnameAttribute = _settings.CreateAttribute("surname");
                surnameAttribute.Value = _humanLastName;
                titleElement.Attributes.Append(surnameAttribute);
            }
            else
            {
                _humanLastName = surnameAttribute.Value;
            }

            var birthdateAttribute = titleElement.Attributes["birth-date"];
            if (birthdateAttribute == null)
            {
                birthdateAttribute = _settings.CreateAttribute("birth-date");
                birthdateAttribute.Value = _humanBirthDate.ToString("dd.MM.yyyy");
                titleElement.Attributes.Append(birthdateAttribute);
            }
            else
            {
                _humanBirthDate = DateTime.Parse(birthdateAttribute.Value);
            }

            // Обработка елемента document
            var documentElement = _settings.DocumentElement.SelectSingleNode("/settings[1]/document");
            if (documentElement == null)
            {
                documentElement = _settings.CreateElement("document");
                _settings.DocumentElement.AppendChild(documentElement);
            }

            var seriesAttribute = documentElement.Attributes["series"];
            if (seriesAttribute == null)
            {
                seriesAttribute = _settings.CreateAttribute("series");
                seriesAttribute.Value = _documentSeries;
                documentElement.Attributes.Append(seriesAttribute);
            }
            else
            {
                _documentSeries = seriesAttribute.Value;
            }

            var numberAttribute = documentElement.Attributes["number"];
            if (numberAttribute == null)
            {
                numberAttribute = _settings.CreateAttribute("number");
                numberAttribute.Value = _documentNumber;
                documentElement.Attributes.Append(numberAttribute);
            }
            else
            {
                _documentNumber = numberAttribute.Value;
            }

            var issuedateAttribute = documentElement.Attributes["issue-date"];
            if (issuedateAttribute == null)
            {
                issuedateAttribute = _settings.CreateAttribute("issue-date");
                issuedateAttribute.Value = _documentDate.ToString("dd.MM.yyyy");
                documentElement.Attributes.Append(issuedateAttribute);
            }
            else
            {
                _documentDate = DateTime.Parse(issuedateAttribute.Value);
            }
        }
    }
}
