using System.Collections.Generic;

// http://docs.oasis-open.org/odata/odata-json-format/v4.0/os/odata-json-format-v4.0-os.html#_Toc372793091
namespace B2C.API.V2.Models.ErrorModels
{
    public class ErrorModel
    {
        public class ErrorClass
        {
            public string Code { get; set; }
            public string Message { get; set; }
            public string Target { get; set; }
            public List<ErrorDetailModel> Details { get; set; }
        }

        public ErrorClass Error { get; set; }

        #region Constructors
        public ErrorModel()
        {
            Error = new ErrorClass();
        }

        public ErrorModel(string code, string message) : this() // this без параметров означает вызов конструктора без параметров
        {
            Error.Code = code;
            Error.Message = message;
        }
        #endregion
    }
}