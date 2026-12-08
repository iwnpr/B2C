using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using System.Xml;
using Domain.Abstract;
using Domain.Data;
using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Domain.Concrete
{
    public class SubjectsRepository : ISubjectsRepository
    {

        private readonly BureauSubjectsContext _context;
        private readonly ILogger<SubjectsRepository> _logger;

        #region Constructors
        public SubjectsRepository(BureauSubjectsContext context, ILogger<SubjectsRepository> logger)
        {
            _context = context;
            _logger = logger;
        }
        #endregion

        public async Task<IQueryable<DbHumanModel>> GetHumansAsync(long? humanId)
        {
            if (humanId == null) return null;
            var tempBuffer = string.Empty;

            var result = new List<DbHumanModel>();

            var connection = (SqlConnection) _context.Database.GetDbConnection();
            connection.Open();
            try
            {
                using (var command =
                    new SqlCommand("SELECT [dbo].[fx_getHumanDataEx](@humanId);", connection)
                    {
                        CommandType = CommandType.Text
                    })
                {
                    command.Parameters.Add("@humanId", SqlDbType.BigInt).Value = humanId;

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            tempBuffer += reader[0];
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при получении персональных данных по идентификатору {HumanId}.", humanId);
                return null;
            }
            finally
            {
                connection.Close();
            }

            var dataXml = new XmlDocument();
            dataXml.LoadXml(tempBuffer);

            if (dataXml.DocumentElement == null || !dataXml.DocumentElement.HasAttributes) return null;

            var birthDate = DateTime.Parse(dataXml.DocumentElement.Attributes["birth-date"].Value);

            foreach (XmlElement i in dataXml.DocumentElement.SelectNodes("/human[1]/title"))
            {
                if (!i.HasAttributes) continue;
                if(!i.HasAttribute("surname")) continue;
                if (!i.HasAttribute("name")) continue;
                if (!i.HasAttribute("patronymic")) continue;
                var element = new DbHumanModel
                {
                    Surname = i.Attributes["surname"].Value,
                    Name = i.Attributes["name"].Value,
                    Patronymic = i.Attributes["patronymic"].Value,
                    BirthDate = birthDate,
                };

                if (!result.Contains(element))
                    result.Add(element);
            }

            return result.AsQueryable();
        }

        public async Task<IQueryable<DbDocumentModel>> GetDocumentsAsync(long? humanId)
        {
            var result = new List<DbDocumentModel>();
            var tempBuffer = string.Empty;

            var connection = (SqlConnection) _context.Database.GetDbConnection();
            connection.Open();
            try
            {
                using (var command =
                    new SqlCommand("SELECT [dbo].[fx_getHumanDataEx](@humanId);", connection)
                    {
                        CommandType = CommandType.Text
                    })
                {
                    command.Parameters.Add("@humanId", SqlDbType.BigInt).Value = humanId;

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            tempBuffer += reader[0];
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при получении документов по идентификатору {HumanId}.", humanId);
                return null;
            }
            finally
            {
                connection.Close();
            }

            var dataXml = new XmlDocument();
            dataXml.LoadXml(tempBuffer);

            if (dataXml.DocumentElement == null || !dataXml.DocumentElement.HasAttributes) return null;

            

            foreach (XmlElement i in dataXml.DocumentElement.SelectNodes("/human[1]/document"))
            {
                if (!i.HasAttributes) continue;

                var element = new DbDocumentModel()
                {
                    Type = i.Attributes["type-id"].Value,
                    Seria = i.Attributes["series"].Value,
                    Number = i.Attributes["number"].Value,
                    Date = DateTime.Parse(i.Attributes["issue-date"].Value)
                };

                if (!result.Contains(element))
                    result.Add(element);
            }

            return result.AsQueryable();
        }

        public async Task<long?> GetActualHidAsync(long? humanId)
        {
            var tempBuffer = string.Empty;

            var connection = (SqlConnection)_context.Database.GetDbConnection();
            connection.Open();
            try
            {
                using (var command =
                    new SqlCommand("SELECT [dbo].[fo_getActualHumanId](@humanId);", connection)
                    {
                        CommandType = CommandType.Text
                    })
                {
                    command.Parameters.Add("@humanId", SqlDbType.BigInt).Value = humanId;

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            tempBuffer += reader[0];
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при получении актуального идентификатора для {HumanId}.", humanId);
                return null;
            }
            finally
            {
                connection.Close();
            }

            if (!long.TryParse(tempBuffer, out var outRes)) return null;

            return outRes;
        }

        public async Task<XmlDocument> GetIdentificationData(long humanId)
        {
            var outXml = new XmlDocument();
            var tempBuffer = "";
            var request = $"<request hid=\"{humanId}\" />";
            var connection = (SqlConnection)_context.Database.GetDbConnection();
            connection.Open();
            using (var command = new SqlCommand("[dbo].[pex_getIdentificationData]", connection) { CommandType = CommandType.StoredProcedure })
            {
                command.Parameters.Add("request", SqlDbType.Xml).Value = request;
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        tempBuffer += reader[0];
                    }
                }
            }
            connection.Close();
            if (string.IsNullOrEmpty(tempBuffer))
            {
                return null;
            }
            outXml.LoadXml(tempBuffer);
            return outXml;
        }
    }
}
