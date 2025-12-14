using Microsoft.AspNetCore.Mvc;
using GymNetwork.Api.Models;
using GymNetwork.Api.Data;
using System.Linq;
using System.Text.Json;

namespace GymNetwork.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class GymsController : ControllerBase
    {

        private readonly IRepository<Gym> _gymRepo;
        private readonly IRepository<Member> _memberRepo;
        private readonly IRepository<Subscription> _subscriptionRepo;

        public GymsController(
            IRepository<Gym> gymRepo,
            IRepository<Member> memberRepo,
            IRepository<Subscription> subscriptionRepo)
        {
            _gymRepo = gymRepo;
            _memberRepo = memberRepo;
            _subscriptionRepo = subscriptionRepo;
        }

        [HttpGet]
        public IActionResult GetAll() => Ok(_gymRepo.GetAll());

        [HttpGet("{id}")]
        public IActionResult GetById(string id)
        {
            if (!int.TryParse(id, out int parsedId)) return BadRequest("ID залу має бути цілим числом.");
            if (parsedId <= 0) return BadRequest("ID повинен бути більше 0.");

            var gym = _gymRepo.GetAll().FirstOrDefault(g => g.GymId == parsedId);
            if (gym == null) return NotFound("Зал не знайдено.");
            return Ok(gym);
        }

        [HttpPost]
        public IActionResult Create([FromBody] GymCreateDto dto)
        {
            if (dto == null) return BadRequest("Некоректні дані.");

            if (!TryGetStringFromObject(dto.Name, out string safeName))
                return BadRequest("Назва залу (Name) є обов'язковою і має бути текстовим рядком.");

            if (!TryGetStringFromObject(dto.Address, out string safeAddress))
                return BadRequest("Адреса залу (Address) є обов'язковою і має бути текстовим рядком.");

            if (safeName.Length < 5 || safeName.Length > 200)
                return BadRequest("Назва залу має бути від 5 до 200 символів.");

            if (safeAddress.Length < 5 || safeAddress.Length > 200)
                return BadRequest("Адреса залу має бути від 5 до 200 символів.");

            var gyms = _gymRepo.GetAll();
            var newGym = new Gym
            {
                GymId = gyms.Any() ? gyms.Max(g => g.GymId) + 1 : 1,
                Name = safeName,
                Address = safeAddress
            };

            gyms.Add(newGym);
            _gymRepo.SaveAll(gyms);

            return CreatedAtAction(nameof(GetById), new { id = newGym.GymId.ToString() }, newGym);
        }

        [HttpPut("{id}")]
        public IActionResult Update(string id, [FromBody] GymCreateDto dto)
        {
            if (!int.TryParse(id, out int parsedId)) return BadRequest("ID має бути цілим числом.");
            if (dto == null) return BadRequest("Некоректні дані.");

            if (!TryGetStringFromObject(dto.Name, out string safeName))
                return BadRequest("Назва залу (Name) є обов'язковою і має бути текстовим рядком.");

            if (!TryGetStringFromObject(dto.Address, out string safeAddress))
                return BadRequest("Адреса залу (Address) є обов'язковою і має бути текстовим рядком.");

            if (safeName.Length < 5 || safeName.Length > 200)
                return BadRequest("Назва залу має бути від 5 до 200 символів.");

            if (safeAddress.Length < 5 || safeAddress.Length > 200)
                return BadRequest("Адреса залу має бути від 5 до 200 символів.");

            var gyms = _gymRepo.GetAll();
            var existingGym = gyms.FirstOrDefault(g => g.GymId == parsedId);
            if (existingGym == null) return NotFound("Зал не знайдено.");

            existingGym.Name = safeName;
            existingGym.Address = safeAddress;

            _gymRepo.SaveAll(gyms);
            return Ok(existingGym);
        }

        [HttpDelete("{id}")]
        public IActionResult Delete(string id)
        {
            if (!int.TryParse(id, out int parsedId)) return BadRequest("ID має бути цілим числом.");

            var gyms = _gymRepo.GetAll();
            var gymToDelete = gyms.FirstOrDefault(g => g.GymId == parsedId);
            if (gymToDelete == null) return NotFound("Зал не знайдено.");

            var members = _memberRepo.GetAll();

            var membersToDelete = members.Where(m => m.GymId == parsedId).ToList();

            var memberIdsSet = membersToDelete.Select(m => m.MemberId).ToHashSet();

            var subscriptions = _subscriptionRepo.GetAll();

            if (memberIdsSet.Count > 0)
            {
                subscriptions.RemoveAll(s => memberIdsSet.Contains(s.MemberId));
                _subscriptionRepo.SaveAll(subscriptions);
            }

            if (membersToDelete.Count > 0)
            {
                members.RemoveAll(m => m.GymId == parsedId);
                _memberRepo.SaveAll(members);
            }

            gyms.Remove(gymToDelete);
            _gymRepo.SaveAll(gyms);

            return Ok("Зал та всі пов'язані дані успішно видалено.");
        }

        private bool TryGetStringFromObject(object? obj, out string result)
        {
            result = string.Empty;
            if (obj == null) return false;

            string rawValue = null;

            if (obj is JsonElement elem)
            {
                if (elem.ValueKind == JsonValueKind.Null || elem.ValueKind == JsonValueKind.Undefined) return false;
                if (elem.ValueKind != JsonValueKind.String) return false;
                rawValue = elem.GetString();
            }
            else if (obj is string str)
            {
                rawValue = str;
            }
            else return false;

            if (string.IsNullOrWhiteSpace(rawValue)) return false;

            result = rawValue.Trim();
            return true;
        }
    }
}