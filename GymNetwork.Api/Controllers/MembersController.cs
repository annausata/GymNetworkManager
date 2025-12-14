using Microsoft.AspNetCore.Mvc;
using GymNetwork.Api.Models;
using GymNetwork.Api.Data;
using System.Linq;
using System.Text.RegularExpressions;
using System.Text.Json;

namespace GymNetwork.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MembersController : ControllerBase
    {
        
        private readonly IRepository<Member> _memberRepo;
        private readonly IRepository<Gym> _gymRepo;
        private readonly IRepository<Subscription> _subscriptionRepo;

        private const string EmailRegex = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";
        private const string PhoneRegex = @"^\d{10}$";

        public MembersController(
            IRepository<Member> repo,
            IRepository<Gym> gRepo,
            IRepository<Subscription> sRepo)
        {
            _memberRepo = repo;
            _gymRepo = gRepo;
            _subscriptionRepo = sRepo;
        }

        [HttpGet]
        public IActionResult GetAll() => Ok(_memberRepo.GetAll());

        [HttpGet("gym/{gymId}")]
        public IActionResult GetMembersByGymId(string gymId)
        {
            if (!int.TryParse(gymId, out int parsedGymId)) return BadRequest("GymId має бути цілим числом.");
            if (!_gymRepo.GetAll().Any(g => g.GymId == parsedGymId)) return NotFound("Зал не знайдено.");
            return Ok(_memberRepo.GetAll().Where(m => m.GymId == parsedGymId));
        }

        [HttpGet("{id}")]
        public IActionResult GetById(string id)
        {
            if (!int.TryParse(id, out int parsedId)) return BadRequest("ID клієнта має бути числом.");
            var member = _memberRepo.GetAll().FirstOrDefault(m => m.MemberId == parsedId);
            if (member == null) return NotFound("Клієнта не знайдено.");
            return Ok(member);
        }

        [HttpPost]
        public IActionResult Create([FromBody] MemberCreateDto dto)
        {
            if (dto == null) return BadRequest("Некоректні дані.");

            if (!TryParseIntFromObject(dto.GymId, out int parsedGymId))
                return BadRequest("GymId є обов'язковим і має бути цілим числом.");

            if (!TryParseIntFromObject(dto.Age, out int parsedAge))
                return BadRequest("Вік (Age) є обов'язковим і має бути цілим числом.");

            if (!TryGetStringFromObject(dto.FirstName, out string firstName))
                return BadRequest("Ім'я (FirstName) є обов'язковим і має бути текстом.");

            if (!TryGetStringFromObject(dto.LastName, out string lastName))
                return BadRequest("Прізвище (LastName) є обов'язковим і має бути текстом.");

            if (!TryGetStringFromObject(dto.Email, out string email))
                return BadRequest("Email є обов'язковим і має бути текстом.");

            if (!TryGetStringFromObject(dto.Phone, out string phone))
                return BadRequest("Телефон (Phone) є обов'язковим і має бути текстом.");

            if (!_gymRepo.GetAll().Any(g => g.GymId == parsedGymId))
                return BadRequest("Вказаний GymId не існує у системі.");

            if (parsedAge <= 0) return BadRequest("Вік повинен бути числом більше 0.");

            if (firstName.Length < 2 || firstName.Length > 15) return BadRequest("Ім'я має бути від 2 до 15 символів.");
            if (lastName.Length < 2 || lastName.Length > 15) return BadRequest("Прізвище має бути від 2 до 15 символів.");

            if (!Regex.IsMatch(email, EmailRegex)) return BadRequest("Некоректний формат Email.");
            if (!Regex.IsMatch(phone, PhoneRegex)) return BadRequest("Некоректний формат телефону (10 цифр).");

            var members = _memberRepo.GetAll();
            var newMember = new Member
            {
                MemberId = members.Any() ? members.Max(m => m.MemberId) + 1 : 1,
                GymId = parsedGymId,
                FirstName = firstName,
                LastName = lastName,
                Email = email,
                Phone = phone,
                Age = parsedAge
            };

            members.Add(newMember);
            _memberRepo.SaveAll(members);

            return CreatedAtAction(nameof(GetById), new { id = newMember.MemberId.ToString() }, newMember);
        }

        [HttpPut("{id}")]
        public IActionResult Update(string id, [FromBody] MemberCreateDto dto)
        {
            if (!int.TryParse(id, out int parsedId)) return BadRequest("ID клієнта має бути цілим числом.");
            if (dto == null) return BadRequest("Некоректні дані.");

            if (!TryParseIntFromObject(dto.GymId, out int parsedGymId)) return BadRequest("GymId має бути числом.");
            if (!TryParseIntFromObject(dto.Age, out int parsedAge)) return BadRequest("Вік має бути числом.");

            if (!TryGetStringFromObject(dto.FirstName, out string firstName)) return BadRequest("Ім'я має бути текстом.");
            if (!TryGetStringFromObject(dto.LastName, out string lastName)) return BadRequest("Прізвище має бути текстом.");
            if (!TryGetStringFromObject(dto.Email, out string email)) return BadRequest("Email має бути текстом.");
            if (!TryGetStringFromObject(dto.Phone, out string phone)) return BadRequest("Телефон має бути текстом.");

            var members = _memberRepo.GetAll();
            var existingMember = members.FirstOrDefault(m => m.MemberId == parsedId);
            if (existingMember == null) return NotFound("Клієнта не знайдено.");

            if (existingMember.GymId != parsedGymId && !_gymRepo.GetAll().Any(g => g.GymId == parsedGymId))
                return BadRequest("Новий GymId не існує.");

            if (firstName.Length < 2 || firstName.Length > 15)
                return BadRequest("Ім'я має бути від 2 до 15 символів.");

            if (lastName.Length < 2 || lastName.Length > 15)
                return BadRequest("Прізвище має бути від 2 до 15 символів.");

            if (parsedAge <= 0) return BadRequest("Вік повинен бути цілим числом більше 0.");

            if (!Regex.IsMatch(email, EmailRegex)) return BadRequest("Некоректний формат Email.");
            if (!Regex.IsMatch(phone, PhoneRegex)) return BadRequest("Некоректний формат телефону (10 цифр).");

            existingMember.FirstName = firstName;
            existingMember.LastName = lastName;
            existingMember.Email = email;
            existingMember.Phone = phone;
            existingMember.Age = parsedAge;
            existingMember.GymId = parsedGymId;

            _memberRepo.SaveAll(members);
            return Ok(existingMember);
        }

        [HttpDelete("{id}")]
        public IActionResult Delete(string id)
        {
            if (!int.TryParse(id, out int parsedId)) return BadRequest("ID має бути цілим числом.");

            var members = _memberRepo.GetAll();
            var member = members.FirstOrDefault(m => m.MemberId == parsedId);
            if (member == null) return NotFound("Клієнта не знайдено.");

            var subs = _subscriptionRepo.GetAll();
            subs.RemoveAll(s => s.MemberId == parsedId);
            _subscriptionRepo.SaveAll(subs);

            members.Remove(member);
            _memberRepo.SaveAll(members);

            return Ok("Клієнта та його історію успішно видалено.");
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
            else if (obj is string str) rawValue = str;
            else return false;

            if (string.IsNullOrWhiteSpace(rawValue)) return false;

            result = rawValue.Trim();
            return true;
        }

        private bool TryParseIntFromObject(object? obj, out int result)
        {
            result = 0;
            if (obj == null) return false;

            if (obj is JsonElement elem)
            {
                if (elem.ValueKind == JsonValueKind.Number) return elem.TryGetInt32(out result);
                if (elem.ValueKind == JsonValueKind.String)
                {
                    string text = elem.GetString();
                    return !string.IsNullOrWhiteSpace(text) && int.TryParse(text.Trim(), out result);
                }
                return false;
            }
            return int.TryParse(obj.ToString(), out result);
        }
    }
}