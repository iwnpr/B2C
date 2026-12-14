using System;
using System.Collections.Generic;
using System.Linq;

namespace B2C.API.Controllers.Utils
{
    internal static class RequestDocumentSelection
    {
        // Код паспорта гражданина РФ в XSD запроса кредитного отчёта версии 3.
        private const string Version3PassportType = "1";

        // Код паспорта гражданина РФ в справочнике 1.1 Положения Банка России № 758-П.
        private const string BankOfRussiaPassportType = "21";

        // При двух кодировках одного паспорта сохраняем совместимость с запросом отчёта версии 3.
        internal static TDocument SelectPreferredDocument<TDocument>(
            IEnumerable<TDocument> documents,
            Func<TDocument, string> getTypeCode,
            Func<TDocument, bool> isDefault)
            where TDocument : class
        {
            if (documents.Any(document => getTypeCode(document) == BankOfRussiaPassportType))
            {
                var compatiblePassport = documents.FirstOrDefault(document => getTypeCode(document) == Version3PassportType);
                if (compatiblePassport != null)
                {
                    return compatiblePassport;
                }
            }

            return documents.FirstOrDefault(isDefault) ?? documents.First();
        }
    }
}
