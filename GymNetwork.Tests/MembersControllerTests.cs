using Xunit;
using Moq; 
using Microsoft.AspNetCore.Mvc;
using GymNetwork.Api.Controllers;
using GymNetwork.Api.Data;
using GymNetwork.Api.Models;
using System.Collections.Generic;

namespace GymNetwork.Tests
{
    public class MembersControllerTests
    {
        // Створюємо "фейкові" репозиторії
        private readonly Mock<IRepository<Member>> _mockMemberRepo;
        private readonly Mock<IRepository<Gym>> _mockGymRepo;
        private readonly Mock<IRepository<Subscription>> _mockSubRepo;

        // Сам контролер, який будемо тестувати
        private readonly MembersController _controller;

        public MembersControllerTests()
        {
            _mockMemberRepo = new Mock<IRepository<Member>>();
            _mockGymRepo = new Mock<IRepository<Gym>>();
            _mockSubRepo = new Mock<IRepository<Subscription>>();

            // Ініціалізуємо контролер з моками замість справжніх файлів
            _controller = new MembersController(
                _mockMemberRepo.Object,
                _mockGymRepo.Object,
                _mockSubRepo.Object
            );
        }

        // --- ТЕСТИ НА ТИПИ ДАНИХ ---

        [Fact]
        public void Create_InvalidAgeType_ReturnsBadRequest()
        {
            // Arrange
            var invalidDto = new MemberCreateDto
            {
                GymId = 1,
                FirstName = "Test",
                LastName = "User",
                Email = "test@mail.com",
                Phone = "0961234567",
                Age = "двадцять"
            };

            // Act
            var result = _controller.Create(invalidDto);

            // Assert
            var badRequest = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Contains("Вік", badRequest.Value.ToString()); // Очікуємо повідомлення про вік
        }

        [Fact]
        public void Create_InvalidGymIdType_ReturnsBadRequest()
        {
            // Arrange
            var invalidDto = new MemberCreateDto
            {
                GymId = "ID_ONE",
                Age = 25,
                FirstName = "Test",
                LastName = "User",
                Email = "test@mail.com",
                Phone = "0961234567"
            };

            // Act
            var result = _controller.Create(invalidDto);

            // Assert
            var badRequest = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Contains("GymId", badRequest.Value.ToString());
        }

        // --- ТЕСТИ НА ВАЛІДАЦІЮ ЗНАЧЕНЬ (REGEX / LENGTH) ---

        [Fact]
        public void Create_InvalidEmailFormat_ReturnsBadRequest()
        {
            // Arrange
            // Налаштовуємо мок: кажемо, що зал з ID=1 існує (щоб не впало на перевірці залу)
            _mockGymRepo.Setup(repo => repo.GetAll())
                .Returns(new List<Gym> { new Gym { GymId = 1 } });

            var invalidDto = new MemberCreateDto
            {
                GymId = 1,
                Age = 25,
                FirstName = "Test",
                LastName = "User",
                Email = "bad-email-without-at", // Немає "собачки"
                Phone = "0961234567"
            };

            // Act
            var result = _controller.Create(invalidDto);

            // Assert
            var badRequest = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Contains("Email", badRequest.Value.ToString());
        }

        [Fact]
        public void Create_InvalidPhoneFormat_ReturnsBadRequest()
        {
            _mockGymRepo.Setup(repo => repo.GetAll())
                .Returns(new List<Gym> { new Gym { GymId = 1 } });

            var invalidDto = new MemberCreateDto
            {
                GymId = 1,
                Age = 25,
                FirstName = "Test",
                LastName = "User",
                Email = "valid@test.com",
                Phone = "phone123" // Літери замість цифр
            };

            // Act
            var result = _controller.Create(invalidDto);

            // Assert
            var badRequest = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Contains("телефону", badRequest.Value.ToString());
        }

        [Fact]
        public void Create_LastNameTooShort_ReturnsBadRequest()
        {
            _mockGymRepo.Setup(repo => repo.GetAll())
                .Returns(new List<Gym> { new Gym { GymId = 1 } });

            var invalidDto = new MemberCreateDto
            {
                GymId = 1,
                Age = 25,
                FirstName = "Ivan",
                LastName = "A", // Закоротке прізвище (< 2 символів)
                Email = "valid@test.com",
                Phone = "0961234567"
            };

            // Act
            var result = _controller.Create(invalidDto);

            // Assert
            var badRequest = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Contains("Прізвище", badRequest.Value.ToString());
        }

        // --- ТЕСТ НА ЦІЛІСНІСТЬ ДАНИХ ---

        [Fact]
        public void Create_GymDoesNotExist_ReturnsBadRequest()
        {
            // Arrange
            // Мок повертає порожній список залів (залу ID=99 немає)
            _mockGymRepo.Setup(repo => repo.GetAll())
                .Returns(new List<Gym>());

            var dto = new MemberCreateDto
            {
                GymId = 99,
                Age = 25,
                FirstName = "Ivan",
                LastName = "Ivanov",
                Email = "ivan@test.com",
                Phone = "0961234567"
            };

            // Act
            var result = _controller.Create(dto);

            // Assert
            var badRequest = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Contains("GymId не існує", badRequest.Value.ToString());
        }

        // --- ТЕСТ УСПІШНОГО СЦЕНАРІЮ (HAPPY PATH) ---

        [Fact]
        public void Create_ValidData_CallsSaveAllAndReturnsCreated()
        {
            // Arrange
            _mockGymRepo.Setup(repo => repo.GetAll())
                .Returns(new List<Gym> { new Gym { GymId = 1 } });

            _mockMemberRepo.Setup(repo => repo.GetAll())
                .Returns(new List<Member>()); // Список клієнтів поки порожній

            var validDto = new MemberCreateDto
            {
                GymId = 1,
                Age = 25,
                FirstName = "Ivan",
                LastName = "Ivanov",
                Email = "ivan@test.com",
                Phone = "0961234567"
            };

            // Act
            var result = _controller.Create(validDto);

            // Assert
            // 1. Перевіряємо, що повернувся код 201 Created
            Assert.IsType<CreatedAtActionResult>(result);

            // 2. MOQ VERIFY: Перевіряємо, що метод SaveAll був викликаний рівно 1 раз
            // Це гарантує, що контролер дійсно спробував зберегти дані
            _mockMemberRepo.Verify(repo => repo.SaveAll(It.IsAny<List<Member>>()), Times.Once);
        }
    }
}