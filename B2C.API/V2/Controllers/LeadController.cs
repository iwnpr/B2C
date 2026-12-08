using Asp.Versioning;
﻿using System;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace B2C.API.V2.Controllers
{
    [ApiController]
    [ApiVersion("2.0")]
    [Route("api/[controller]")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "user")]
    [Produces("application/json")]
    public class LeadController : ControllerBase
    {
        /// <summary>
        /// Генератор ссылок на ресурсы бюро
        /// </summary>
        /// <param name="creditPeriod">Желаемый срок кредита (мес.)</param>
        /// <param name="incomeAmount">Доход</param>
        /// <returns></returns>
        [HttpGet("/v{version:apiVersion}/[controller]/Period({creditPeriod})/Amount({incomeAmount})")]
        [ProducesResponseType(200)]
        [ProducesResponseType(401)]
        public IActionResult Create(string creditPeriod, string incomeAmount)
        {
            var userId = User.GetUserId();
            if (userId == -1) return Unauthorized();

            //var url = "https://private.rs-cb.ru";
            var url = "https://private.rs-cb.ru/services/lead.aspx";
            var token = Guid.NewGuid().ToString();

            // TODO: Заглушка. Необходима реализация.
            // Нужно сохранить контекст с токеном в базу

            return Ok(new { Url = $"{url}?id={token}" });
        }
    }
}