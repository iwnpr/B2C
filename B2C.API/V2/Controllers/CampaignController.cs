using Asp.Versioning;
﻿using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using B2C.API.V2.Models;
using B2C.API.V2.Models.ErrorModels;
using B2C.API.V2.Models.СampaignModels;
using Domain.Abstract;
using Microsoft.EntityFrameworkCore;

namespace B2C.API.V2.Controllers
{
    [ApiController]
    [ApiVersion("2.0")]
    [Produces("application/json")]
    [Route("v{version:apiVersion}/[controller]")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "user")]
    public class CampaignController : ControllerBase
    {
        private IServicesRepository ServicesRepository { get; }

        #region Constructors
        public CampaignController(IServicesRepository servicesRepository)
        {
            ServicesRepository = servicesRepository;
        }
        #endregion

        /// <summary>
        /// Акции
        /// </summary>
        /// <remarks>Список активных акций</remarks>
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<СampaignSimpleModel>), 200)]
        [ProducesResponseType(401)]
        public async Task<IActionResult> GetСampaign()
        {
            var userId = User.GetUserId();
            if (userId == -1) return Unauthorized();

            var remoteIpAddress = HttpContext.Connection.RemoteIpAddress;

            var actionList = new List<СampaignSimpleModel>();

            foreach (var item in await ServicesRepository.GetActionsAsync(userId, remoteIpAddress.ToString()))
            {
                if(((СampaignSimpleModel)item).Id != 9) //TODO - КОСТЫЛЬ, что бы акция с ID 9 показывалась только в старом мобильном приложении.
                    actionList.Add((СampaignSimpleModel) item);
            }

            return Ok(actionList.AsEnumerable());
        }

        /// <summary>
        /// Подробная информация по акции
        /// </summary>
        /// <param name="id">Id акции</param>
        /// <returns></returns>
        /// <response code="404">Акция с указанным Id не найдена</response>
        [HttpGet("/v{version:apiVersion}/Campaign({id})")]
        [ProducesResponseType(typeof(СampaignModel), 200)]
        [ProducesResponseType(401)]
        [ProducesResponseType(typeof(ErrorModel), 404)]
        public async Task<IActionResult> GetСampaign(long id)
        {
            var userId = User.GetUserId();
            if (userId == -1) return Unauthorized();

            var remoteIpAddress = HttpContext.Connection.RemoteIpAddress;

            var actions = await ServicesRepository.GetActionsAsync(userId, remoteIpAddress.ToString());

            var action = actions.FirstOrDefault(a => a.Id == id);

            if (action == null) return NotFound(new ErrorModel("404", "Акция с указанным Id не найдена"));

            var result = (СampaignModel) action;

            // Заменим изображения ссылками на их загрузку
            result.ImageSmall = action.ImageSmall != null
                ? Url.Action("GetImageSmall", "Campaign", new {id}, HttpContext.Request.Scheme,
                    HttpContext.Request.Host.Host)
                : null;

            result.Image = result.Image != null
                ? Url.Action("GetImage", "Campaign", new {id}, HttpContext.Request.Scheme,
                    HttpContext.Request.Host.Host)
                : null;

            return Ok(result);
        }

        /// <summary>
        /// Загрузить миниатюру
        /// </summary>
        /// <param name="id">Id акции</param>
        /// <returns></returns>
        /// <response code="404">Изображение не найдено</response>
        [HttpGet("/v{version:apiVersion}/Campaign({id})/ImageSmall/$value")]
        [ProducesResponseType(typeof(СampaignModel), 200)]
        [ProducesResponseType(401)]
        [ProducesResponseType(typeof(ErrorModel), 404)]
        public async Task<IActionResult> GetImageSmall(long id)
        {
            var userId = User.GetUserId();
            if (userId == -1) return Unauthorized();

            var remoteIpAddress = HttpContext.Connection.RemoteIpAddress;

            var action =
                (await ServicesRepository.GetActionsAsync(userId, remoteIpAddress.ToString())).FirstOrDefault(a => a.Id == id);
            if (action?.ImageSmall == null) return NotFound(new ErrorModel("404", "Изображение не найдено"));

            var decodedBytes = Convert.FromBase64String(action.ImageSmall);

            return File(decodedBytes, "image/jpeg", $"action{id}small.jpg");
        }

        /// <summary>
        /// Загрузить изображение
        /// </summary>
        /// <param name="id">Id акции</param>
        /// <returns></returns>
        /// <response code="404">Изображение не найдено</response>
        [HttpGet("/v{version:apiVersion}/Campaign({id})/Image/$value")]
        [ProducesResponseType(typeof(СampaignModel), 200)]
        [ProducesResponseType(401)]
        [ProducesResponseType(typeof(ErrorModel), 404)]
        public async Task<IActionResult> GetImage(long id)
        {
            var userId = User.GetUserId();
            if (userId == -1) return Unauthorized();

            var remoteIpAddress = HttpContext.Connection.RemoteIpAddress;

            var action =
                (await ServicesRepository.GetActionsAsync(userId, remoteIpAddress.ToString())).FirstOrDefault(a => a.Id == id);
            if (action?.Image == null) return NotFound(new ErrorModel("404", "Изображение не найдено"));

            var decodedBytes = Convert.FromBase64String(action.Image);

            return File(decodedBytes, "image/jpeg", $"action{id}.jpg");
        }
    }
}