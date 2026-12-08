using System;
using System.Data;
using Microsoft.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using Domain.Abstract;
using Domain.Data;
using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Domain.Concrete
{
    public class UsersRepository : IUsersRepository
    {
        private readonly BureauUsersContext _context;
        private readonly ILogger<UsersRepository> _logger;

        #region Constructors
        public UsersRepository(BureauUsersContext context, ILogger<UsersRepository> logger)
        {
            _context = context;
            _logger = logger;
        }
        #endregion

        /// <summary>
        /// Список организаций
        /// </summary>
        public IQueryable<TdLegalPersons> LegalPersons => _context.TdLegalPersons;


        /// <summary>
        /// Список физ. лиц
        /// </summary>
        public IQueryable<TdNaturalPersons> NaturalPersons => _context.TdNaturalPersons;

        /// <summary>
        /// Сохранение информации по физ лицу в БД
        /// </summary>
        /// <param name="naturalPersons">Изменяемая запись</param>
        /// <returns></returns>
        public async Task<int> SaveNaturalPersonAsync(TdNaturalPersons naturalPersons)
        {
            var dbEntry = await _context.TdNaturalPersons.FindAsync(naturalPersons.KeyId);

            if (dbEntry != null)
            {
                dbEntry.Login = naturalPersons.Login;
                dbEntry.Password = naturalPersons.Password;
                dbEntry.Surname = naturalPersons.Surname;
                dbEntry.Name = naturalPersons.Name;
                dbEntry.Patronymic = naturalPersons.Patronymic;
                dbEntry.Caption = naturalPersons.Caption;
                dbEntry.EmailAddress = naturalPersons.EmailAddress;
                dbEntry.MobilePhoneNumber = naturalPersons.MobilePhoneNumber;
                dbEntry.Settings = naturalPersons.Settings;
                dbEntry.AccessLevel = naturalPersons.AccessLevel;

                dbEntry.AccessLevelNavigation = naturalPersons.AccessLevelNavigation;
                dbEntry.LegalPerson = naturalPersons.LegalPerson;
            }
            else
            {
                naturalPersons.KeyId = 0;
                _context.TdNaturalPersons.Add(naturalPersons);
            }

            return await _context.SaveChangesAsync();
        }


        public IQueryable<TrAccessLevel> AccessLevels => _context.TrAccessLevel;


        /// <summary>
        /// Сохранение идентификации
        /// </summary>
        /// <param name="npSubjectInfo"></param>
        /// <param name="userId"></param>
        /// <param name="eventTypeId"></param>
        /// <param name="userTypeId"></param>
        /// <returns></returns>
        /*На входе:
        <request source-id="0" update-personal-dates="1" mobile-phone-number="9999999999" user-id="2060793" identification-result="OK">
            <NaturalPersonSubject BirthDate="13051978">
                <Title LastName="Лазарева" FirstName="Ирина" MiddleName="Игоревна" />
                <IdentificationDocument DocTypeID="1" DocSer="4444" DocNum="666666" DocDate="19.09.2003" />
                <Phone ID="1" Text="Мобильный телефон" Number="9999999999" />
            </NaturalPersonSubject>
        </request>
        */
        public async Task InsertUserIdentificationAsync(string npSubjectInfo, long userId, short eventTypeId, short userTypeId)
        {
            XmlDocument npInfo = new XmlDocument();
            npInfo.LoadXml(npSubjectInfo);

            var userPhone = npInfo.SelectSingleNode("//NaturalPersonSubject//Phone").Attributes["Number"].Value;
            var message = $"<request source-id=\"0\" update-personal-dates=\"1\" mobile-phone-number=\"{userPhone}\" user-id=\"{userId}\" identification-result=\"OK\" " +
                          $"event-type-id=\"{eventTypeId}\" user-type-id=\"{userTypeId}\" >{npSubjectInfo}</request>";

            var connection = (SqlConnection) _context.Database.GetDbConnection();
            connection.Open();
            try
            {
                using (var command = new SqlCommand("[dbo].[pex_npInsertIdentification]", connection)
                    {CommandType = CommandType.StoredProcedure})
                {
                    command.Parameters.Add("identificationXml", SqlDbType.Xml).Value = message;
                    await command.ExecuteNonQueryAsync();
                }
            }
            finally { connection.Close(); }
        }

        public async Task InsertEsiaUserIdentificationAsync(string message, long userId)
        {
            var connection = (SqlConnection)_context.Database.GetDbConnection();
            connection.Open();
            try
            {
                using (var command = new SqlCommand("[dbo].[pex_npInsertIdentification]", connection)
                    { CommandType = CommandType.StoredProcedure })
                {
                    command.Parameters.Add("identificationXml", SqlDbType.Xml).Value = message;
                    await command.ExecuteNonQueryAsync();
                }
            }
            finally { connection.Close(); }
        }
        
        public async Task<long?> GetHumanIdByUserIdAsync(long userId)
        {
            var requestDocument = new XDocument(new XDeclaration("1.0", "utf-8", null),
                new XElement("request",
                    new XAttribute("user-id", $"{userId}")));

            var connection = (SqlConnection)_context.Database.GetDbConnection();
            try
            {
                connection.Open();
                using (var command = new SqlCommand("\"pex_getHumanIdByUserId\"", connection)
                {
                    CommandType = CommandType.StoredProcedure,
                    CommandTimeout = 20000
                })
                {
                    command.Parameters.Add("request", SqlDbType.Xml).Value = requestDocument.ToString();
                    var responseXml = XDocument.Load(await command.ExecuteXmlReaderAsync());
                    var humanId = responseXml.Root?.Attribute("hid")?.Value;
                    if (humanId == null)
                        return null;
                    else
                        return Convert.ToInt64(humanId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при получении идентификатора физического лица для пользователя {UserId}.", userId);
                return null;
            }
            finally
            {
                connection.Close();
            }
        }
    }
}
