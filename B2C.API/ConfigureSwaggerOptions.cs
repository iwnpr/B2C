using System;
using Microsoft.OpenApi.Models;

namespace B2C.API
{
    using Asp.Versioning.ApiExplorer;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Options;
    using Swashbuckle.AspNetCore.SwaggerGen;

    public class ConfigureSwaggerOptions : IConfigureOptions<SwaggerGenOptions>
    {
        private readonly IApiVersionDescriptionProvider _provider;

        public ConfigureSwaggerOptions(IApiVersionDescriptionProvider provider)
        {
            _provider = provider;
        }

        public void Configure(SwaggerGenOptions options)
        {
            foreach (var description in _provider.ApiVersionDescriptions)
            {
                options.SwaggerDoc(description.GroupName, CreateInfoForApiVersion(description));
            }
        }

        private static OpenApiInfo CreateInfoForApiVersion(ApiVersionDescription description)
        {
            var info = new OpenApiInfo
            {
                Version = description.ApiVersion.ToString(),
                Title = "B2C API",
                Contact = new OpenApiContact { Name = "Служба поддержки", Email = "it-support@rs-cb.ru" },
                Description = "Мы хотим, чтобы наш API был простым и понятным. " +
                              "Если у Вас есть предложения, как помочь нам " +
                              "сделать это - не стеснятейсь писать нам. Мы " +
                              "постараемся учесть все пожелания." + Environment.NewLine +
                              "Вы также можете связаться с нами, если вам нужна " +
                              "помощь эксперта." + Environment.NewLine + Environment.NewLine +
                              "Для работы с нашим API необходимо получить действительный " +
                              "ключ (токен) вызовом Account/Login и включать " +
                              "его в заголовок всех последующих запросов."
            };

            if (description.IsDeprecated)
            {
                info.Description += " This API version has been deprecated.";
            }

            return info;
        }
    }
}
