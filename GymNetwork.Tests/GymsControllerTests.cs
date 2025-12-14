using Xunit;
using Moq;
using Microsoft.AspNetCore.Mvc;
using GymNetwork.Api.Controllers;
using GymNetwork.Api.Data;
using GymNetwork.Api.Models;
using System.Collections.Generic;

namespace GymNetwork.Tests
{
    public class GymsControllerTests
    {
        private readonly Mock<IRepository<Gym>> _mockGymRepo;
        private readonly Mock<IRepository<Member>> _mockMemberRepo;
        private readonly Mock<IRepository<Subscription>> _mockSubRepo;
        private readonly GymsController _controller;

        public GymsControllerTests()
        {
            _mockGymRepo = new Mock<IRepository<Gym>>();
            _mockMemberRepo = new Mock<IRepository<Member>>();
            _mockSubRepo = new Mock<IRepository<Subscription>>();

            // Ініціалізуємо контролер з "фейковими" репозиторіями
            _controller = new GymsController(_mockGymRepo.Object, _mockMemberRepo.Object, _mockSubRepo.Object);
        }

        // ТЕСТ 1: Назва занадто коротка
        [Fact]
        public void Create_NameTooShort_ReturnsBadRequest()
        {
            // Arrange
            var dto = new GymCreateDto { Name = "Gym", Address = "Valid Address" }; // "Gym" < 5 символів

            // Act
            var result = _controller.Create(dto);

            // Assert
            var badRequest = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Contains("символів", badRequest.Value.ToString());
        }

        // ТЕСТ 2: Неправильний тип даних (Число замість Назви)
        [Fact]
        public void Create_NameIsNumber_ReturnsBadRequest()
        {
            // Arrange
            var dto = new GymCreateDto { Name = 12345, Address = "Valid Address" }; // Число!

            // Act
            var result = _controller.Create(dto);

            // Assert
            var badRequest = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Contains("має бути текстовим рядком", badRequest.Value.ToString());
        }

        // ТЕСТ 3: Успішне створення
        [Fact]
        public void Create_ValidData_CallsSave()
        {
            // Arrange
            var dto = new GymCreateDto { Name = "Sport Life", Address = "Kyiv Main Street" };
            _mockGymRepo.Setup(r => r.GetAll()).Returns(new List<Gym>()); // Порожній список

            // Act
            var result = _controller.Create(dto);

            // Assert
            Assert.IsType<CreatedAtActionResult>(result);
            // Перевіряємо, що метод SaveAll був викликаний 1 раз
            _mockGymRepo.Verify(r => r.SaveAll(It.IsAny<List<Gym>>()), Times.Once);
        }
    }
}