using System.Data;
using Microsoft.Data.SqlClient;
using System.Threading.Tasks;

namespace Domain.Services
{
    public class UsersService:IUsersService
    {
        private string ConnectionString { get; }

        #region Constructors

        public UsersService(string connectionString)
        {
            ConnectionString = connectionString;
        }

        #endregion

        //public async Task<long> GetHumanId(long userId)
        //{
        //    long tmp = -1;
        //    using (var connection = new SqlConnection(ConnectionString))
        //    {
        //        using (var command = new SqlCommand($"SELECT [hId] FROM [dbo].[td_naturalPersons] where [keyId] = {userId}", connection) { CommandType = CommandType.Text })
        //        {
        //            await connection.OpenAsync();
        //            using (var reader = await command.ExecuteReaderAsync())
        //            {
        //                while (await reader.ReadAsync())
        //                {
        //                    tmp = (long)reader[0];
        //                }
        //            }
        //        }
        //    }
        //    return tmp;
        //}
    }
}