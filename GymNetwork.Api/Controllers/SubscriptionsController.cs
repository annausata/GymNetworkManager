using Microsoft.AspNetCore.Mvc;
using GymNetwork.Api.Models;
using GymNetwork.Api.Services;
using GymNetwork.Api.Data;
using System.Linq;
using System.Text.Json;
using System;

namespace GymNetwork.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SubscriptionsController : ControllerBase
    {
        
        private readonly SubscriptionService _subscriptionService;
        private readonly IRepository<Subscription> _subscriptionRepo;
        private readonly IRepository<Member> _memberRepo;

        public SubscriptionsController(
            SubscriptionService service,
            IRepository<Subscription> sRepo,
            IRepository<Member> mRepo)
        {
            _subscriptionService = service;
            _subscriptionRepo = sRepo;
            _memberRepo = mRepo;
        }

        [HttpGet]
        public IActionResult GetAll() => Ok(_subscriptionRepo.GetAll());

        [HttpGet("{id}")]
        public IActionResult GetById(string id)
        {
            if (!int.TryParse(id, out int parsedId)) return BadRequest("ID підписки має бути цілим числом.");
            var sub = _subscriptionRepo.GetAll().FirstOrDefault(s => s.SubscriptionId == parsedId);
            if (sub == null) return NotFound("Підписку не знайдено.");
            return Ok(sub);
        }

        [HttpGet("member/{memberId}")]
        public IActionResult GetMemberHistory(string memberId)
        {
            if (!int.TryParse(memberId, out int parsedId)) return BadRequest("MemberId має бути цілим числом.");
            if (!_memberRepo.GetAll().Any(m => m.MemberId == parsedId)) return NotFound("Клієнта не знайдено.");

            var history = _subscriptionRepo.GetAll()
                .Where(s => s.MemberId == parsedId)
                .OrderBy(s => s.StartDate)
                .ToList();
            return Ok(history);
        }

        [HttpPost]
        public IActionResult CreateSubscription([FromQuery] string memberId, [FromBody] SubscriptionCreateDto dto)
        {
            if (dto == null) return BadRequest("Некоректні дані.");
            if (!int.TryParse(memberId, out int parsedMemberId)) return BadRequest("MemberId має бути цілим числом.");

            if (!TryParseSubscriptionType(dto.Type, out SubscriptionType parsedType))
                return BadRequest("Некоректний тип підписки. Допустимі: OneDay, Monthly, Yearly.");

            try
            {
                var members = _memberRepo.GetAll();
                var subscriptions = _subscriptionRepo.GetAll();
                var member = members.FirstOrDefault(m => m.MemberId == parsedMemberId);

                if (member == null) return NotFound("Клієнта не знайдено.");

                var memberHistory = subscriptions.Where(s => s.MemberId == parsedMemberId).ToList();

                var newSubscription = _subscriptionService.CreateSubscription(member, parsedType, memberHistory);
                newSubscription.SubscriptionId = subscriptions.Any() ? subscriptions.Max(s => s.SubscriptionId) + 1 : 1;

                subscriptions.Add(newSubscription);
                _subscriptionRepo.SaveAll(subscriptions);

                return Ok(newSubscription);
            }
            catch (System.ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpPut("{id}")]
        public IActionResult UpdateSubscription(string id, [FromBody] SubscriptionCreateDto dto)
        {
            if (!int.TryParse(id, out int parsedId)) return BadRequest("ID підписки має бути цілим числом.");
            if (dto == null) return BadRequest("Некоректні дані.");

            if (!TryParseSubscriptionType(dto.Type, out SubscriptionType parsedType))
                return BadRequest("Некоректний тип підписки.");

            try
            {
                var subscriptions = _subscriptionRepo.GetAll();
                var targetSub = subscriptions.FirstOrDefault(s => s.SubscriptionId == parsedId);
                if (targetSub == null) return NotFound("Підписку не знайдено.");

                var memberHistory = subscriptions.Where(s => s.MemberId == targetSub.MemberId).ToList();

                _subscriptionService.UpdateSubscriptionType(targetSub, parsedType, memberHistory);

                _subscriptionRepo.SaveAll(subscriptions);
                return Ok(targetSub);
            }
            catch (System.InvalidOperationException ex)
            {
                return BadRequest(ex.Message); 
            }
        }

        [HttpDelete("{id}")]
        public IActionResult DeleteSubscription(string id)
        {
            if (!int.TryParse(id, out int parsedId)) return BadRequest("ID підписки має бути цілим числом.");

            try
            {
                var subscriptions = _subscriptionRepo.GetAll();
                var targetSub = subscriptions.FirstOrDefault(s => s.SubscriptionId == parsedId);
                if (targetSub == null) return NotFound("Підписку не знайдено.");

                var memberHistory = subscriptions.Where(s => s.MemberId == targetSub.MemberId).ToList();

                _subscriptionService.DeleteSubscription(targetSub, memberHistory);

                subscriptions.RemoveAll(s => s.SubscriptionId == parsedId);
                _subscriptionRepo.SaveAll(subscriptions);

                return Ok("Підписку успішно видалено.");
            }
            catch (System.InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        private bool TryParseSubscriptionType(object? obj, out SubscriptionType result)
        {
            result = default;
            if (obj == null) return false;

            if (obj is JsonElement elem)
            {
                if (elem.ValueKind == JsonValueKind.Number && elem.TryGetInt32(out int val))
                {
                    if (Enum.IsDefined(typeof(SubscriptionType), val)) { result = (SubscriptionType)val; return true; }
                }
                if (elem.ValueKind == JsonValueKind.String)
                {
                    string strVal = elem.GetString();

                    if (Enum.TryParse(strVal?.Trim(), true, out result))
                    {
                        return Enum.IsDefined(typeof(SubscriptionType), result);
                    }
                }
            }
            else if (obj is string str)
            {
                if (Enum.TryParse(str.Trim(), true, out result))
                {
                    return Enum.IsDefined(typeof(SubscriptionType), result);
                }
            }
            else if (obj is int num)
            {
                if (Enum.IsDefined(typeof(SubscriptionType), num)) { result = (SubscriptionType)num; return true; }
            }

            return false;
        }
    }
}