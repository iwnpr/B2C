using Asp.Versioning;
﻿using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Mail;
using System.Threading.Tasks;
using B2C.API.V2.Controllers.Utils;
using B2C.API.V2.Models.ErrorModels;
using B2C.API.V2.Models.UtilsModels;
using Domain.Abstract;
using Domain.Models;
using Domain.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace B2C.API.V2.Controllers
{
    [ApiController]
    [ApiVersion("2.0")]
    [Produces("application/json")]
    [Route("v{version:apiVersion}/[controller]")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "user")]
    public class UtilsController : ControllerBase
    {

        private IUsersRepository UsersRepository { get; }
        private ITlService TlService { get; }
        private ISubjectsRepository SubjectsRepository { get; }

        private readonly ILogger<UtilsController> Logger;



        #region Constructors
        public UtilsController(IUsersRepository usersRepository, ITlService tlService, ISubjectsRepository subjectsRepository, ILogger<UtilsController> logger)
        {
            UsersRepository = usersRepository;
            TlService = tlService;
            SubjectsRepository = subjectsRepository;
            Logger = logger;
        }
        #endregion


        /// <summary>
        /// Доступность утилиты "Кредитный калькулятор"
        /// </summary>
        /// <returns>Список ChatModel</returns>
        [HttpGet("CreditCalc")]
        [ProducesResponseType(200)]
        [ProducesResponseType(401)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> CreditCalc()
        {
            var userId = User.GetUserId();
            if (userId == -1) return Unauthorized();
            var clientId = User.GetClientId();

            TdNaturalPersons user;
            try
            {
                user = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.KeyId == userId);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex,$"Find user process exception message:{ex.Message}, UserId:{userId}");
                return NotFound(new ProblemDetails {Title = "Data Base Server Error", Status = 404}); // это новая фича версии 2.2. Надо бы вкрячить повсеместно вместо ErrorModel!!!! TODO 
            }

            if (user.HId == null) return NotFound();

            var userSettings = new Settings(user.Settings);
            var humanData = await ServiceControllerUtils.CreateUserData(userSettings, SubjectsRepository, Logger, user, UsersRepository);

            // Проверим, выбраны ли ФИО и документ по умолчанию (без этого Traffic-Light - никак....)
            if (string.IsNullOrEmpty(userSettings.HumanFirstName) || string.IsNullOrEmpty(userSettings.DocumentNumber)) return NotFound();

            //Получаем светофор и скоринг
            var trafficLight = await TlService.GetTrafficLightAsync(userId, userSettings, humanData, clientId);
            var scoreValue = await TlService.GetScoreValueAsync(userId, userSettings, humanData, clientId);
            //определяем доступность услуги
            var available = CommonUtils.GetAvailableState("credit-calc", scoreValue, trafficLight);

            if (available) return Ok();
            return NotFound();
        }

        /// <summary>
        /// Кредитный калькулятор
        /// </summary>
        /// <returns>Список ChatModel</returns>
        [HttpPost("CreditCalc")]
        [ProducesResponseType(200)]
        [ProducesResponseType(401)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> CreditCalc([FromBody]CreditCalcModel data)
        {

            if (!ModelState.IsValid) return BadRequest(ModelState);

            var userId = User.GetUserId();
            if (userId == -1) return Unauthorized();
            var clientId = User.GetClientId();

            TdNaturalPersons user;
            try
            {
                user = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.KeyId == userId);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex,$"Find user process exception message:{ex.Message}, UserId:{userId}");
                return NotFound(new ProblemDetails { Title = "Data Base Server Error", Status = 404 }); // это новая фича версии 2.2. Надо бы вкрячить повсеместно вместо ErrorModel!!!! TODO 
            }

            if (user.HId == null) return NotFound();

            var userSettings = new Settings(user.Settings);
            var humanData = await ServiceControllerUtils.CreateUserData(userSettings, SubjectsRepository, Logger, user, UsersRepository);

            // Проверим, выбраны ли ФИО и документ по умолчанию (без этого Traffic-Light - никак....)
            if (string.IsNullOrEmpty(userSettings.HumanFirstName) || string.IsNullOrEmpty(userSettings.DocumentNumber)) return NotFound();

            //Получаем светофор и скоринг
            var trafficLight = await TlService.GetTrafficLightAsync(userId, userSettings, humanData, clientId);
            var scoreValue = await TlService.GetScoreValueAsync(userId, userSettings, humanData, clientId);
            //определяем доступность услуги
            var available = CommonUtils.GetAvailableState("credit-calc", scoreValue, trafficLight);

            if (!available) return NotFound();
            //Собственно, расчет

            decimal k;
            switch (trafficLight)
            {
                case "G":
                    k = 4m;
                    break;
                case "Y":
                    k = 12m;
                    break;
                case "R":
                    k = 20m;
                    break;
                default:
                    k = 0m;
                    break;
            }
            decimal result;
            if (k != 0)
            {
                result = data.IncomeAmount * data.CreditPeriod / k;
            }
            else result = decimal.MinusOne;

            return Ok(new {value = result});
        }
    }
}
